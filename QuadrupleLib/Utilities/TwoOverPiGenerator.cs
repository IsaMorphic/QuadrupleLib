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
/// On-the-fly generator for the 2 / pi reduction slice (the table-free path
/// used by accelerators that cannot hold the 272-word constant table, e.g.
/// ILGPU kernels). Produces the same 11-word, 704-bit slice the CPU path
/// reads from <see cref="TwoOverPi.Words"/>: the low 704 bits of
/// T'(e) = floor((2/pi) * 2^(e+514)) shifted by
/// delta = 1 - ((16895 - e) mod 64).
///
/// Method: Machin's identity pi = 16*arctan(1/5) - 4*arctan(1/239), evaluated
/// as a fixed-point series at scale 2^B (B = e + 514 + 128 guard bits), then a
/// streaming division of 2^(D+B-1+s) by the normalized denominator
/// (s = 63 - ((B-1) mod 64)). The generated slice reproduces the table slice
/// bit-for-bit in the reliable output zone (bits 288 and up); the low bits may
/// differ by a handful of bits of unreliably-carried remainder, which the
/// reduction never consumes.
///
/// Plain C# with no accelerator dependency: the same code runs on the CPU. That it
/// also compiles under an offline accelerator transpiler has never been confirmed —
/// the one build spike available (ILGPU v2.0-beta1, Metal) faults in the inliner on
/// the constant-width helper calls this generator makes. Requires 0 &lt;= e &lt;= 16383
/// (the finite float128 exponent range; the dispatch threshold keeps e &gt;= 383 on
/// the GPU path).
/// </summary>
internal static class TwoOverPiGenerator
{
    // Guard bits carried through the series and the final division so that the
    // accumulated per-term floor errors (~2^17 at B scale) land far below the
    // least significant retained bit of T'.
    private const int GUARD = 128;

    /// <summary>
    /// Generates the 11-word 2 / pi slice for exponent <paramref name="e"/>
    /// (see the type documentation).
    /// </summary>
    public static TwoOverPiSlice GenerateSlice(int e)
    {
        // Publicly reachable through IAccelerator<T>.GetTwoOverPiSlice; reject out-of-domain
        // exponents before they size the fixed 272-limb buffers (n grows with e, so e = 100000
        // would drive ~1573 limbs and negative e would index below the array).
        if (e < 0 || e > 16383) throw new ArgumentOutOfRangeException(nameof(e));
        int D = e + 514;
        int B = D + GUARD;
        int n = (B + 63) / 64;

        Wide272 acc5 = default;
        Wide272 acc239 = default;
        Wide272 t = default;
        Wide272 temp = default;
        Wide272 rem = default;
        Wide272 scratch = default;

        ArctanSeries(5, B, n, ref t, ref temp, ref acc5);
        ArctanSeries(239, B, n, ref t, ref temp, ref acc239);

        // denom2 = 4*A5 - A239 ~= (pi/4) * 2^B (top bit at bit B-1). Factoring
        // the 4 out of 16*A5 - 4*A239 keeps the normalized divisor inside n
        // limbs; the factor re-enters through the division exponent below.
        WideInt.ShiftLeft(ref acc5, n, 2, ref acc5, n + 1);
        WideInt.SubWide(ref acc5, n + 1, ref acc239, n, ref acc5, n + 1);

        // Normalize: top bit to bit 63 of the top limb (DivPow2's precondition).
        int s = 63 - ((B - 1) & 63);
        if (s > 0) WideInt.ShiftLeft(ref acc5, n + 1, s, ref acc5, n + 1);

        // T' = floor(2/pi * 2^D) = floor(2^(D+B+1) / (16*A5 - 4*A239))
        //    = floor(2^(D+B-1+s) / (denom2 * 2^s)).
        WideInt.Zero(ref rem, n + 1);
        WideInt.Zero(ref temp, 12);
        WideInt.DivPow2(ref acc5, n, D + B - 1 + s, ref rem, ref scratch, ref temp, 12);

        // Delta-align the 12-limb (768-bit) tail of T' and emit the low 704 bits.
        int delta = 1 - ((16895 - e) & 63);
        for (int i = 0; i < 12; i++) scratch[i] = temp[i];
        if (delta >= 0) WideInt.ShiftRight(ref scratch, 12, delta, ref scratch, 12);
        else WideInt.ShiftLeft(ref scratch, 12, -delta, ref scratch, 12);

        TwoOverPiSlice slice = default;
        for (int i = 0; i < 11; i++) slice[i] = scratch[i];
        return slice;
    }

    // arctan(1/p) at scale 2^B via the incremental ratio t_{k+1} =
    // t_k * (2k+1) / (p^2 * (2k+3)): t stays non-negative and the alternating
    // sign is folded into the accumulator (no signed wide integers).
    private static void ArctanSeries(int p, int B, int n, ref Wide272 t, ref Wide272 temp, ref Wide272 acc)
    {
        int nw = (B & 63) == 0 ? n + 1 : n;
        WideInt.Zero(ref t, nw);
        WideInt.Zero(ref acc, n);
        t[B / 64] = 1UL << (B & 63);
        WideInt.DivSmall(ref t, nw, (ulong)p, ref t, nw, out _);

        long p2 = (long)p * p;
        for (int k = 0; k < B / 4 + 64; k++)
        {
            if ((k & 1) == 0) WideInt.AddWide(ref acc, n, ref t, n, ref acc, n);
            else WideInt.SubWide(ref acc, n, ref t, n, ref acc, n);

            WideInt.MulWide2(ref t, n, (ulong)(2 * k + 1), 0UL, ref temp, n + 2);
            WideInt.DivSmall(ref temp, n + 2, (ulong)(p2 * (2 * k + 3)), ref temp, n + 2, out _);
            for (int i = 0; i < n + 2; i++) t[i] = temp[i];

            bool zero = true;
            for (int i = 0; i < n; i++) zero &= t[i] == 0UL;
            if (zero) break;
        }
    }
}
