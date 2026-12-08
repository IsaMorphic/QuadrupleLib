/*
 *  Copyright 2026 Chosen Few Software
 *  This file is part of QuadrupleLib.
 *
 *  QuadrupleLib is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU Lesser General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 *
 *  QuadrupleLib is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *  GNU Lesser General Public License for more details.
 *
 *  You should have received a copy of the GNU Lesser General Public License
 *  along with QuadrupleLib.  If not, see <https://www.gnu.org/licenses/>.
 */

namespace QuadrupleLib.Utilities;

/// <summary>
/// Fixed-width little-endian wide-integer primitives for the trigonometric reduction
/// routines (the on-the-fly 2 / pi generator and the Cody-Waite S1 stage). The plain
/// members are plain C# with no accelerator dependency, so the same code runs on the
/// CPU; the <c>*Routed</c> members dispatch their partial products through the
/// accelerator's <c>BigMul</c> intrinsic instead. Compilation under
/// an offline accelerator transpiler is unverified: the one build spike available
/// (ILGPU v2.0-beta1, Metal) faults in the inliner on these constant-width calls.
///
/// The shapes assume a transpiler that maps ulong to a signed type: struct-by-ref
/// buffers indexed through the limb structs' ref indexers, dynamic trip counts, no
/// conditional early returns (fall-through guards and loop-breaks only), and unsigned
/// comparisons through <see cref="LtU"/> (where ulong maps to MSL's signed long, a
/// bare &lt; would be a signed comparison).
///
/// Aliasing rules: <c>AddWide</c>/<c>SubWide</c>/<c>ShiftLeft</c>/<c>ShiftRight</c>
/// may write into their own source; <c>MulWide2</c>
/// requires the product buffer to be disjoint from the multiplicand; <c>DivWide</c>
/// requires the quotient, remainder and scratch buffers to be disjoint from the
/// dividend and divisor; <c>DivSmall</c>'s quotient may alias the dividend (the
/// dividend itself is never written); <c>DivPow2</c>'s scratch must be disjoint
/// from the divisor and the remainder window. Widths are caller-supplied logical
/// lengths; buffers must have at least the documented capacity for the operation
/// (see each method).
///
/// Inline comments state the load-bearing invariants (carry bounds, aliasing, the
/// ILGPU comparison rationale) rather than narrating each step. This is deliberately
/// denser than the repository's short step-label style: the wide-integer arithmetic is
/// subtle, and the invariant statements guard against silent corruption.
/// </summary>
internal static class WideInt
{
    // ------------------------------------------------------------------
    // Scalar helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Unsigned less-than, safe when ulong is mapped to a signed 64-bit type
    /// (ILGPU/MSL). True iff <paramref name="a"/> &lt; <paramref name="b"/>
    /// interpreting both as unsigned.
    /// </summary>
    public static bool LtU(ulong a, ulong b)
    {
        bool aTop = (a >> 63) != 0UL;
        bool bTop = (b >> 63) != 0UL;
        return (aTop == bTop && a < b) || (!aTop && bTop);
    }

    /// <summary>
    /// 64 x 64 -> 128-bit product. Three cross multiplications plus the top product;
    /// the middle column is accumulated low-half-first so that no intermediate
    /// exceeds 2^33 and the 65-bit carry of the cross terms is never lost.
    /// </summary>
    public static void Mul64x64(ulong a, ulong b, out ulong lo, out ulong hi)
    {
        const ulong M = 0xFFFFFFFFUL;
        ulong aHi = a >> 32, aLo = a & M;
        ulong bHi = b >> 32, bLo = b & M;
        ulong p0 = aLo * bLo;
        ulong p1 = aLo * bHi;
        ulong p2 = aHi * bLo;
        ulong m1 = (p2 & M) + (p0 >> 32);        // < 2^33
        ulong m2 = (p1 & M) + (m1 & M);          // < 2^33
        lo = (m2 << 32) | (p0 & M);
        hi = aHi * bHi + (p1 >> 32) + (p2 >> 32) + (m1 >> 32) + (m2 >> 32);
    }

    /// <summary>
    /// 128 / 64 -> quotient and remainder (binary long division).
    /// Requires <paramref name="d"/> >= 2^63 (normalized) and xHi &lt; <paramref name="d"/>;
    /// the quotient then fits in 64 bits.
    /// </summary>
    public static void DivRem128By64(ulong xHi, ulong xLo, ulong d, out ulong q, out ulong r)
    {
        // The high 64 dividend bits seed the remainder: xHi < d means they can
        // never trigger a subtraction, so only the low 64 bits are stepped.
        // d >= 2^63 keeps the running remainder < 2^66 (a 2-bit top half).
        ulong rh = 0UL, rl = xHi;
        ulong qv = 0UL;
        for (int i = 0; i < 64; i++)
        {
            ulong nl = rl << 1;
            bool carry = LtU(nl, rl);
            rl = nl | ((xLo >> (63 - i)) & 1UL);
            rh = (rh << 1) | (carry ? 1UL : 0UL);
            qv <<= 1;
            if (rh != 0UL || !LtU(rl, d))
            {
                bool wrap = LtU(rl, d);
                rl -= d;
                if (wrap) rh--;
                qv++;
            }
        }
        q = qv;
        r = rl;                                       // rh == 0 (r < d < 2^64)
    }

    /// <summary>
    /// 128 x 128 -> 256-bit product (four 64x64 partials plus the cross terms).
    /// Plain C# counterpart of the accelerator-routed <c>Mul128x128Routed</c>.
    /// </summary>
    public static UInt256 Mul128x128(UInt128 a, UInt128 b)
    {
        ulong aLo = (ulong)a, aHi = (ulong)(a >> 64);
        ulong bLo = (ulong)b, bHi = (ulong)(b >> 64);

        ulong w0, w1, w2, w3;
        Mul64x64(aLo, bLo, out w0, out w1);
        Mul64x64(aHi, bHi, out w2, out w3);

        ulong c0, c1, c2, c3;
        Mul64x64(aLo, bHi, out c0, out c1);
        Mul64x64(aHi, bLo, out c2, out c3);

        // cross = aLo*bHi + aHi*bLo decomposed as crossLo + crossHi*B + cr*B^2.
        // Its B^2 digit is cr1 + cr2 (at most 1: when cr1 = 1 then crossHi <= B-2,
        // so cr2 = 0), and both bits feed limb 3.
        ulong crossLo = c0 + c2;
        ulong cr0 = LtU(crossLo, c0) ? 1UL : 0UL;
        ulong crossHi = c1 + c3;
        ulong cr1 = LtU(crossHi, c1) ? 1UL : 0UL;
        crossHi += cr0;
        ulong cr2 = LtU(crossHi, cr0) ? 1UL : 0UL;

        ulong w1Total = w1 + crossLo;
        ulong ca = LtU(w1Total, w1) ? 1UL : 0UL;
        ulong w2Total = w2 + crossHi;
        ulong cb = LtU(w2Total, w2) ? 1UL : 0UL;
        w2Total += ca;
        cb += LtU(w2Total, ca) ? 1UL : 0UL;
        ulong w3Total = w3 + cb + cr1 + cr2;

        UInt128 lo = w0 | ((UInt128)w1Total << 64);
        UInt128 hi = w2Total | ((UInt128)w3Total << 64);
        return (UInt256)lo | ((UInt256)hi << 128);
    }

    // ------------------------------------------------------------------
    // Accelerator-routed multiplication (dispatches through the accelerator's
    // BigMul; the plain members above are the kernel-reachable counterparts)
    // ------------------------------------------------------------------

    /// <summary>
    /// 128 x 64 -> 192-bit product widened to 256 bits, partial products
    /// dispatched through the accelerator's <c>BigMul</c>.
    /// </summary>
    private static UInt256 Mul128x64Routed<TAccelerator>(UInt128 a, ulong b)
        where TAccelerator : IAccelerator<TAccelerator>
    {
        ulong hi0 = TAccelerator.BigMul((ulong)a, b, out ulong lo0);
        UInt128 prod = (((UInt128)TAccelerator.BigMul((ulong)(a >> 64), b, out ulong lo1) << 64) | lo1) + hi0;
        return (UInt256)lo0 | ((UInt256)prod << 64);
    }

    /// <summary>
    /// 128 x 128 -> 256-bit product, partial products dispatched through the
    /// accelerator's <c>BigMul</c>.
    /// </summary>
    public static UInt256 Mul128x128Routed<TAccelerator>(UInt128 a, UInt128 b)
        where TAccelerator : IAccelerator<TAccelerator>
    {
        return Mul128x64Routed<TAccelerator>(a, (ulong)b)
             + (Mul128x64Routed<TAccelerator>(a, (ulong)(b >> 64)) << 64);
    }

    /// <summary>
    /// 256 x 64 -> the low 256 bits of the 320-bit product, partial products
    /// dispatched through the accelerator's <c>BigMul</c>.
    /// </summary>
    public static UInt256 Mul256x64Routed<TAccelerator>(UInt256 a, ulong b)
        where TAccelerator : IAccelerator<TAccelerator>
    {
        return Mul128x64Routed<TAccelerator>((UInt128)a, b)
             + (Mul128x64Routed<TAccelerator>((UInt128)(a >> 128), b) << 128);
    }

    // ------------------------------------------------------------------
    // Wide272 / Wide544 (the on-the-fly 2/pi generator; the division and
    // square-root family is exercised by the oracle tests only for now)
    // ------------------------------------------------------------------

    /// <summary>Zeros the low <paramref name="n"/> limbs.</summary>
    public static void Zero(ref Wide272 a, int n)
    {
        for (int i = 0; i < n; i++) a[i] = 0UL;
    }

    /// <summary>Zeros the low <paramref name="n"/> limbs.</summary>
    public static void Zero(ref Wide544 a, int n)
    {
        for (int i = 0; i < n; i++) a[i] = 0UL;
    }

    /// <summary>
    /// s = a + b (a and b of widths na/nb, result width ns; s may alias a or b).
    /// Returns true iff the sum overflowed ns limbs.
    /// </summary>
    public static bool AddWide(ref Wide272 a, int na, ref Wide272 b, int nb, ref Wide272 s, int ns)
    {
        ulong carry = 0UL;
        bool overflow = false;
        int n = na > nb ? na : nb;
        for (int i = 0; i < n; i++)
        {
            ulong ai = i < na ? a[i] : 0UL;
            ulong bi = i < nb ? b[i] : 0UL;
            ulong t = ai + bi;
            ulong c = LtU(t, ai) ? 1UL : 0UL;
            t += carry;
            c += LtU(t, carry) ? 1UL : 0UL;
            if (i < ns) s[i] = t;
            else if (t != 0UL) overflow = true;
            carry = c;
        }
        if (ns > n)
        {
            for (int i = n; i < ns; i++)
            {
                s[i] = carry;
                carry = 0UL;
            }
        }
        return overflow || carry != 0UL;
    }

    /// <summary>
    /// s = a - b (a and b of widths na/nb, result width ns; s may alias a or b).
    /// Returns true iff a &lt; b (the result is the two's-complement wrap).
    /// </summary>
    public static bool SubWide(ref Wide272 a, int na, ref Wide272 b, int nb, ref Wide272 s, int ns)
    {
        ulong borrow = 0UL;
        int n = na > nb ? na : nb;
        for (int i = 0; i < n; i++)
        {
            ulong ai = i < na ? a[i] : 0UL;
            ulong bi = i < nb ? b[i] : 0UL;
            ulong t = ai - bi;
            ulong bv = LtU(ai, bi) ? 1UL : 0UL;
            bv += (t == 0UL && borrow != 0UL) ? 1UL : 0UL;
            t -= borrow;
            if (i < ns) s[i] = t;
            borrow = bv;
        }
        if (ns > n)
        {
            // The borrow is constant through the zero high limbs (0 - 0 - borrow
            // keeps it), so the wrap limbs of the wider result are all ones.
            for (int i = n; i < ns; i++) s[i] = borrow != 0UL ? ulong.MaxValue : 0UL;
        }
        return borrow != 0UL;
    }

    /// <summary>
    /// p = a * (dHi * 2^64 + dLo), schoolbook (a: na limbs, p: np limbs; p must
    /// not alias a). The product is na + 2 limbs for a nonzero dHi and na + 1
    /// limbs for dHi == 0, so np &gt;= na + 2 is required for a correct result with
    /// a nonzero dHi (np &gt;= na + 1 suffices when dHi == 0). The p[i + 2] store and
    /// the final p[na + 1] store are bounds-guarded, but the p[i + 1] store in the
    /// main loop is not, so np &gt;= na + 1 is a hard minimum to avoid an
    /// out-of-bounds write; a narrower p is not handled gracefully.
    /// </summary>
    public static void MulWide2(ref Wide272 a, int na, ulong dLo, ulong dHi, ref Wide272 p, int np)
    {
        for (int i = 0; i < np; i++) p[i] = 0UL;
        // Inter-row carry: provably always 0. Column i + 2 is virgin when row i first visits it
        // (earlier rows touch only columns <= i + 1, and p was zeroed above), so the column sums
        // p2 + c2 against zero; p2 <= B-2 (reaching B-2 needs ai = dHi = B-1, where p1 + x cannot
        // wrap) and c2 <= 1, so p2 + c2 <= B-1 and no carry escapes the row. The two-step += is a
        // no-op kept so the loop body stays uniform.
        ulong carry = 0UL;
        for (int i = 0; i < na; i++)
        {
            ulong ai = a[i];
            ulong p0, p1, p2;
            Mul64x64(ai, dLo, out p0, out p1);
            ulong x;
            Mul64x64(ai, dHi, out x, out p2);
            p1 += x;
            p2 += LtU(p1, x) ? 1UL : 0UL;

            ulong s = p[i] + p0;
            ulong c = LtU(s, p[i]) ? 1UL : 0UL;
            s += carry;
            c += LtU(s, carry) ? 1UL : 0UL;
            p[i] = s;

            s = p[i + 1] + p1;
            ulong c2 = LtU(s, p[i + 1]) ? 1UL : 0UL;
            s += c;
            c2 += LtU(s, c) ? 1UL : 0UL;
            p[i + 1] = s;

            if (i + 2 < np)
            {
                s = p[i + 2] + p2;
                c = LtU(s, p[i + 2]) ? 1UL : 0UL;
                s += c2;
                c += LtU(s, c2) ? 1UL : 0UL;
                p[i + 2] = s;
                carry = c;
            }
            else
            {
                // Beyond the declared width: the inter-row carry is provably 0
                // (above), so skipping the column loses nothing.
                carry = 0UL;
            }
        }
        if (na + 1 < np) p[na + 1] += carry;
    }

    /// <summary>
    /// p = a * b, schoolbook (a: na limbs, b: nb limbs, p: np limbs with
    /// np >= na + nb; p must not alias a or b).
    /// </summary>
    public static void MulWide(ref Wide272 a, int na, ref Wide272 b, int nb, ref Wide544 p, int np)
    {
        for (int i = 0; i < np; i++) p[i] = 0UL;
        for (int i = 0; i < na; i++)
        {
            // Amount owed to the next slot: carry (low 64 bits) plus carryHi
            // (its 2^64 digit, 0..1). Each 128-bit partial product contributes
            // its high half here, so the high half flows to the NEXT slot;
            // folding it into the current slot would corrupt every limb.
            ulong carry = 0UL;
            ulong carryHi = 0UL;
            for (int j = 0; j < nb; j++)
            {
                ulong p0, p1;
                Mul64x64(a[i], b[j], out p0, out p1);
                ulong s = p[i + j] + p0;
                ulong c = LtU(s, p[i + j]) ? 1UL : 0UL;
                s += carry;
                c += LtU(s, carry) ? 1UL : 0UL;
                s += carryHi;
                c += LtU(s, carryHi) ? 1UL : 0UL;
                p[i + j] = s;
                // nc = p1 + c, with c <= 3 (each of the three adds above contributes at most one
                // carry) and p1 <= B-2 (a 64x64 high part), so nc <= B+1 < 2B: it wraps at most
                // once, so its 2^64 digit is 1 on a wrap and 0 otherwise. In practice the wrap
                // never occurs: p1 = B-2 forces a[i] * b[j] = (B-1)^2, whose low part p0 = 1
                // caps c at 1, so nc <= B-1 and carryHi stays 0.
                ulong nc = p1 + c;
                carryHi = LtU(nc, p1) ? 1UL : 0UL;
                carry = nc;
            }
            for (int j = nb; j < np - i; j++)
            {
                ulong s = p[i + j] + carry;
                ulong c = LtU(s, carry) ? 1UL : 0UL;
                s += carryHi;
                c += LtU(s, carryHi) ? 1UL : 0UL;
                carryHi = 0UL;
                p[i + j] = s;
                carry = c;
                if (carry == 0UL) break;
            }
        }
    }

    /// <summary>
    /// Left shift by <paramref name="bits"/> (s: ns limbs; s may alias a).
    /// Bits shifted past ns limbs are dropped. Descending walk: each limb
    /// reads its lower neighbour, which a descending walk has not modified
    /// yet, so the in-place form is safe for any bit count.
    /// </summary>
    public static void ShiftLeft(ref Wide272 a, int na, int bits, ref Wide272 s, int ns)
    {
        int wordShift = bits / 64;
        int bitShift = bits % 64;
        for (int i = ns - 1; i >= 0; i--)
        {
            ulong lo = 0UL, hi = 0UL;
            int src = i - wordShift;
            // Separate guards: the lo part needs src in range, but the hi
            // part spills from the top limb (src == na) as well.
            if (src >= 0 && src < na) lo = a[src] << bitShift;
            if (src >= 1 && src <= na) hi = bitShift == 0 ? 0UL : a[src - 1] >> (64 - bitShift);
            s[i] = lo | hi;
        }
    }

    /// <summary>
    /// Right shift by <paramref name="bits"/> (s: ns limbs; s may alias a).
    /// </summary>
    public static void ShiftRight(ref Wide272 a, int na, int bits, ref Wide272 s, int ns)
    {
        int wordShift = bits / 64;
        int bitShift = bits % 64;
        for (int i = 0; i < ns; i++)
        {
            ulong hi = 0UL, lo = 0UL;
            int src = i + wordShift;
            if (src < na)
            {
                hi = a[src] >> bitShift;
                if (src + 1 < na) lo = bitShift == 0 ? 0UL : a[src + 1] << (64 - bitShift);
            }
            s[i] = hi | lo;
        }
    }

    /// <summary>Number of leading zero bits across the low <paramref name="na"/> limbs.</summary>
    public static int LeadingZeroCount(ref Wide272 a, int na)
    {
        int lz = 0;
        bool found = false;
        for (int i = na - 1; i >= 0 && !found; i--)
        {
            ulong w = a[i];
            if (w != 0UL)
            {
                found = true;
                int b = 0;
                if ((w >> 32) == 0UL) { b += 32; w = w << 32; }
                if ((w >> 48) == 0UL) { b += 16; w = w << 16; }
                if ((w >> 56) == 0UL) { b += 8; w = w << 8; }
                if ((w >> 60) == 0UL) { b += 4; w = w << 4; }
                if ((w >> 62) == 0UL) { b += 2; w = w << 2; }
                if ((w >> 63) == 0UL) b += 1;
                lz += b;
            }
            else
            {
                lz += 64;
            }
        }
        return found ? lz : na * 64;
    }

    /// <summary>Number of leading zero bits across the low <paramref name="na"/> limbs.</summary>
    public static int LeadingZeroCount(ref Wide544 a, int na)
    {
        int lz = 0;
        bool found = false;
        for (int i = na - 1; i >= 0 && !found; i--)
        {
            ulong w = a[i];
            if (w != 0UL)
            {
                found = true;
                int b = 0;
                if ((w >> 32) == 0UL) { b += 32; w = w << 32; }
                if ((w >> 48) == 0UL) { b += 16; w = w << 16; }
                if ((w >> 56) == 0UL) { b += 8; w = w << 8; }
                if ((w >> 60) == 0UL) { b += 4; w = w << 4; }
                if ((w >> 62) == 0UL) { b += 2; w = w << 2; }
                if ((w >> 63) == 0UL) b += 1;
                lz += b;
            }
            else
            {
                lz += 64;
            }
        }
        return found ? lz : na * 64;
    }

    // Leading zero bits of a limb (successive halving from the top; the shift
    // amounts are cumulative offsets from bit 63). Handles w = 0.
    private static int LeadingZeroCount64(ulong w)
    {
        int b = 0;
        if ((w >> 32) == 0UL) { b += 32; w = w << 32; }
        if ((w >> 48) == 0UL) { b += 16; w = w << 16; }
        if ((w >> 56) == 0UL) { b += 8; w = w << 8; }
        if ((w >> 60) == 0UL) { b += 4; w = w << 4; }
        if ((w >> 62) == 0UL) { b += 2; w = w << 2; }
        if ((w >> 63) == 0UL) b += 1;
        return w == 0UL ? 64 : b;
    }

    /// <summary>
    /// General wide division, Knuth D in base 2^64: a (na limbs) / d (nd limbs)
    /// -> q and r. Requires d &gt; 0 with d[nd-1] != 0 (nd is the true width);
    /// for na &gt;= nd additionally a &lt; d * 2^(64*(na-nd+1)) (the quotient fits
    /// in na-nd+1 limbs), and for na &lt; nd additionally a &lt; d (the quotient is
    /// zero and r = a). Buffer capacities:
    /// q nq &gt;= na + 1 limbs (size it to exactly na + 1: the quotient occupies
    /// q[na-nd] .. q[0] and the nd digits above it are written zero, but any limb
    /// of q above index na is left as the caller left it); the write is
    /// bounds-guarded against nq, so a narrower q drops only those provably-zero
    /// digits), r nr &gt;= nd limbs, scratch
    /// ns &gt;= nd + 1 limbs (the d*mu product is nd + 1 limbs), and the a buffer
    /// one spare limb (the normalization shift writes a[na]; when the divisor is
    /// already normalized the spare limb is zeroed instead, so stale data there
    /// is never divided as part of the dividend). In the fixed
    /// 272-limb buffers that requires nd &lt;= 271 and nq &lt;= 272; the quotient
    /// write is bounds-guarded, so any na &lt;= 543 is safe provided the quotient
    /// fits (na &lt;= nd + nq - 1). The q/r/scratch buffers must be disjoint from
    /// a and d. a and d are restored to their original values on return (the
    /// Knuth D normalization is internal); only q and r carry the result.
    /// </summary>
    public static void DivWide(ref Wide544 a, int na, ref Wide272 d, int nd, ref Wide272 q, int nq, ref Wide272 r, int nr, ref Wide272 scratch, int ns)
    {
        bool shortDividend = na < nd;

        if (shortDividend)
        {
            Zero(ref q, nq);
            for (int i = 0; i < nr; i++) r[i] = i < na ? a[i] : 0UL;
        }
        else
        {
            // Normalize: shift d (and a, with one spare limb) left so that
            // d[nd-1] >= 2^63. Descending, so each limb reads its unmodified
            // lower neighbour; the spare limb a[na] captures the overflow.
            int nu = d[nd - 1] >> 63 == 0UL ? LeadingZeroCount64(d[nd - 1]) : 0;
            if (nu > 0)
            {
                for (int i = nd - 1; i >= 0; i--)
                {
                    ulong lo = d[i] << nu;
                    ulong hi = i - 1 >= 0 ? d[i - 1] >> (64 - nu) : 0UL;
                    d[i] = lo | hi;
                }
                for (int i = na; i >= 0; i--)
                {
                    ulong lo = i < na ? a[i] << nu : 0UL;
                    ulong hi = i - 1 >= 0 ? a[i - 1] >> (64 - nu) : 0UL;
                    a[i] = lo | hi;
                }
            }
            else
            {
                // No shift: the spare limb is never written, but the main loop
                // reads a[na] as the top dividend limb, so zero it — a stale
                // value would otherwise be divided as if it were part of a.
                a[na] = 0UL;
            }

            // Main loop: bring down one dividend limb per step, top to bottom.
            // The normalized dividend has na+1 limbs; the top nd quotient digits
            // come out zero (the window is smaller than the divisor).
            Zero(ref r, nd);
            for (int i = na; i >= 0; i--)
            {
                ulong mu;
                if (nd == 1)
                {
                    mu = LtU(r[0], d[0]) ? DivRem128By64Top(r[0], a[i], d[0]) : ulong.MaxValue;
                }
                else
                {
                    mu = LtU(r[nd - 1], d[nd - 1])
                        ? DivRem128By64Top(r[nd - 1], r[nd - 2], d[nd - 1])
                        : ulong.MaxValue;
                }

                // Correct: the product d*mu must not exceed the window [r, a[i]].
                for (int t = 0; t < 4; t++)
                {
                    bool exceeds = nd <= 2
                        ? TopProductExceeds(ref d, nd, mu, ref r, a[i])
                        : TopProductExceedsGeneral(ref d, nd, mu, ref r, a[i], ref scratch);
                    if (!exceeds) break;
                    mu--;
                }

                if (i < nq) q[i] = mu;

                // New rolling remainder = (window - mu*d) mod B^nd, where window
                // = r*B + a[i] (the bring-down): a[i] enters at the bottom and
                // supplies limb 0, while the old r[k] supplies limb k+1, so the
                // source for limb j is the OLD r[j-1] (a[i] for j=0). The top
                // limb of the window (old r[nd-1]) is dropped.
                //
                // The walk is ASCENDING with a carry register, not descending:
                // a borrow propagates from the least-significant limb upward, so
                // the subtraction must run j = 0 .. nd-1. A descending walk would
                // read unmodified neighbours but run the borrow the wrong way and
                // silently corrupt the result. To stay in-place we keep the old
                // r[j-1] in carrySrc, saving each r[j] before overwriting it so
                // it becomes the next step's source.
                MulWide2(ref d, nd, mu, 0UL, ref scratch, nd + 1);
                ulong carrySrc = a[i];
                ulong borrow = 0UL;
                for (int j = 0; j < nd; j++)
                {
                    ulong src = carrySrc;
                    ulong oldR = r[j];
                    ulong t = src - scratch[j] - borrow;
                    borrow = (LtU(src, scratch[j]) || (borrow != 0UL && src == scratch[j])) ? 1UL : 0UL;
                    r[j] = t;
                    carrySrc = oldR;
                }
            }

            // Final fix: the loop invariant proves r < d here, but the
            // correction is cheap insurance against a future regression in the
            // digit correction (exercised directly by the white-box tests).
            FixFinalRemainder(ref q, nq, ref r, ref d, nd);

            // The remainder is < d < B^nd; zero any excess result limbs so the
            // output is well-defined for nr > nd (the unscaling reads them).
            for (int i = nd; i < nr; i++) r[i] = 0UL;

            // Unscale the remainder and undo the operand normalization. Both are
            // right shifts (ascending walks) and round-trip exactly: the spare
            // limb a[na] held the overflow of the left shift.
            if (nu > 0)
            {
                for (int i = 0; i < nr; i++)
                {
                    ulong hi = i < nr ? r[i] >> nu : 0UL;
                    ulong lo = i + 1 < nr ? r[i + 1] << (64 - nu) : 0UL;
                    r[i] = hi | lo;
                }
                for (int i = 0; i < na; i++)
                {
                    ulong hi = a[i] >> nu;
                    ulong lo = a[i + 1] << (64 - nu);
                    a[i] = hi | lo;
                }
                a[na] = 0UL;
                for (int i = 0; i < nd; i++)
                {
                    ulong hi = d[i] >> nu;
                    ulong lo = i + 1 < nd ? d[i + 1] << (64 - nu) : 0UL;
                    d[i] = hi | lo;
                }
            }
        }
    }

    // The quotient digit of a 128/64 division (the remainder is unused here).
    private static ulong DivRem128By64Top(ulong xHi, ulong xLo, ulong d)
    {
        DivRem128By64(xHi, xLo, d, out ulong q, out _);
        return q;
    }

    // Exact (nd+1)-digit comparison of d*mu against the window [r (nd limbs), a[i]],
    // valid for nd <= 2 where the product has no limbs beyond the top nd+1.
    private static bool TopProductExceeds(ref Wide272 d, int nd, ulong mu, ref Wide272 r, ulong ai)
    {
        ulong p0, p1;
        Mul64x64(d[nd - 1], mu, out p0, out p1);
        bool exceeds;
        if (nd == 1)
        {
            exceeds = LtU(r[0], p1) || (p1 == r[0] && LtU(ai, p0));
        }
        else
        {
            ulong x0, x1;
            Mul64x64(d[0], mu, out x0, out x1);
            p0 += x1;
            p1 += LtU(p0, x1) ? 1UL : 0UL;
            exceeds = LtU(r[1], p1) || (p1 == r[1] && (LtU(r[0], p0) || (p0 == r[0] && LtU(ai, x0))));
        }
        return exceeds;
    }

    // nd >= 3: the top two product digits are known up to the carry c from the
    // lower digits (0 <= c < 2^64): P_nd = pMin + m and P_(nd-1) = (s0 + c) mod
    // 2^64, where m = (s0 + c) / 2^64 in {0, 1}, s0 = (h0 + g1) mod 2^64, kc is
    // the carry of h0 + g1, and pMin = h1 + kc. h1 <= 2^64 - 2 (both factors are
    // < 2^64), and h1 = 2^64 - 2 forces mu = d[nd-1] = 2^64 - 1, which gives
    // h0 = 1 and hence kc = 0 (g1 <= 2^64 - 2) — so pMin <= 2^64 - 2 and the
    // top digit lies in {pMin, pMin + 1} without wrap. On a top-digit tie the
    // next product digit is >= s0 (m = 0) or the top already exceeds (m = 1).
    // The window is (a[i], r[0], ..., r[nd-1]) (the bring-down), so its top
    // digit is r[nd-1]. When the top-digit comparison settles (and, on a tie,
    // the bounded next digit does), the full product is never materialized.
    // Otherwise fall back to the full product in scratch and a lexicographic
    // compare, window top to bottom.
    private static bool TopProductExceedsGeneral(ref Wide272 d, int nd, ulong mu, ref Wide272 r, ulong ai, ref Wide272 scratch)
    {
        ulong h0, h1;
        Mul64x64(d[nd - 1], mu, out h0, out h1);
        ulong g1;
        Mul64x64(d[nd - 2], mu, out _, out g1);
        ulong s0 = h0 + g1;
        ulong kc = LtU(s0, h0) ? 1UL : 0UL;
        ulong pMin = h1 + kc;
        ulong rt = r[nd - 1];
        // Single return by convention: the decision accumulates in flags and the
        // full-product fallback runs only while undecided.
        bool decided = false;
        bool exceeds = false;
        if (LtU(rt, pMin))
        {
            decided = true;
            exceeds = true;                                    // window top < product top (min)
        }
        else if (LtU(pMin + 1, rt))
        {
            decided = true;                                   // window top > product top (max)
        }
        else if (rt == pMin && LtU(r[nd - 2], s0))
        {
            decided = true;
            exceeds = true;                                   // tie: next digit >= s0, or top exceeds
        }
        if (!decided)
        {
            // Undecided: full product, full comparison (window top to bottom).
            MulWide2(ref d, nd, mu, 0UL, ref scratch, nd + 1);
            if (scratch[nd] != rt)
            {
                decided = true;
                exceeds = !LtU(scratch[nd], rt);
            }
            else
            {
                for (int i = nd - 1; i >= 0 && !decided; i--)
                {
                    ulong wi = i == 0 ? ai : r[i - 1];
                    if (wi != scratch[i])
                    {
                        decided = true;
                        exceeds = !LtU(scratch[i], wi);
                    }
                }
            }
        }
        return exceeds;
    }

    // Lexicographic compare of two values: -1, 0, +1.
    private static int CompareWide(ref Wide272 a, int na, ref Wide272 b, int nb)
    {
        int n = na > nb ? na : nb;
        int cmp = 0;
        for (int i = n - 1; i >= 0 && cmp == 0; i--)
        {
            ulong ai = i < na ? a[i] : 0UL;
            ulong bi = i < nb ? b[i] : 0UL;
            if (ai != bi) cmp = LtU(ai, bi) ? -1 : 1;
        }
        return cmp;
    }

    // Defensive final adjustment of a Knuth D division: while r >= d, fold one
    // more unit into the quotient. The main-loop invariant (0 <= r < d) makes
    // this a no-op in practice; it is kept as cheap insurance and is exercised
    // directly by the white-box tests.
    private static void FixFinalRemainder(ref Wide272 q, int nq, ref Wide272 r, ref Wide272 d, int nd)
    {
        for (int t = 0; t < 3; t++)
        {
            if (CompareWide(ref r, nd, ref d, nd) < 0) break;
            // Increment the whole quotient (little-endian), propagating the
            // carry: a bare q[0]++ would silently drop it if q[0] wraps.
            ulong carry = q[0] == ulong.MaxValue ? 1UL : 0UL;
            q[0]++;
            for (int i = 1; i < nq && carry != 0UL; i++)
            {
                q[i]++;
                carry = q[i] == 0UL ? 1UL : 0UL;
            }
            SubWide(ref r, nd, ref d, nd, ref r, nd);
        }
    }

    /// <summary>
    /// Division by a single 64-bit limb (any d &gt; 0): a (na limbs) / d ->
    /// q (nq >= na + 1 limbs; the top digit is zero; the write is
    /// bounds-guarded against nq, so a narrower q drops only that
    /// provably-zero digit) and r (nr >= 1 limb, the remainder &lt; d). The
    /// dividend buffer must have one spare limb (the normalization shift
    /// writes a[na]; when d is already normalized the spare limb is zeroed
    /// instead, so stale data there is never divided as part of the
    /// dividend). a is restored to its original value on return; only q and
    /// r carry the result.
    /// </summary>
    public static void DivWide1(ref Wide544 a, int na, ulong d, ref Wide272 q, int nq, ref Wide272 r, int nr)
    {
        Zero(ref q, nq);
        for (int i = 0; i < nr; i++) r[i] = 0UL;

        int nu = d >> 63 == 0UL ? LeadingZeroCount64(d) : 0;
        ulong dLo = nu > 0 ? d << nu : d;
        if (nu > 0)
        {
            // Descending: a left shift reads the lower neighbour, which a
            // descending walk has not modified yet; a[na] captures the overflow.
            for (int i = na; i >= 0; i--)
            {
                ulong lo = i < na ? a[i] << nu : 0UL;
                ulong hi = i - 1 >= 0 ? a[i - 1] >> (64 - nu) : 0UL;
                a[i] = lo | hi;
            }
        }
        else
        {
            // No shift: the spare limb is never written, but the main loop
            // reads a[na] as the top dividend limb, so zero it — a stale
            // value would otherwise be divided as if it were part of a.
            a[na] = 0UL;
        }

        // Single-limb divisor: the rolling remainder is one limb (rem < dLo),
        // the window [rem, a[i]] divides exactly, and the digit is < B. The
        // normalized dividend has na+1 limbs: the left shift above stored the
        // overflow in a[na], so the top step (i == na) must read a[na], not 0.
        ulong rem = 0UL;
        for (int i = na; i >= 0; i--)
        {
            ulong ai = a[i];
            ulong mu = DivRem128By64Top(rem, ai, dLo);
            for (int t = 0; t < 4; t++)
            {
                ulong p0, p1;
                Mul64x64(dLo, mu, out p0, out p1);
                bool greater = LtU(rem, p1) || (p1 == rem && LtU(ai, p0));
                if (!greater) break;
                mu--;
            }
            if (i < nq) q[i] = mu;
            ulong s0, s1;
            Mul64x64(dLo, mu, out s0, out s1);
            // Window [rem, ai] - [s1, s0]: the high limb is rem - s1 - borrow,
            // where the borrow is 1 iff ai < s0. After the correction loop
            // dLo*mu <= [rem, ai], so the difference is a proper remainder < dLo
            // < B and its high limb is exactly 0 (rem - s1 equals the borrow,
            // 0 or 1). The new scalar remainder is therefore just the low limb
            // with its natural unsigned wraparound - NOT ai - s0 - borrow.
            rem = ai - s0;
        }

        // Undo the normalization (ascending right shift; exact round-trip).
        if (nu > 0)
        {
            for (int i = 0; i < na; i++)
            {
                ulong hi = a[i] >> nu;
                ulong lo = a[i + 1] << (64 - nu);
                a[i] = hi | lo;
            }
            a[na] = 0UL;
        }

        r[0] = nu > 0 ? rem >> nu : rem;
    }

    /// <summary>
    /// Division by a single 64-bit divisor: a (na limbs) / d -> q (nq &gt;= na
    /// limbs) and r (the remainder, &lt; d). Requires 0 &lt; d &lt; 2^31: each
    /// limb is divided in two 32-bit sub-steps, and the bound keeps every
    /// intermediate &lt; 2^63, so the plain hardware division is bit-identical
    /// under signed or unsigned interpretation (ILGPU maps ulong to MSL's
    /// signed long). The quotient buffer may alias the dividend (each limb is
    /// read before it is written); the dividend is never modified. If nq &gt; na
    /// the caller zeros the top quotient limbs first.
    /// </summary>
    public static void DivSmall(ref Wide272 a, int na, ulong d, ref Wide272 q, int nq, out ulong r)
    {
        const ulong M32 = 0xFFFFFFFFUL;
        ulong rem = 0UL;
        for (int i = na - 1; i >= 0; i--)
        {
            ulong ai = a[i];
            ulong v1 = (rem << 32) | (ai >> 32);
            ulong q1 = v1 / d;
            rem = v1 - q1 * d;
            ulong v2 = (rem << 32) | (ai & M32);
            ulong q2 = v2 / d;
            rem = v2 - q2 * d;
            q[i] = (q1 << 32) | q2;
        }
        r = rem;
    }

    /// <summary>
    /// Streaming division of 2^k by a wide divisor: q = floor(2^k / d),
    /// capturing the low <paramref name="nTail"/> quotient limbs in
    /// <paramref name="qTail"/>; on return <paramref name="rem"/> holds
    /// 2^k mod d (nd + 1 limbs). Requires d &gt; 0 with d[nd-1] &gt;= 2^63
    /// (normalized) and k &gt;= 0; the caller zeros rem (nd + 1 limbs) and
    /// qTail (nTail limbs) first. The scratch buffer (nd + 2 limbs) must be
    /// disjoint from d and rem. The dividend is never materialized: it is a
    /// single 1 bit, brought down one limb per step, so the working set is
    /// d + rem + scratch regardless of k. Quotient limbs at positions
    /// &gt;= nTail are discarded as they are produced.
    /// </summary>
    public static void DivPow2(ref Wide272 d, int nd, int k, ref Wide272 rem, ref Wide272 scratch, ref Wide272 qTail, int nTail)
    {
        int topLimb = k / 64;
        ulong topBit = 1UL << (k & 63);
        for (int i = topLimb; i >= 0; i--)
        {
            // Bring down: window = rem * 2^64 + dividend[i] (the dividend is a
            // single 1 bit, so the brought-down limb is topBit or 0).
            for (int j = nd; j >= 1; j--) rem[j] = rem[j - 1];
            rem[0] = i == topLimb ? topBit : 0UL;

            // Knuth estimate: q <= mu <= q + 2. When the window's top limb
            // ties the divisor's top limb (the "exceeds" case is unreachable:
            // the invariant rem < d keeps the window's top limb <= the
            // divisor's; it is kept defensively) the window is (d - eps) * B +
            // a[i] with 1 <= eps < 2^(64*(nd-1)), and since the normalized
            // divisor is >= 2^63 * 2^(64*(nd-1)) the digit is 2^64 - 1 or
            // 2^64 - 2, so clamping to 2^64 - 1 is a valid estimate; the
            // correction loop below removes any overage.
            ulong qv;
            if (LtU(d[nd - 1], rem[nd]) || rem[nd] == d[nd - 1])
                qv = ulong.MaxValue;
            else
                qv = DivRem128By64Top(rem[nd], rem[nd - 1], d[nd - 1]);

            MulWide2(ref d, nd, qv, 0UL, ref scratch, nd + 2);
            for (int t = 0; t < 4; t++)
            {
                if (CompareWide(ref scratch, nd + 1, ref rem, nd + 1) <= 0) break;
                qv--;
                MulWide2(ref d, nd, qv, 0UL, ref scratch, nd + 2);
            }

            if (i < nTail) qTail[i] = qv;

            // rem = window - qv*d (in place, ascending; the correction loop
            // guarantees qv*d <= window, so the final borrow is 0 and the
            // invariant 0 <= rem < d is restored).
            ulong borrow = 0UL;
            for (int j = 0; j <= nd; j++)
            {
                ulong rj = rem[j];
                ulong sj = scratch[j];
                rem[j] = rj - sj - borrow;
                borrow = (LtU(rj, sj) || (borrow != 0UL && rj == sj)) ? 1UL : 0UL;
            }
        }
    }

    /// <summary>
    /// One width-preserving Newton step for the integer square root:
    /// x <- (x + floor(n / x)) / 2. n: nn limbs (nn &lt;= 543: the n buffer
    /// needs one spare limb, as in <see cref="DivWide"/>), x/q: nx/nq limbs,
    /// r/scratch as for <see cref="DivWide"/>. q must hold the quotient
    /// (nn - nxTrue + 1 limbs; the write is bounds-guarded as in
    /// <see cref="DivWide"/>, so a narrower q silently truncates it; a wider
    /// q must be zeroed, since DivWide leaves the surplus limbs untouched and
    /// the addition below reads all nq). The
    /// caller seeds x (&gt; 0) and
    /// chooses the iteration count (width-doubling schedule); convergence to
    /// floor(sqrt(n)) is the caller's responsibility (with a final correction
    /// check). x may carry leading-zero limbs (a shrinking iterate in a fixed
    /// nx-limb buffer): it is trimmed to its true width for the division, since
    /// <see cref="DivWide"/> requires a nonzero top limb, and the result is
    /// written back at the full nx.
    /// </summary>
    public static void SqrtWide(ref Wide544 n, int nn, ref Wide272 x, int nx, ref Wide272 q, int nq, ref Wide272 r, int nr, ref Wide272 scratch, int ns)
    {
        // Trim x to its true width: DivWide requires d[nd-1] != 0, but a
        // shrinking Newton iterate can carry leading-zero limbs in its fixed
        // nx-limb buffer. The r/scratch/q capacities (nr/ns/nq) are unchanged
        // and remain >= the trimmed widths, so the division stays in bounds.
        int nxTrue = nx;
        while (nxTrue > 1 && x[nxTrue - 1] == 0UL) nxTrue--;
        DivWide(ref n, nn, ref x, nxTrue, ref q, nq, ref r, nr, ref scratch, ns);
        // x + q < 2*B^nx: one carry limb, then halve back to nx limbs.
        AddWide(ref x, nx, ref q, nq, ref x, nx + 1);
        ShiftRight(ref x, nx + 1, 1, ref x, nx);
    }

    // ------------------------------------------------------------------
    // Wide33 / Wide21 (the S1 Cody-Waite stage)
    // ------------------------------------------------------------------

    /// <summary>Zeros the low <paramref name="n"/> limbs.</summary>
    public static void Zero(ref Wide33 a, int n)
    {
        for (int i = 0; i < n; i++) a[i] = 0UL;
    }

    /// <summary>Zeros the low <paramref name="n"/> limbs.</summary>
    public static void Zero(ref Wide21 a, int n)
    {
        for (int i = 0; i < n; i++) a[i] = 0UL;
    }

    /// <summary>s = a + b (widths na/nb, result ns; s may alias a or b). Returns the carry out.</summary>
    public static bool AddWide(ref Wide33 a, int na, ref Wide33 b, int nb, ref Wide33 s, int ns)
    {
        ulong carry = 0UL;
        bool overflow = false;
        int n = na > nb ? na : nb;
        for (int i = 0; i < n; i++)
        {
            ulong ai = i < na ? a[i] : 0UL;
            ulong bi = i < nb ? b[i] : 0UL;
            ulong t = ai + bi;
            ulong c = LtU(t, ai) ? 1UL : 0UL;
            t += carry;
            c += LtU(t, carry) ? 1UL : 0UL;
            if (i < ns) s[i] = t;
            else if (t != 0UL) overflow = true;
            carry = c;
        }
        if (ns > n)
        {
            for (int i = n; i < ns; i++)
            {
                s[i] = carry;
                carry = 0UL;
            }
        }
        return overflow || carry != 0UL;
    }

    /// <summary>s = a - b (widths na/nb, result ns; s may alias a or b). Returns the borrow out.</summary>
    public static bool SubWide(ref Wide33 a, int na, ref Wide33 b, int nb, ref Wide33 s, int ns)
    {
        ulong borrow = 0UL;
        int n = na > nb ? na : nb;
        for (int i = 0; i < n; i++)
        {
            ulong ai = i < na ? a[i] : 0UL;
            ulong bi = i < nb ? b[i] : 0UL;
            ulong t = ai - bi;
            ulong bv = LtU(ai, bi) ? 1UL : 0UL;
            bv += (t == 0UL && borrow != 0UL) ? 1UL : 0UL;
            t -= borrow;
            if (i < ns) s[i] = t;
            borrow = bv;
        }
        if (ns > n)
        {
            // The borrow is constant through the zero high limbs (0 - 0 - borrow
            // keeps it), so the wrap limbs of the wider result are all ones.
            for (int i = n; i < ns; i++) s[i] = borrow != 0UL ? ulong.MaxValue : 0UL;
        }
        return borrow != 0UL;
    }

    /// <summary>p = a * (dHi * 2^64 + dLo) (a: na limbs, p: np limbs; p must not alias a). The product is na + 2 limbs for a nonzero dHi and na + 1 limbs for dHi == 0, so np &gt;= na + 2 is required for a nonzero dHi and np &gt;= na + 1 suffices for dHi == 0. The p[i + 2] store and the final p[na + 1] store are bounds-guarded, but the p[i + 1] store in the main loop is not, so np &gt;= na + 1 is a hard minimum to avoid an out-of-bounds write (as in the Wide272 overload); a narrower p is not handled gracefully.</summary>
    public static void MulWide2(ref Wide21 a, int na, ulong dLo, ulong dHi, ref Wide21 p, int np)
    {
        for (int i = 0; i < np; i++) p[i] = 0UL;
        // Inter-row carry: provably always 0 (see the Wide272 overload); the += below is a no-op.
        ulong carry = 0UL;
        for (int i = 0; i < na; i++)
        {
            ulong ai = a[i];
            ulong p0, p1, p2;
            Mul64x64(ai, dLo, out p0, out p1);
            ulong x;
            Mul64x64(ai, dHi, out x, out p2);
            p1 += x;
            p2 += LtU(p1, x) ? 1UL : 0UL;

            ulong s = p[i] + p0;
            ulong c = LtU(s, p[i]) ? 1UL : 0UL;
            s += carry;
            c += LtU(s, carry) ? 1UL : 0UL;
            p[i] = s;

            s = p[i + 1] + p1;
            ulong c2 = LtU(s, p[i + 1]) ? 1UL : 0UL;
            s += c;
            c2 += LtU(s, c) ? 1UL : 0UL;
            p[i + 1] = s;

            if (i + 2 < np)
            {
                s = p[i + 2] + p2;
                c = LtU(s, p[i + 2]) ? 1UL : 0UL;
                s += c2;
                c += LtU(s, c2) ? 1UL : 0UL;
                p[i + 2] = s;
                carry = c;
            }
            else
            {
                // Beyond the declared width: the inter-row carry is provably 0
                // (above), so skipping the column loses nothing.
                carry = 0UL;
            }
        }
        if (na + 1 < np) p[na + 1] += carry;
    }

    /// <summary>p = a * b, schoolbook (a: na limbs, b: nb limbs, p: np limbs with np >= na + nb; p must not alias a or b).</summary>
    public static void MulWide(ref Wide21 a, int na, ref Wide21 b, int nb, ref Wide21 p, int np)
    {
        for (int i = 0; i < np; i++) p[i] = 0UL;
        for (int i = 0; i < na; i++)
        {
            // Amount owed to the next slot: carry (low 64 bits) plus carryHi
            // (its 2^64 digit, 0..1); the high half of each partial product
            // flows to the NEXT slot (see the Wide272 overload).
            ulong carry = 0UL;
            ulong carryHi = 0UL;
            for (int j = 0; j < nb; j++)
            {
                ulong p0, p1;
                Mul64x64(a[i], b[j], out p0, out p1);
                ulong s = p[i + j] + p0;
                ulong c = LtU(s, p[i + j]) ? 1UL : 0UL;
                s += carry;
                c += LtU(s, carry) ? 1UL : 0UL;
                s += carryHi;
                c += LtU(s, carryHi) ? 1UL : 0UL;
                p[i + j] = s;
                ulong nc = p1 + c;
                carryHi = LtU(nc, p1) ? 1UL : 0UL;
                carry = nc;
            }
            for (int j = nb; j < np - i; j++)
            {
                ulong s = p[i + j] + carry;
                ulong c = LtU(s, carry) ? 1UL : 0UL;
                s += carryHi;
                c += LtU(s, carryHi) ? 1UL : 0UL;
                carryHi = 0UL;
                p[i + j] = s;
                carry = c;
                if (carry == 0UL) break;
            }
        }
    }

    /// <summary>p = a * b, schoolbook (a: na limbs, b: nb limbs, p: np limbs with np >= na + nb; p must not alias a or b).</summary>
    public static void MulWide(ref Wide33 a, int na, ref Wide33 b, int nb, ref Wide33 p, int np)
    {
        for (int i = 0; i < np; i++) p[i] = 0UL;
        for (int i = 0; i < na; i++)
        {
            // Amount owed to the next slot: carry (low 64 bits) plus carryHi
            // (its 2^64 digit, 0..1); the high half of each partial product
            // flows to the NEXT slot (see the Wide272 overload).
            ulong carry = 0UL;
            ulong carryHi = 0UL;
            for (int j = 0; j < nb; j++)
            {
                ulong p0, p1;
                Mul64x64(a[i], b[j], out p0, out p1);
                ulong s = p[i + j] + p0;
                ulong c = LtU(s, p[i + j]) ? 1UL : 0UL;
                s += carry;
                c += LtU(s, carry) ? 1UL : 0UL;
                s += carryHi;
                c += LtU(s, carryHi) ? 1UL : 0UL;
                p[i + j] = s;
                ulong nc = p1 + c;
                carryHi = LtU(nc, p1) ? 1UL : 0UL;
                carry = nc;
            }
            for (int j = nb; j < np - i; j++)
            {
                ulong s = p[i + j] + carry;
                ulong c = LtU(s, carry) ? 1UL : 0UL;
                s += carryHi;
                c += LtU(s, carryHi) ? 1UL : 0UL;
                carryHi = 0UL;
                p[i + j] = s;
                carry = c;
                if (carry == 0UL) break;
            }
        }
    }

    /// <summary>Left shift by <paramref name="bits"/> (s: ns limbs; s may alias a; descending walk, in-place safe for any bit count).</summary>
    public static void ShiftLeft(ref Wide21 a, int na, int bits, ref Wide21 s, int ns)
    {
        int wordShift = bits / 64;
        int bitShift = bits % 64;
        for (int i = ns - 1; i >= 0; i--)
        {
            ulong lo = 0UL, hi = 0UL;
            int src = i - wordShift;
            // Separate guards: the lo part needs src in range, but the hi
            // part spills from the top limb (src == na) as well.
            if (src >= 0 && src < na) lo = a[src] << bitShift;
            if (src >= 1 && src <= na) hi = bitShift == 0 ? 0UL : a[src - 1] >> (64 - bitShift);
            s[i] = lo | hi;
        }
    }

    /// <summary>Left shift by <paramref name="bits"/> (s: ns limbs; s may alias a; descending walk, in-place safe for any bit count).</summary>
    public static void ShiftLeft(ref Wide33 a, int na, int bits, ref Wide33 s, int ns)
    {
        int wordShift = bits / 64;
        int bitShift = bits % 64;
        for (int i = ns - 1; i >= 0; i--)
        {
            ulong lo = 0UL, hi = 0UL;
            int src = i - wordShift;
            // Separate guards: the lo part needs src in range, but the hi
            // part spills from the top limb (src == na) as well.
            if (src >= 0 && src < na) lo = a[src] << bitShift;
            if (src >= 1 && src <= na) hi = bitShift == 0 ? 0UL : a[src - 1] >> (64 - bitShift);
            s[i] = lo | hi;
        }
    }

    /// <summary>Right shift by <paramref name="bits"/> (s: ns limbs; s may alias a).</summary>
    public static void ShiftRight(ref Wide33 a, int na, int bits, ref Wide33 s, int ns)
    {
        int wordShift = bits / 64;
        int bitShift = bits % 64;
        for (int i = 0; i < ns; i++)
        {
            ulong hi = 0UL, lo = 0UL;
            int src = i + wordShift;
            if (src < na)
            {
                hi = a[src] >> bitShift;
                if (src + 1 < na) lo = bitShift == 0 ? 0UL : a[src + 1] << (64 - bitShift);
            }
            s[i] = hi | lo;
        }
    }

    /// <summary>Right shift by <paramref name="bits"/> (s: ns limbs; s may alias a).</summary>
    public static void ShiftRight(ref Wide21 a, int na, int bits, ref Wide21 s, int ns)
    {
        int wordShift = bits / 64;
        int bitShift = bits % 64;
        for (int i = 0; i < ns; i++)
        {
            ulong hi = 0UL, lo = 0UL;
            int src = i + wordShift;
            if (src < na)
            {
                hi = a[src] >> bitShift;
                if (src + 1 < na) lo = bitShift == 0 ? 0UL : a[src + 1] << (64 - bitShift);
            }
            s[i] = hi | lo;
        }
    }

    /// <summary>Number of leading zero bits across the low <paramref name="na"/> limbs.</summary>
    public static int LeadingZeroCount(ref Wide21 a, int na)
    {
        int lz = 0;
        bool found = false;
        for (int i = na - 1; i >= 0 && !found; i--)
        {
            ulong w = a[i];
            if (w != 0UL)
            {
                found = true;
                int b = 0;
                if ((w >> 32) == 0UL) { b += 32; w = w << 32; }
                if ((w >> 48) == 0UL) { b += 16; w = w << 16; }
                if ((w >> 56) == 0UL) { b += 8; w = w << 8; }
                if ((w >> 60) == 0UL) { b += 4; w = w << 4; }
                if ((w >> 62) == 0UL) { b += 2; w = w << 2; }
                if ((w >> 63) == 0UL) b += 1;
                lz += b;
            }
            else
            {
                lz += 64;
            }
        }
        return found ? lz : na * 64;
    }

    /// <summary>Number of leading zero bits across the low <paramref name="na"/> limbs.</summary>
    public static int LeadingZeroCount(ref Wide33 a, int na)
    {
        int lz = 0;
        bool found = false;
        for (int i = na - 1; i >= 0 && !found; i--)
        {
            ulong w = a[i];
            if (w != 0UL)
            {
                found = true;
                int b = 0;
                if ((w >> 32) == 0UL) { b += 32; w = w << 32; }
                if ((w >> 48) == 0UL) { b += 16; w = w << 16; }
                if ((w >> 56) == 0UL) { b += 8; w = w << 8; }
                if ((w >> 60) == 0UL) { b += 4; w = w << 4; }
                if ((w >> 62) == 0UL) { b += 2; w = w << 2; }
                if ((w >> 63) == 0UL) b += 1;
                lz += b;
            }
            else
            {
                lz += 64;
            }
        }
        return found ? lz : na * 64;
    }

    /// <summary>
    /// dest += (w3:w2:w1:w0) &lt;&lt; bitOffset, in place (the 256-bit addend spans at
    /// most five destination limbs). Returns true iff bits fell off the top of the
    /// 33-limb buffer (the caller sizes the buffer so this is false).
    /// </summary>
    public static bool AddShifted(ref Wide33 dest, int bitOffset, ulong w0, ulong w1, ulong w2, ulong w3)
    {
        int wordShift = bitOffset / 64;
        int bitShift = bitOffset % 64;
        ulong srcPrev = 0UL;
        ulong carry = 0UL;
        for (int k = 0; k < 5; k++)
        {
            ulong wk = k == 0 ? w0 : (k == 1 ? w1 : (k == 2 ? w2 : (k == 3 ? w3 : 0UL)));
            int di = wordShift + k;
            if (di < 33)
            {
                ulong addend = (wk << bitShift) | (bitShift == 0 ? 0UL : srcPrev >> (64 - bitShift));
                ulong t = dest[di] + addend;
                ulong c = LtU(t, dest[di]) ? 1UL : 0UL;
                t += carry;
                c += LtU(t, carry) ? 1UL : 0UL;
                dest[di] = t;
                carry = c;
            }
            else
            {
                // The addend falling off the top of the buffer (exact value).
                ulong spilled = (wk << bitShift) | (bitShift == 0 ? 0UL : srcPrev >> (64 - bitShift));
                carry |= spilled != 0UL ? 1UL : 0UL;
            }
            srcPrev = wk;
        }
        // Ripple the leftover carry through the words the addend never touched. A unit
        // advancing an all-ones word wraps it to zero and carries onward, so the loop
        // stops the instant a word absorbs the unit. The return value is the carry
        // escaping word 32, which is exactly "a bit fell off the top of the buffer".
        int ri = wordShift + 5;
        while (carry != 0UL && ri < 33)
        {
            ulong prev = dest[ri];
            ulong t = prev + carry;
            dest[ri] = t;
            carry = LtU(t, prev) ? 1UL : 0UL;
            ri++;
        }
        return carry != 0UL;
    }

    /// <summary>Adds 2^<paramref name="bit"/>, propagating the carry through the buffer.</summary>
    public static void AddBit(ref Wide33 a, int bit)
    {
        int wi = bit / 64;
        if (wi < 33)
        {
            // Detect the carry with LtU, not by testing the result for zero: a wrap of
            // 2^(bit % 64) can land on any value, zero is just one of them.
            ulong carry = 1UL << (bit % 64);
            for (int i = wi; i < 33; i++)
            {
                ulong old = a[i];
                ulong w = old + carry;
                a[i] = w;
                carry = LtU(w, old) ? 1UL : 0UL;
                if (carry == 0UL) break;
            }
        }
    }
}
