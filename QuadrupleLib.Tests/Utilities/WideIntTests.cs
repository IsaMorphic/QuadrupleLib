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

using System.Buffers.Binary;
using System.Numerics;
using System.Reflection;
using QuadrupleLib.Accelerators;
using QuadrupleLib.Utilities;
using Xunit;

namespace QuadrupleLib.Tests.Utilities
{
    /// <summary>
    /// BigInteger-oracle tests for the wide-integer primitives (issue #215, Q4.1):
    /// every operation is checked against <see cref="System.Numerics.BigInteger"/>
    /// with seeded (deterministic) random widths and values plus adversarial
    /// operands. Each test uses its own seeded RNG because xunit runs tests in
    /// parallel and a shared instance would race.
    /// </summary>
    public class WideIntTests
    {
        // ------------------------------------------------------------------
        // Oracle plumbing
        // ------------------------------------------------------------------

        // Eight bytes from the seeded stream, assembled little-endian: a uniform 64-bit
        // draw with every bit position reachable. Composing from Random.Next() instead
        // would strand bit 31 (each draw is non-negative, so its top bit is always
        // clear), quietly narrowing every random phase below.
        private static ulong Limb(Random rng)
        {
            Span<byte> b = stackalloc byte[8];
            rng.NextBytes(b);
            return BinaryPrimitives.ReadUInt64LittleEndian(b);
        }

        private static void FillRandom(ref Wide21 a, int n, Random rng)
        {
            for (int i = 0; i < n; i++) a[i] = Limb(rng);
        }

        private static void FillRandom(ref Wide33 a, int n, Random rng)
        {
            for (int i = 0; i < n; i++) a[i] = Limb(rng);
        }

        private static void FillRandom(ref Wide272 a, int n, Random rng)
        {
            for (int i = 0; i < n; i++) a[i] = Limb(rng);
        }

        private static void FillRandom(ref Wide544 a, int n, Random rng)
        {
            for (int i = 0; i < n; i++) a[i] = Limb(rng);
        }

        private static BigInteger ToBig(ref Wide21 a, int n)
        {
            BigInteger v = 0;
            for (int i = n - 1; i >= 0; i--) v = (v << 64) | a[i];
            return v;
        }

        private static BigInteger ToBig(ref Wide33 a, int n)
        {
            BigInteger v = 0;
            for (int i = n - 1; i >= 0; i--) v = (v << 64) | a[i];
            return v;
        }

        private static BigInteger ToBig(ref Wide272 a, int n)
        {
            BigInteger v = 0;
            for (int i = n - 1; i >= 0; i--) v = (v << 64) | a[i];
            return v;
        }

        private static BigInteger ToBig(ref Wide544 a, int n)
        {
            BigInteger v = 0;
            for (int i = n - 1; i >= 0; i--) v = (v << 64) | a[i];
            return v;
        }

        // The explicit BigInteger -> ulong conversion throws for values >= 2^64,
        // so the low limb is taken with a mask, not a cast.
        private static readonly BigInteger _u64Mask = (BigInteger.One << 64) - 1;

        private static ulong Low64(BigInteger v) => (ulong)(v & _u64Mask);

        private static void FromBig(BigInteger v, ref Wide21 a, int n)
        {
            for (int i = 0; i < n; i++)
            {
                a[i] = Low64(v);
                v >>= 64;
            }
            Assert.True(v == 0, "value does not fit the buffer");
        }

        private static void FromBig(BigInteger v, ref Wide33 a, int n)
        {
            for (int i = 0; i < n; i++)
            {
                a[i] = Low64(v);
                v >>= 64;
            }
            Assert.True(v == 0, "value does not fit the buffer");
        }

        private static void FromBig(BigInteger v, ref Wide272 a, int n)
        {
            for (int i = 0; i < n; i++)
            {
                a[i] = Low64(v);
                v >>= 64;
            }
            Assert.True(v == 0, "value does not fit the buffer");
        }

        private static void FromBig(BigInteger v, ref Wide544 a, int n)
        {
            for (int i = 0; i < n; i++)
            {
                a[i] = Low64(v);
                v >>= 64;
            }
            Assert.True(v == 0, "value does not fit the buffer");
        }

        private static BigInteger Pow2(int bits) => BigInteger.One << bits;

        // Builds an operand from an explicit little-endian word list. Spelled out
        // rather than leaning on the framework constructor, whose two-ulong overload
        // orders arguments (high, low) — the opposite of this file's convention.
        private static UInt128 Pair(ulong lo, ulong hi) => (UInt128)lo | ((UInt128)hi << 64);

        // Shared operand fixtures for the 128x128 oracle tests: the same corner
        // pairs feed both the plain and the routed path, so a divergence between
        // the two multiplications can never hide in a fixture mismatch.
        private static readonly (UInt128, UInt128)[] MultiplicationEdgePairs =
        {
            (UInt128.Zero, UInt128.Zero),
            (UInt128.One, UInt128.MaxValue),
            (UInt128.MaxValue, UInt128.MaxValue),
            (Pair(1UL, 1UL), Pair(1UL, 1UL)),            // (2^64+1)^2
            (Pair(ulong.MaxValue, 0UL), Pair(1UL, 1UL)),  // (2^64-1) x (2^64+1) = 2^128-1
            (Pair(0UL, ulong.MaxValue), Pair(1UL, 1UL)),  // (2^128-2^64) x (2^64+1) = 2^192-2^64
            (Pair(0UL, 1UL), Pair(ulong.MaxValue, 0UL)),  // 2^64 x (2^64-1) = 2^128-2^64
            (Pair(ulong.MaxValue, 0UL), Pair(0UL, 1UL)),  // mirrored: (2^64-1) x 2^64 = 2^128-2^64
        };

        // ------------------------------------------------------------------
        // Scalar helpers
        // ------------------------------------------------------------------

        [Fact]
        public void LtU_MatchesUnsignedSemantics()
        {
            (ulong, ulong)[] pairs =
            {
                (0UL, 1UL), (1UL, 0UL), (0UL, 0UL), (ulong.MaxValue, ulong.MaxValue),
                (1UL << 63 - 1, 1UL << 63), (1UL << 63, 1UL << 63 - 1),
                (ulong.MaxValue, 1UL), (1UL, ulong.MaxValue),
                (1UL << 63, ulong.MaxValue), (0UL, 1UL << 63),
            };
            foreach ((ulong a, ulong b) in pairs)
            {
                Assert.Equal((BigInteger)a < (BigInteger)b, WideInt.LtU(a, b));
            }

            var rng = new Random(1);
            for (int i = 0; i < 500; i++)
            {
                ulong a = Limb(rng), b = Limb(rng);
                Assert.Equal((BigInteger)a < (BigInteger)b, WideInt.LtU(a, b));
            }
        }

        [Fact]
        public void Mul64x64_MatchesOracle()
        {
            var rng = new Random(2);
            for (int i = 0; i < 1000; i++)
            {
                ulong a = Limb(rng), b = Limb(rng);
                WideInt.Mul64x64(a, b, out ulong lo, out ulong hi);
                Assert.Equal((BigInteger)a * b, ((BigInteger)hi << 64) | lo);
            }

            ulong[] edges = { 0UL, 1UL, 2UL, 1UL << 32, 1UL << 32 - 1, 1UL << 63, ulong.MaxValue };
            foreach (ulong a in edges)
            {
                foreach (ulong b in edges)
                {
                    WideInt.Mul64x64(a, b, out ulong lo, out ulong hi);
                    Assert.Equal((BigInteger)a * b, ((BigInteger)hi << 64) | lo);
                }
            }
        }

        [Fact]
        public void DivRem128By64_MatchesOracle()
        {
            var rng = new Random(3);
            for (int i = 0; i < 1000; i++)
            {
                ulong d = Limb(rng) | (1UL << 63);               // normalized
                BigInteger xHi = (BigInteger)Limb(rng) % d;      // xHi < d
                ulong xLo = Limb(rng);
                BigInteger x = ((BigInteger)xHi << 64) | xLo;
                WideInt.DivRem128By64((ulong)xHi, xLo, d, out ulong q, out ulong r);
                Assert.Equal(x / d, q);
                Assert.Equal(x % d, r);
            }

            // Edges: maximal quotient, exact division, zero, odd divisor.
            (ulong, ulong, ulong)[] edges =
            {
                (1UL << 63, (1UL << 63) - 1, ulong.MaxValue),    // q = MaxValue
                (1UL << 63, (1UL << 63) - 1, 0UL),               // q = B - 2
                (1UL << 63, 0UL, 0UL),                           // zero
                ((1UL << 63) + 1, 0UL, 0UL),
                ((1UL << 63) + 1, 1UL << 63, 1UL << 63),
            };
            foreach ((ulong d, ulong xHi, ulong xLo) in edges)
            {
                BigInteger x = ((BigInteger)xHi << 64) | xLo;
                WideInt.DivRem128By64(xHi, xLo, d, out ulong q, out ulong r);
                Assert.Equal(x / d, q);
                Assert.Equal(x % d, r);
            }
        }

        [Fact]
        public void Mul128x128_MatchesOracle()
        {
            var rng = new Random(4);
            for (int i = 0; i < 500; i++)
            {
                UInt128 a = new(Limb(rng), Limb(rng));
                UInt128 b = new(Limb(rng), Limb(rng));
                UInt256 p = WideInt.Mul128x128(a, b);
                Assert.Equal((BigInteger)a * (BigInteger)b, (BigInteger)p);
            }

            foreach ((UInt128 a, UInt128 b) in MultiplicationEdgePairs)
            {
                UInt256 p = WideInt.Mul128x128(a, b);
                BigInteger expected = (BigInteger)a * (BigInteger)b;
                Assert.Equal(expected, (BigInteger)p);
                // Field-layout witness: decompose the oracle product into words
                // directly, so a transposition lying identically in the conversion
                // operators cannot cancel on both sides of the comparison.
                Assert.Equal(_u64Mask & expected, (BigInteger)p.L000);
                Assert.Equal(_u64Mask & (expected >> 64), (BigInteger)p.L001);
                Assert.Equal(_u64Mask & (expected >> 128), (BigInteger)p.L002);
                Assert.Equal(_u64Mask & (expected >> 192), (BigInteger)p.L003);
            }
        }

        [Fact]
        public void Mul128x128Routed_MatchesPlainAndOracle()
        {
            // The routed entry points must agree with the plain path AND with the
            // external oracle on the same operand matrix: the routing swaps WHERE
            // the partial products are multiplied (accelerator intrinsic vs C#),
            // never WHAT is multiplied.
            var rng = new Random(27);
            for (int i = 0; i < 500; i++)
            {
                UInt128 a = new(Limb(rng), Limb(rng));
                UInt128 b = new(Limb(rng), Limb(rng));
                UInt256 plain = WideInt.Mul128x128(a, b);
                UInt256 routed = WideInt.Mul128x128Routed<SoftwareAccelerator>(a, b);
                UInt256 routedDefault = WideInt.Mul128x128Routed<DefaultAccelerator>(a, b);
                Assert.Equal((BigInteger)a * (BigInteger)b, (BigInteger)routed);
                Assert.Equal((BigInteger)plain, (BigInteger)routed);
                Assert.Equal((BigInteger)routed, (BigInteger)routedDefault);
            }

            foreach ((UInt128 a, UInt128 b) in MultiplicationEdgePairs)
            {
                UInt256 routed = WideInt.Mul128x128Routed<SoftwareAccelerator>(a, b);
                UInt256 routedDefault = WideInt.Mul128x128Routed<DefaultAccelerator>(a, b);
                Assert.Equal((BigInteger)a * (BigInteger)b, (BigInteger)routed);
                Assert.Equal((BigInteger)a * (BigInteger)b, (BigInteger)routedDefault);
            }
        }

        [Fact]
        public void Mul256x64Routed_MatchesOracleModulo()
        {
            // A 256x64 product can need 320 bits, so this composite returns the
            // low 256 bits — the same fixed-buffer convention the AddWide-family
            // oracles use ("% modulus"). Callers that need the full value arrange
            // for it themselves: see the carry term in BaseAccelerator.Divide,
            // which folds lowProd >> 224 back in.
            var rng = new Random(28);
            BigInteger modulus = Pow2(256);
            for (int i = 0; i < 500; i++)
            {
                // Four independent limb draws: the full 256-bit range, so the
                // bits this composite wraps away are exercised here at the
                // primitive level, even though the division engine recovers
                // them separately via its carry term.
                ulong a0 = Limb(rng), a1 = Limb(rng), a2 = Limb(rng), a3 = Limb(rng);
                ulong b = Limb(rng);
                UInt256 a = (UInt256)a0 | ((UInt256)a1 << 64) | ((UInt256)a2 << 128) | ((UInt256)a3 << 192);
                UInt256 p = WideInt.Mul256x64Routed<SoftwareAccelerator>(a, b);
                UInt256 pDefault = WideInt.Mul256x64Routed<DefaultAccelerator>(a, b);
                BigInteger ea = (BigInteger)a0 | ((BigInteger)a1 << 64) | ((BigInteger)a2 << 128) | ((BigInteger)a3 << 192);
                Assert.Equal((ea * b) % modulus, (BigInteger)p);
                Assert.Equal((ea * b) % modulus, (BigInteger)pDefault);
            }

            (ulong, ulong, ulong, ulong, ulong)[] edges =
            {
                (0UL, 0UL, 0UL, 0UL, 0UL),                                              // zero times zero
                (1UL, 0UL, 0UL, 0UL, ulong.MaxValue),                                   // one times maximal multiplier
                (ulong.MaxValue, ulong.MaxValue, 0UL, 0UL, 1UL),                        // maximal 128-bit multiplicand
                (ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, 2UL),    // maximal 256-bit multiplicand, doubling
                (0UL, 0UL, 0UL, 1UL << 63, 3UL),                                        // 2^255 x 3: the product spills one bit past the buffer
                (1UL, 0UL, 0UL, 0UL, 1UL << 63),                                        // multiplier isolated at the signed-long sign position (2^63)
            };
            foreach ((ulong a0, ulong a1, ulong a2, ulong a3, ulong b) in edges)
            {
                UInt256 a = (UInt256)a0 | ((UInt256)a1 << 64) | ((UInt256)a2 << 128) | ((UInt256)a3 << 192);
                UInt256 p = WideInt.Mul256x64Routed<SoftwareAccelerator>(a, b);
                UInt256 pDefault = WideInt.Mul256x64Routed<DefaultAccelerator>(a, b);
                BigInteger ea = (BigInteger)a0 | ((BigInteger)a1 << 64) | ((BigInteger)a2 << 128) | ((BigInteger)a3 << 192);
                Assert.Equal((ea * b) % modulus, (BigInteger)p);
                Assert.Equal((ea * b) % modulus, (BigInteger)pDefault);
            }
        }

        // ------------------------------------------------------------------
        // Wide272 / Wide544
        // ------------------------------------------------------------------

        [Fact]
        public void AddWide272_MatchesOracle()
        {
            var rng = new Random(5);
            for (int i = 0; i < 300; i++)
            {
                int na = 1 + rng.Next(268), nb = 1 + rng.Next(268), ns = 1 + rng.Next(272);
                Wide272 a = new(), b = new(), s = new();
                FillRandom(ref a, na, rng);
                FillRandom(ref b, nb, rng);
                for (int k = na; k < 272; k++) a[k] = Limb(rng);   // unread garbage
                for (int k = nb; k < 272; k++) b[k] = Limb(rng);
                BigInteger ea = ToBig(ref a, na), eb = ToBig(ref b, nb);
                bool carry = WideInt.AddWide(ref a, na, ref b, nb, ref s, ns);
                BigInteger modulus = Pow2(64 * ns);
                Assert.Equal((ea + eb) % modulus, ToBig(ref s, ns));
                Assert.Equal(ea + eb >= modulus, carry);
            }

            // Carry chain through every limb, and aliasing (s == a).
            // (M - 1) + bb = M + (bb - 1): the carry is out and the result is bb - 1.
            Wide272 aa = new(), bb = new();
            for (int k = 0; k < 272; k++) { aa[k] = ulong.MaxValue; bb[k] = 1UL; }
            bool c2 = WideInt.AddWide(ref aa, 272, ref bb, 272, ref aa, 272);
            Assert.True(c2);
            Assert.Equal((Pow2(64 * 272) - 1) / (Pow2(64) - 1) - 1, ToBig(ref aa, 272));
        }

        [Fact]
        public void SubWide272_MatchesOracle()
        {
            var rng = new Random(6);
            for (int i = 0; i < 300; i++)
            {
                int na = 1 + rng.Next(268), nb = 1 + rng.Next(268), ns = 1 + rng.Next(272);
                Wide272 a = new(), b = new(), s = new();
                FillRandom(ref a, na, rng);
                FillRandom(ref b, nb, rng);
                for (int k = na; k < 272; k++) a[k] = Limb(rng);
                for (int k = nb; k < 272; k++) b[k] = Limb(rng);
                BigInteger ea = ToBig(ref a, na), eb = ToBig(ref b, nb);
                bool borrow = WideInt.SubWide(ref a, na, ref b, nb, ref s, ns);
                BigInteger modulus = Pow2(64 * ns);
                Assert.Equal(((ea - eb) % modulus + modulus) % modulus, ToBig(ref s, ns));
                Assert.Equal(ea < eb, borrow);
            }

            // Borrow chain through every limb, and aliasing (s == a).
            // 0 - bb mod 2^(64*272): limb 0 is all-ones, the sustained borrow
            // makes the rest 2^64 - 2.
            Wide272 aa = new(), bb = new();
            for (int k = 0; k < 272; k++) { aa[k] = 0UL; bb[k] = 1UL; }
            bool b2 = WideInt.SubWide(ref aa, 272, ref bb, 272, ref aa, 272);
            Assert.True(b2);
            BigInteger bbBig = (Pow2(64 * 272) - 1) / (Pow2(64) - 1);
            Assert.Equal(Pow2(64 * 272) - bbBig, ToBig(ref aa, 272));
        }

        [Fact]
        public void MulWide2_272_MatchesOracle()
        {
            var rng = new Random(7);
            for (int i = 0; i < 300; i++)
            {
                int na = 1 + rng.Next(270);
                Wide272 a = new(), p = new();
                FillRandom(ref a, na, rng);
                for (int k = na; k < 272; k++) a[k] = Limb(rng);
                ulong dLo = Limb(rng), dHi = Limb(rng);
                WideInt.MulWide2(ref a, na, dLo, dHi, ref p, na + 2);
                BigInteger ed = ((BigInteger)dHi << 64) | dLo;
                Assert.Equal(ToBig(ref a, na) * ed, ToBig(ref p, na + 2));
            }

            // Edges: zero, one, and maximal multiplier; all-ones multiplicand.
            (ulong, ulong)[] mults = { (0UL, 0UL), (1UL, 0UL), (ulong.MaxValue, ulong.MaxValue) };
            Wide272 aa = new();
            for (int k = 0; k < 270; k++) aa[k] = ulong.MaxValue;
            foreach ((ulong dLo, ulong dHi) in mults)
            {
                Wide272 p = new();
                WideInt.MulWide2(ref aa, 270, dLo, dHi, ref p, 272);
                BigInteger ed = ((BigInteger)dHi << 64) | dLo;
                Assert.Equal(ToBig(ref aa, 270) * ed, ToBig(ref p, 272));
            }
        }

        [Fact]
        public void MulWide_272_MatchesOracle()
        {
            var rng = new Random(8);
            for (int i = 0; i < 200; i++)
            {
                int na = 1 + rng.Next(268);
                int nb = 1 + rng.Next(System.Math.Min(268, 544 - na));
                int np = na + nb + rng.Next(3);
                Wide272 a = new(), b = new();
                Wide544 p = new();
                FillRandom(ref a, na, rng);
                FillRandom(ref b, nb, rng);
                for (int k = na; k < 272; k++) a[k] = Limb(rng);
                for (int k = nb; k < 272; k++) b[k] = Limb(rng);
                WideInt.MulWide(ref a, na, ref b, nb, ref p, np);
                Assert.Equal(ToBig(ref a, na) * ToBig(ref b, nb), ToBig(ref p, np));
            }
        }

        [Fact]
        public void MulWide_NearMaximalLimbsHitTheCarryCorner()
        {
            // The p1 + c corner: p1 <= B-2 (a 64x64 high part) and c <= 3, so nc = p1 + c
            // <= B+1. Uniform-random limbs never land within a few units of B-1, so pin the
            // corner deterministically: all limbs B-1 drives p1 to B-2 (the maximum) on every
            // column. Checked against the exact oracle on every MulWide overload.
            ulong max = ulong.MaxValue;

            Wide21 a21 = new(), b21 = new(), p21 = new();
            a21[0] = max; a21[1] = max;
            b21[0] = max; b21[1] = max;
            WideInt.MulWide(ref a21, 2, ref b21, 2, ref p21, 5);
            Assert.Equal(ToBig(ref a21, 2) * ToBig(ref b21, 2), ToBig(ref p21, 5));

            Wide33 a33 = new(), b33 = new(), p33 = new();
            a33[0] = max; a33[1] = max;
            b33[0] = max; b33[1] = max;
            WideInt.MulWide(ref a33, 2, ref b33, 2, ref p33, 5);
            Assert.Equal(ToBig(ref a33, 2) * ToBig(ref b33, 2), ToBig(ref p33, 5));

            Wide272 a272 = new(), b272 = new();
            Wide544 p544 = new();
            a272[0] = max; a272[1] = max;
            b272[0] = max; b272[1] = max;
            WideInt.MulWide(ref a272, 2, ref b272, 2, ref p544, 5);
            Assert.Equal(ToBig(ref a272, 2) * ToBig(ref b272, 2), ToBig(ref p544, 5));
        }

        [Fact]
        public void LimbIndexerThrowsOnOutOfRangeIndex()
        {
            // The bounds check turns a mistyped width into a loud failure instead of silent
            // addressing of adjacent memory. One out-of-range index per struct (the top of the
            // range and a negative), plus an in-range round trip.
            TwoOverPiSlice slice = new();
            Assert.Throws<IndexOutOfRangeException>(() => slice[11] = 1UL);
            Assert.Throws<IndexOutOfRangeException>(() => slice[-1] = 1UL);
            Wide21 w21 = new();
            Assert.Throws<IndexOutOfRangeException>(() => w21[21] = 1UL);
            Assert.Throws<IndexOutOfRangeException>(() => w21[-1] = 1UL);
            Wide33 w33 = new();
            Assert.Throws<IndexOutOfRangeException>(() => w33[33] = 1UL);
            Assert.Throws<IndexOutOfRangeException>(() => w33[-1] = 1UL);
            Wide272 w272 = new();
            Assert.Throws<IndexOutOfRangeException>(() => w272[272] = 1UL);
            Assert.Throws<IndexOutOfRangeException>(() => w272[-1] = 1UL);
            Wide544 w544 = new();
            Assert.Throws<IndexOutOfRangeException>(() => w544[544] = 1UL);
            Assert.Throws<IndexOutOfRangeException>(() => w544[-1] = 1UL);

            w21[20] = 1UL;
            Assert.Equal(1UL, w21[20]);
        }

        [Fact]
        public void ShiftLeft272_MatchesOracle()
        {
            var rng = new Random(9);
            for (int i = 0; i < 200; i++)
            {
                int na = 1 + rng.Next(272), ns = 1 + rng.Next(272);
                int bits = rng.Next(2000);
                Wide272 a = new(), s = new();
                FillRandom(ref a, na, rng);
                for (int k = na; k < 272; k++) a[k] = Limb(rng);
                BigInteger ea = ToBig(ref a, na);
                WideInt.ShiftLeft(ref a, na, bits, ref s, ns);
                BigInteger mask = Pow2(64 * ns) - 1;
                Assert.Equal((ea << bits) & mask, ToBig(ref s, ns));
            }

            // Word-aligned and aliased (bits < 64) shifts.
            Wide272 aa = new();
            aa[0] = 1UL;
            aa[1] = ulong.MaxValue;
            WideInt.ShiftLeft(ref aa, 2, 64, ref aa, 2);
            Assert.Equal(0UL, aa[0]);
            Assert.Equal(1UL, aa[1]);
        }

        [Fact]
        public void ShiftRight272_MatchesOracle()
        {
            var rng = new Random(10);
            for (int i = 0; i < 200; i++)
            {
                int na = 1 + rng.Next(272), ns = 1 + rng.Next(272);
                int bits = rng.Next(2000);
                Wide272 a = new(), s = new();
                FillRandom(ref a, na, rng);
                for (int k = na; k < 272; k++) a[k] = Limb(rng);
                BigInteger ea = ToBig(ref a, na);
                WideInt.ShiftRight(ref a, na, bits, ref s, ns);
                Assert.Equal((ea >> bits) & (Pow2(64 * ns) - 1), ToBig(ref s, ns));
            }

            // Aliased right shift.
            Wide272 aa = new();
            aa[0] = 1UL;
            aa[1] = ulong.MaxValue;
            WideInt.ShiftRight(ref aa, 2, 64, ref aa, 2);
            Assert.Equal(ulong.MaxValue, aa[0]);
            Assert.Equal(0UL, aa[1]);
        }

        [Fact]
        public void LeadingZeroCount272_MatchesOracle()
        {
            var rng = new Random(11);
            for (int i = 0; i < 200; i++)
            {
                int na = 1 + rng.Next(272);
                Wide272 a = new();
                FillRandom(ref a, na, rng);
                BigInteger ea = ToBig(ref a, na);
                int expected = ea == 0 ? 64 * na : 64 * na - (int)ea.GetBitLength();
                Assert.Equal(expected, WideInt.LeadingZeroCount(ref a, na));
            }

            // Top-limb patterns exercising every halving step.
            ulong[] tops = { 1UL, 1UL << 32, 1UL << 48, 1UL << 56, 1UL << 60, 1UL << 62, 1UL << 63, ulong.MaxValue };
            foreach (ulong top in tops)
            {
                Wide272 a = new();
                a[0] = 1UL;
                a[1] = top;
                // bitlength((top << 64) | 1) = 64 + bitlength(top), so the
                // leading-zero count of the 128-bit value is LZC(top).
                int expected = BitOperations.LeadingZeroCount(top);
                Assert.Equal(expected, WideInt.LeadingZeroCount(ref a, 2));
            }

            Wide272 zero = new();
            Assert.Equal(64 * 272, WideInt.LeadingZeroCount(ref zero, 272));
        }

        [Fact]
        public void LeadingZeroCount544_MatchesOracle()
        {
            var rng = new Random(12);
            for (int i = 0; i < 100; i++)
            {
                int na = 1 + rng.Next(544);
                Wide544 a = new();
                FillRandom(ref a, na, rng);
                BigInteger ea = ToBig(ref a, na);
                int expected = ea == 0 ? 64 * na : 64 * na - (int)ea.GetBitLength();
                Assert.Equal(expected, WideInt.LeadingZeroCount(ref a, na));
            }

            Wide544 zero = new();
            Assert.Equal(64 * 544, WideInt.LeadingZeroCount(ref zero, 544));
        }

        // ------------------------------------------------------------------
        // DivWide (general Knuth D)
        // ------------------------------------------------------------------

        private static void CheckDivWide(int na, int nd, BigInteger ea, BigInteger ed)
        {
            Wide544 a = new();
            Wide272 d = new(), q = new(), r = new(), scratch = new();
            FromBig(ea, ref a, na);
            FromBig(ed, ref d, nd);
            var aSnap = (Wide544)a;
            var dSnap = (Wide272)d;
            WideInt.DivWide(ref a, na, ref d, nd, ref q, na + 1, ref r, nd, ref scratch, nd + 1);
            Assert.Equal(aSnap, a);
            Assert.Equal(dSnap, d);
            BigInteger eq = na < nd ? 0 : ea / ed;
            BigInteger er = na < nd ? ea : ea % ed;
            Assert.Equal(eq, ToBig(ref q, na + 1));
            Assert.Equal(er, ToBig(ref r, nd));
        }

        [Fact]
        public void DivWide_MatchesOracle()
        {
            var rng = new Random(13);
            for (int i = 0; i < 200; i++)
            {
                int na = 1 + rng.Next(268);
                int nd = 1 + rng.Next(268);
                Wide544 a = new();
                Wide272 d = new();
                FillRandom(ref a, na, rng);
                FillRandom(ref d, nd, rng);
                d[nd - 1] |= 1UL;                       // true width (nonzero top limb)
                // With a nonzero top limb the precondition a < d * B^(na-nd+1)
                // (or a < d for na < nd) holds automatically.
                CheckDivWide(na, nd, ToBig(ref a, na), ToBig(ref d, nd));
            }
        }

        [Fact]
        public void DivWide_Adversarial()
        {
            var rng = new Random(14);
            for (int na = 1; na <= 8; na++)
            {
                for (int nd = 1; nd <= 8; nd++)
                {
                    BigInteger BpowNd = Pow2(64 * nd);
                    BigInteger BpowNa = Pow2(64 * na);
                    // DivWide requires a true-width divisor (d[nd-1] != 0), so the
                    // "small" case is the smallest true-width value: a power of two
                    // (top limb = 1, nu = 63). A literal 1 would have a zero top
                    // limb for nd > 1 and violate the precondition.
                    BigInteger dSmall = Pow2(64 * (nd - 1));
                    BigInteger dNorm = Pow2(64 * (nd - 1)) | 1;                 // nu = 63
                    BigInteger dTopBit = Pow2(64 * (nd - 1) + 63);              // nu = 0
                    BigInteger dTopMinus = Pow2(64 * (nd - 1) + 63) - Pow2(64 * (nd - 1)); // nu = 1
                    BigInteger dAllOnes = BpowNd - 1;
                    BigInteger dRand = 0;
                    for (int k = 0; k < nd; k++) dRand |= (BigInteger)Limb(rng) << (64 * k);
                    dRand |= Pow2(64 * (nd - 1));                               // true width

                    BigInteger[] ds = { dSmall, dNorm, dTopBit, dTopMinus, dAllOnes, dRand };
                    foreach (BigInteger d in ds)
                    {
                        BigInteger split = na >= nd ? Pow2(64 * (na - nd)) : BigInteger.One;
                        BigInteger[] as_ =
                        {
                            BpowNa - 1,                                   // all ones
                            d * split,                                    // exact power-of-base split
                            d * split - 1,                                // quotient-width transition
                            d * split + d - 1,
                            na >= nd ? d * Pow2(64 * (na - nd + 1)) - 1 : d - 1,  // max quotient / short
                            na >= nd ? d : d - 1,                         // same-length boundary
                        };
                        foreach (BigInteger a in as_)
                        {
                            if (a < 0 || a >= BpowNa) continue;
                            if (na >= nd && a >= d * Pow2(64 * (na - nd + 1))) continue;
                            if (na < nd && a >= d) continue;
                            CheckDivWide(na, nd, a, d);
                        }
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // DivWide1 (single-limb divisor)
        // ------------------------------------------------------------------

        private static void CheckDivWide1(int na, BigInteger ea, ulong d)
        {
            Wide544 a = new();
            Wide272 q = new(), r = new();
            FromBig(ea, ref a, na);
            var aSnap = (Wide544)a;
            WideInt.DivWide1(ref a, na, d, ref q, na + 1, ref r, 1);
            Assert.Equal(aSnap, a);
            BigInteger ed = d;
            Assert.Equal(ea / ed, ToBig(ref q, na + 1));
            Assert.Equal(ea % ed, (BigInteger)r[0]);
        }

        [Fact]
        public void DivWide1_MatchesOracle()
        {
            var rng = new Random(15);
            for (int i = 0; i < 300; i++)
            {
                int na = 1 + rng.Next(268);
                ulong d = Limb(rng);
                if (d == 0UL) d = 1UL;
                Wide544 a = new();
                FillRandom(ref a, na, rng);
                CheckDivWide1(na, ToBig(ref a, na), d);
            }

            // Edges across the normalization spectrum.
            ulong[] ds = { 1UL, 2UL, 1UL << 63 - 1, 1UL << 63, ulong.MaxValue };
            foreach (ulong d in ds)
            {
                Wide544 a = new();
                for (int k = 0; k < 268; k++) a[k] = ulong.MaxValue;
                CheckDivWide1(268, ToBig(ref a, 268), d);
            }

            CheckDivWide1(5, 0, 7UL);
        }

        // ------------------------------------------------------------------
        // SqrtWide (Newton step)
        // ------------------------------------------------------------------

        private static BigInteger FloorSqrt(BigInteger n)
        {
            if (n == 0) return 0;
            BigInteger x = Pow2(((int)n.GetBitLength() + 1) / 2);
            while (true)
            {
                BigInteger y = (x + n / x) >> 1;
                if (y >= x) break;
                x = y;
            }
            while ((x + 1) * (x + 1) <= n) x++;
            while (x * x > n) x--;
            return x;
        }

        [Fact]
        public void SqrtWide_FollowsNewtonOrbit()
        {
            var rng = new Random(16);
            for (int i = 0; i < 40; i++)
            {
                int nn = 1 + rng.Next(264);
                Wide544 n = new();
                FillRandom(ref n, nn, rng);
                BigInteger en = ToBig(ref n, nn);
                if (en == 0) continue;

                Wide272 x = new(), q = new(), r = new(), scratch = new();
                BigInteger ex = Pow2(((int)en.GetBitLength() + 1) / 2);   // overestimate of sqrt(n)
                int nx = System.Math.Max(1, ((int)ex.GetBitLength() + 63) / 64);
                FromBig(ex, ref x, nx);
                // DivWide precondition: n < x * B^(nn-nx+1).
                while (en >= ex * Pow2(64 * (nn - nx + 1)))
                {
                    nx++;
                    FromBig(ex, ref x, nx);
                }

                for (int k = 0; k < 16; k++)
                {
                    BigInteger oracle = (ex + en / ex) >> 1;
                    var nSnap = (Wide544)n;
                    WideInt.SqrtWide(ref n, nn, ref x, nx, ref q, nn + 1, ref r, nx, ref scratch, nx + 1);
                    Assert.Equal(nSnap, n);
                    Assert.Equal(oracle, ToBig(ref x, nx));
                    ex = oracle;
                }

                BigInteger fs = FloorSqrt(en);
                Assert.True(ex == fs || ex == fs + 1, $"x = {ex}, floor(sqrt) = {fs}");
            }
        }

        [Fact]
        public void SqrtWide_PerfectSquares()
        {
            var rng = new Random(17);
            for (int i = 0; i < 10; i++)
            {
                int nm = 1 + rng.Next(132);
                Wide272 m = new();
                FillRandom(ref m, nm, rng);
                BigInteger em = ToBig(ref m, nm);
                if (em == 0) continue;
                BigInteger en = em * em;
                int nn = System.Math.Min(544, ((int)en.GetBitLength() + 63) / 64);
                Wide544 n = new();
                FromBig(en, ref n, nn);

                Wide272 x = new(), q = new(), r = new(), scratch = new();
                BigInteger ex = Pow2(((int)en.GetBitLength() + 1) / 2);
                int nx = System.Math.Max(1, ((int)ex.GetBitLength() + 63) / 64);
                FromBig(ex, ref x, nx);
                while (en >= ex * Pow2(64 * (nn - nx + 1)))
                {
                    nx++;
                    FromBig(ex, ref x, nx);
                }
                for (int k = 0; k < 16; k++)
                {
                    WideInt.SqrtWide(ref n, nn, ref x, nx, ref q, nn + 1, ref r, nx, ref scratch, nx + 1);
                    ex = (ex + en / ex) >> 1;
                }
                Assert.Equal(em, ex);
            }
        }

        // ------------------------------------------------------------------
        // Wide33 / Wide21 (the S1 stage shapes)
        // ------------------------------------------------------------------

        [Fact]
        public void AddWide33_MatchesOracle()
        {
            var rng = new Random(18);
            for (int i = 0; i < 200; i++)
            {
                int na = 1 + rng.Next(33), nb = 1 + rng.Next(33), ns = 1 + rng.Next(33);
                Wide33 a = new(), b = new(), s = new();
                FillRandom(ref a, na, rng);
                FillRandom(ref b, nb, rng);
                for (int k = na; k < 33; k++) a[k] = Limb(rng);
                for (int k = nb; k < 33; k++) b[k] = Limb(rng);
                BigInteger ea = ToBig(ref a, na), eb = ToBig(ref b, nb);
                bool carry = WideInt.AddWide(ref a, na, ref b, nb, ref s, ns);
                BigInteger modulus = Pow2(64 * ns);
                Assert.Equal((ea + eb) % modulus, ToBig(ref s, ns));
                Assert.Equal(ea + eb >= modulus, carry);
            }
        }

        [Fact]
        public void SubWide33_MatchesOracle()
        {
            var rng = new Random(19);
            for (int i = 0; i < 200; i++)
            {
                int na = 1 + rng.Next(33), nb = 1 + rng.Next(33), ns = 1 + rng.Next(33);
                Wide33 a = new(), b = new(), s = new();
                FillRandom(ref a, na, rng);
                FillRandom(ref b, nb, rng);
                for (int k = na; k < 33; k++) a[k] = Limb(rng);
                for (int k = nb; k < 33; k++) b[k] = Limb(rng);
                BigInteger ea = ToBig(ref a, na), eb = ToBig(ref b, nb);
                bool borrow = WideInt.SubWide(ref a, na, ref b, nb, ref s, ns);
                BigInteger modulus = Pow2(64 * ns);
                Assert.Equal(((ea - eb) % modulus + modulus) % modulus, ToBig(ref s, ns));
                Assert.Equal(ea < eb, borrow);
            }
        }

        [Fact]
        public void MulWide2_21_MatchesOracle()
        {
            var rng = new Random(20);
            for (int i = 0; i < 200; i++)
            {
                // na + 2 (the product width) must fit the 21-limb buffer.
                int na = 1 + rng.Next(19);
                Wide21 a = new(), p = new();
                FillRandom(ref a, na, rng);
                for (int k = na; k < 21; k++) a[k] = Limb(rng);
                ulong dLo = Limb(rng), dHi = Limb(rng);
                WideInt.MulWide2(ref a, na, dLo, dHi, ref p, na + 2);
                BigInteger ed = ((BigInteger)dHi << 64) | dLo;
                Assert.Equal(ToBig(ref a, na) * ed, ToBig(ref p, na + 2));
            }
        }

        [Fact]
        public void Shifts21_33_MatchOracle()
        {
            var rng = new Random(21);
            for (int i = 0; i < 100; i++)
            {
                int bits = rng.Next(2000);

                int na = 1 + rng.Next(21), ns = 1 + rng.Next(21);
                Wide21 a = new(), s = new();
                FillRandom(ref a, na, rng);
                for (int k = na; k < 21; k++) a[k] = Limb(rng);
                BigInteger ea = ToBig(ref a, na);
                WideInt.ShiftLeft(ref a, na, bits, ref s, ns);
                Assert.Equal((ea << bits) & (Pow2(64 * ns) - 1), ToBig(ref s, ns));
                WideInt.ShiftRight(ref a, na, bits, ref s, ns);
                Assert.Equal((ea >> bits) & (Pow2(64 * ns) - 1), ToBig(ref s, ns));

                na = 1 + rng.Next(33);
                ns = 1 + rng.Next(33);
                Wide33 c = new(), t = new();
                FillRandom(ref c, na, rng);
                for (int k = na; k < 33; k++) c[k] = Limb(rng);
                BigInteger ec = ToBig(ref c, na);
                WideInt.ShiftRight(ref c, na, bits, ref t, ns);
                Assert.Equal((ec >> bits) & (Pow2(64 * ns) - 1), ToBig(ref t, ns));
            }
        }

        [Fact]
        public void LeadingZeroCount21_MatchesOracle()
        {
            var rng = new Random(22);
            for (int i = 0; i < 100; i++)
            {
                int na = 1 + rng.Next(21);
                Wide21 a = new();
                FillRandom(ref a, na, rng);
                BigInteger ea = ToBig(ref a, na);
                int expected = ea == 0 ? 64 * na : 64 * na - (int)ea.GetBitLength();
                Assert.Equal(expected, WideInt.LeadingZeroCount(ref a, na));
            }
        }

        [Fact]
        public void AddShifted33_MatchesOracle()
        {
            var rng = new Random(23);
            for (int i = 0; i < 300; i++)
            {
                Wide33 dest = new();
                FillRandom(ref dest, 33, rng);
                int bitOffset = rng.Next(2300);
                ulong w0 = Limb(rng), w1 = Limb(rng), w2 = Limb(rng), w3 = Limb(rng);
                BigInteger edest = ToBig(ref dest, 33);
                BigInteger addend = ((BigInteger)w3 << 64) | (BigInteger)w2;
                addend = (addend << 64) | (BigInteger)w1;
                addend = (addend << 64) | (BigInteger)w0;
                addend <<= bitOffset;
                bool overflow = WideInt.AddShifted(ref dest, bitOffset, w0, w1, w2, w3);
                BigInteger modulus = Pow2(64 * 33);
                Assert.Equal((edest + addend) % modulus, ToBig(ref dest, 33));
                Assert.Equal(edest + addend >= modulus, overflow);
            }
        }

        [Fact]
        public void AddBit33_MatchesOracle()
        {
            var rng = new Random(24);
            for (int i = 0; i < 300; i++)
            {
                Wide33 a = new();
                FillRandom(ref a, 33, rng);
                int bit = rng.Next(2300);
                BigInteger ea = ToBig(ref a, 33);
                WideInt.AddBit(ref a, bit);
                BigInteger modulus = Pow2(64 * 33);
                Assert.Equal((ea + Pow2(bit)) % modulus, ToBig(ref a, 33));
            }

            // Pin the carry-propagation bug class per residue: the target limb wraps, and the
            // limb above is all ones so the carry must chain. For k = 0 the wrap lands on
            // exactly zero; for every other residue it lands on a nonzero value, which a
            // zero-test carry check would miss.
            for (int k = 0; k < 64; k++)
            {
                Wide33 a = new();
                a[5] = k switch
                {
                    0 => ulong.MaxValue,
                    63 => 0x8000000000000001UL,
                    _ => ulong.MaxValue - (1UL << k) + 1,
                };
                a[6] = ulong.MaxValue;
                int bit = 5 * 64 + k;
                BigInteger ea = ToBig(ref a, 33);
                WideInt.AddBit(ref a, bit);
                Assert.Equal((ea + Pow2(bit)) % Pow2(64 * 33), ToBig(ref a, 33));
            }

            // Bits beyond the buffer are a no-op.
            Wide33 ab = new();
            FillRandom(ref ab, 33, rng);
            BigInteger eb = ToBig(ref ab, 33);
            WideInt.AddBit(ref ab, 64 * 33);
            Assert.Equal(eb, ToBig(ref ab, 33));

            // Carry chain through the top of the buffer.
            Wide33 aa = new();
            for (int k = 30; k < 33; k++) aa[k] = ulong.MaxValue;
            WideInt.AddBit(ref aa, 30 * 64);
            Assert.Equal(0UL, aa[30]);
            Assert.Equal(0UL, aa[31]);
            Assert.Equal(0UL, aa[32]);
        }

        // ------------------------------------------------------------------
        // White-box: the nd >= 3 product/window safety net
        // ------------------------------------------------------------------

        [Fact]
        public void TopProductExceedsGeneral_BranchCoverage()
        {
            MethodInfo method = typeof(WideInt).GetMethod(
                "TopProductExceedsGeneral", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("TopProductExceedsGeneral is missing");

            var rng = new Random(25);
            for (int i = 0; i < 300; i++)
            {
                int nd = 3 + rng.Next(5);
                Wide272 d = new(), r = new(), scratch = new();
                FillRandom(ref d, nd, rng);
                d[nd - 1] |= 1UL << 63;
                FillRandom(ref r, nd, rng);
                ulong mu = Limb(rng);
                ulong ai = Limb(rng);

                // Reproduce the 192-bit quantities the helper derives.
                WideInt.Mul64x64(d[nd - 1], mu, out ulong h0, out ulong h1);
                WideInt.Mul64x64(d[nd - 2], mu, out _, out ulong g1);
                ulong s0 = h0 + g1;
                ulong kc = WideInt.LtU(s0, h0) ? 1UL : 0UL;
                ulong pMin = h1 + kc;

                bool Invoke() => (bool)method.Invoke(null, new object[] { d, nd, mu, r, ai, scratch })!;

                // Oracle: full product vs the window (ai, r[0], ..., r[nd-1]).
                // The window is the bring-down a[i] + B*r: a[i] at the bottom,
                // r[nd-1] at the top (matching the helper's "top digit is
                // r[nd-1]"). Build it as (r << 64) | ai, not the reversal.
                bool Oracle()
                {
                    BigInteger p = 0;
                    for (int k = nd - 1; k >= 0; k--) p = (p << 64) | d[k];
                    p *= mu;
                    BigInteger w = 0;
                    for (int k = nd - 1; k >= 0; k--) w = (w << 64) | r[k];
                    w = (w << 64) | ai;
                    return p > w;
                }

                // Certain-exceeds: window top below the minimal product top.
                if (pMin > 0)
                {
                    r[nd - 1] = pMin - 1;
                    Assert.True(Invoke());
                }
                // Certain-below: window top above the maximal product top.
                if (pMin < ulong.MaxValue - 1)
                {
                    r[nd - 1] = pMin + 2;
                    Assert.False(Invoke());
                }
                // Tie at the top: next digit below the bound exceeds outright.
                if (s0 > 0)
                {
                    r[nd - 1] = pMin;
                    r[nd - 2] = s0 - 1;
                    Assert.True(Invoke());
                }
                // Tie at the top, next digit at the bound: the fallback decides.
                r[nd - 1] = pMin;
                r[nd - 2] = s0;
                Assert.Equal(Oracle(), Invoke());
                // One above the top: the fallback decides.
                r[nd - 1] = pMin + 1;
                Assert.Equal(Oracle(), Invoke());

                // Fallback outcomes: window equal to / above / below the product.
                // Set the window fresh from the product for each case: a +1 then
                // -1 on the low limb would cancel (leaving window == product), so
                // the offsets must be applied to a clean baseline, not accumulated.
                BigInteger p = 0;
                for (int k = nd - 1; k >= 0; k--) p = (p << 64) | d[k];
                p *= mu;
                void SetWindow(BigInteger w)
                {
                    ai = Low64(w);
                    for (int k = 1; k <= nd; k++) r[k - 1] = Low64(w >> (64 * k));
                }
                SetWindow(p);                                 // window == product
                Assert.False(Invoke());
                SetWindow(p + 1);                             // window = product + 1
                Assert.False(Invoke());
                if (mu != 0UL)                                // window = product - 1
                {
                    SetWindow(p - 1);
                    Assert.True(Invoke());
                }
            }
        }

        [Fact]
        public void FixFinalRemainder_AdjustsUntilBelow()
        {
            MethodInfo method = typeof(WideInt).GetMethod(
                "FixFinalRemainder", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("FixFinalRemainder is missing");

            var rng = new Random(26);
            for (int i = 0; i < 100; i++)
            {
                int nd = 1 + rng.Next(8);
                Wide272 q = new(), r = new(), d = new();
                FillRandom(ref d, nd, rng);
                d[nd - 1] |= 1UL << 63;
                BigInteger ed = ToBig(ref d, nd);

                // r = k * d for k in {0, 1, 2}: expect q[0] += k, r -= k * d.
                int k = rng.Next(3);
                BigInteger er = ed * k;
                if (er >= Pow2(64 * nd))
                {
                    ed /= 2;                                    // keep k * d in nd limbs
                    er = ed * k;
                    FromBig(ed, ref d, nd);
                }
                FromBig(er, ref r, nd);
                var dSnap = (Wide272)d;
                object[] args = new object[] { q, 272, r, d, nd };
                method.Invoke(null, args);
                // ref parameters come back through the args array, not the locals.
                q = (Wide272)args[0];
                r = (Wide272)args[2];
                d = (Wide272)args[3];
                Assert.Equal(dSnap, d);
                Assert.Equal((BigInteger)q[0], k);
                Assert.Equal(BigInteger.Zero, ToBig(ref r, nd));
            }
        }
    }
}
