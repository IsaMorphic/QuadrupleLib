/*
 *  Copyright 2024-2026 Chosen Few Software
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

using System.Numerics;

namespace QuadrupleLib.Utilities
{
    /// <summary>
    /// Unsigned 256-bit integer held as four flat 64-bit words, little-endian: word <c>i</c>
    /// holds bit range [64i, 64(i+1)); <c>L000</c> is the least-significant word. The flat
    /// layout is the shape assumed by the ILGPU-oriented code, but the accessor differs from the
    /// limb structs': those hand out a <c>ref</c> to the backing field, so callers read and write
    /// through it, whereas this type is immutable and exposes a read-only value indexer.
    /// The word fields are readonly, set only at construction: instances are immutable, and a
    /// value placed in a hash-based collection can never have its invariants invalidated.
    /// </summary>
    public struct UInt256 : IEquatable<UInt256>, IComparable<UInt256>, IComparable
    {
        public readonly ulong L000;   // least-significant word (bits [0, 64))
        public readonly ulong L001;
        public readonly ulong L002;
        public readonly ulong L003;

        /// <summary>
        /// Limb <paramref name="i"/> (little-endian) as a word value, for in-assembly callers.
        /// An index outside the 4 limbs reads as zero, which the shift operators rely on:
        /// <c>&gt;&gt;</c> addresses words <c>ws</c>..<c>ws+3</c> and <c>&lt;&lt;</c> addresses
        /// <c>-ws-1</c>..<c>3-ws</c>, each expecting the bits beyond the register to read as zero.
        /// The limb structs take the opposite stance and throw, since their callers guard the index
        /// beforehand and an out-of-range read there means a mistyped width.
        /// </summary>
        internal ulong this[int i] => WordAt(this, i);

        public static UInt256 Zero => new();

        public static UInt256 One => new(1, 0, 0, 0);

        public static UInt256 MinValue => new();

        public static UInt256 MaxValue => ~Zero;

        private UInt256(ulong w0, ulong w1, ulong w2, ulong w3)
        {
            L000 = w0;
            L001 = w1;
            L002 = w2;
            L003 = w3;
        }

        private static ulong WordAt(UInt256 n, int i)
            => i switch { 0 => n.L000, 1 => n.L001, 2 => n.L002, 3 => n.L003, _ => 0UL };

        // Word-level carry/borrow detectors. The bit-level generator/propagator identities do
        // not transfer to whole words (they compute the carry out of bit 0, not bit 63), so
        // detection compares the wrapped sums.
        private static ulong CarryOut(ulong x, ulong y, ulong cin)
        {
            ulong s = x + y;
            return (s < x ? 1UL : 0UL) | (s + cin < s ? 1UL : 0UL);
        }

        private static ulong BorrowOut(ulong x, ulong y, ulong bin)
        {
            ulong d = x - y;
            return (x < y ? 1UL : 0UL) | (d < bin ? 1UL : 0UL);
        }

        public static explicit operator UInt256(BigInteger n)
        {
            // Split through the existing conversion lattice: the low and high 128-bit lanes,
            // then each lane down to its two words. Sign-folded inputs behave as before.
            UInt128 lo = (UInt128)(n & UInt128.MaxValue);
            UInt128 hi = (UInt128)(n >> 128);
            return new UInt256((ulong)lo, (ulong)(lo >> 64), (ulong)hi, (ulong)(hi >> 64));
        }

        public static implicit operator BigInteger(UInt256 n)
        {
            BigInteger v = n.L003;
            v = (v << 64) | n.L002;
            v = (v << 64) | n.L001;
            v = (v << 64) | n.L000;
            return v;
        }

        public static implicit operator UInt256(UInt128 n)
        {
            return new UInt256((ulong)n, (ulong)(n >> 64), 0, 0);
        }

        public static explicit operator UInt128(UInt256 n)
        {
            return new UInt128(n.L001, n.L000);
        }

        public static explicit operator UInt256(Int128 n)
        {
            UInt128 u = (UInt128)n;
            return new UInt256((ulong)u, (ulong)(u >> 64), 0, 0);
        }

        public static explicit operator Int128(UInt256 n)
        {
            return (Int128)(UInt128)n;
        }

        public static implicit operator UInt256(ulong n)
        {
            return new UInt256(n, 0, 0, 0);
        }

        public static explicit operator ulong(UInt256 n)
        {
            return n.L000;
        }

        public static explicit operator UInt256(long n)
        {
            // Widen through the BCL conversion, then split into words. The split must not
            // operate on the signed operand directly: C# masks shift distances by the operand
            // width, so (ulong)(n >> 64) would collapse to (ulong)n.
            UInt128 u = (UInt128)n;
            return new UInt256((ulong)u, (ulong)(u >> 64), 0, 0);
        }

        public static explicit operator long(UInt256 n)
        {
            return (long)n.L000;
        }

        public static implicit operator UInt256(uint n)
        {
            return new UInt256(n, 0, 0, 0);
        }

        public static explicit operator uint(UInt256 n)
        {
            return (uint)n.L000;
        }

        public static explicit operator UInt256(int n)
        {
            UInt128 u = (UInt128)n;
            return new UInt256((ulong)u, (ulong)(u >> 64), 0, 0);
        }

        public static explicit operator int(UInt256 n)
        {
            return (int)n.L000;
        }

        public static UInt256 operator +(UInt256 a, UInt256 b)
        {
            ulong s0 = a.L000 + b.L000;
            ulong c0 = CarryOut(a.L000, b.L000, 0);
            ulong s1 = a.L001 + b.L001 + c0;
            ulong c1 = CarryOut(a.L001, b.L001, c0);
            ulong s2 = a.L002 + b.L002 + c1;
            ulong c2 = CarryOut(a.L002, b.L002, c1);
            ulong s3 = a.L003 + b.L003 + c2;
            return new UInt256(s0, s1, s2, s3);
        }

        public static UInt256 operator ++(UInt256 n)
        {
            return n + One;
        }

        public static UInt256 operator -(UInt256 a, UInt256 b)
        {
            ulong d0 = a.L000 - b.L000;
            ulong b0 = BorrowOut(a.L000, b.L000, 0);
            ulong d1 = a.L001 - b.L001 - b0;
            ulong b1 = BorrowOut(a.L001, b.L001, b0);
            ulong d2 = a.L002 - b.L002 - b1;
            ulong b2 = BorrowOut(a.L002, b.L002, b1);
            ulong d3 = a.L003 - b.L003 - b2;
            return new UInt256(d0, d1, d2, d3);
        }

        public static UInt256 operator --(UInt256 n)
        {
            return n - One;
        }

        /// <summary>
        /// Logical right shift by <paramref name="amt"/> bits. An amount outside [0, 256) shifts
        /// every bit out, so the result is <see cref="Zero"/>; the count is deliberately not masked.
        /// The CLR masks it for <see cref="long"/> only because the hardware stores the count in six
        /// bits, which would make <c>x &gt;&gt; 64</c> equal <c>x</c> — wrong for a 256-bit integer.
        /// </summary>
        public static UInt256 operator >>(UInt256 n, int amt)
        {
            if (amt == 0) return n;
            if (amt < 0 || amt >= 256) return Zero;
            int ws = amt >> 6;
            int bs = amt & 63;
            if (bs == 0)
            {
                return new UInt256(WordAt(n, ws), WordAt(n, ws + 1), WordAt(n, ws + 2), WordAt(n, ws + 3));
            }
            ulong w0 = (WordAt(n, ws) >> bs) | (WordAt(n, ws + 1) << (64 - bs));
            ulong w1 = (WordAt(n, ws + 1) >> bs) | (WordAt(n, ws + 2) << (64 - bs));
            ulong w2 = (WordAt(n, ws + 2) >> bs) | (WordAt(n, ws + 3) << (64 - bs));
            ulong w3 = WordAt(n, ws + 3) >> bs;
            return new UInt256(w0, w1, w2, w3);
        }

        /// <summary>
        /// Left shift by <paramref name="amt"/> bits. An amount outside [0, 256) shifts every bit
        /// out, so the result is <see cref="Zero"/>; the count is deliberately not masked. Window
        /// builders rely on this: composing <c>(lo &gt;&gt; s) | (hi &lt;&lt; (256 - s))</c> evaluates
        /// <c>hi &lt;&lt; 256</c> when <c>s == 0</c>, which must vanish rather than fold back onto
        /// <c>hi</c>. Masking the count, as the CLR does for <see cref="long"/>, would reintroduce
        /// the upper bits into the low window.
        /// </summary>
        public static UInt256 operator <<(UInt256 n, int amt)
        {
            if (amt == 0) return n;
            if (amt < 0 || amt >= 256) return Zero;
            int ws = amt >> 6;
            int bs = amt & 63;
            if (bs == 0)
            {
                return new UInt256(WordAt(n, -ws), WordAt(n, 1 - ws), WordAt(n, 2 - ws), WordAt(n, 3 - ws));
            }
            ulong w0 = (WordAt(n, -ws) << bs) | (WordAt(n, -ws - 1) >> (64 - bs));
            ulong w1 = (WordAt(n, 1 - ws) << bs) | (WordAt(n, -ws) >> (64 - bs));
            ulong w2 = (WordAt(n, 2 - ws) << bs) | (WordAt(n, 1 - ws) >> (64 - bs));
            ulong w3 = (WordAt(n, 3 - ws) << bs) | (WordAt(n, 2 - ws) >> (64 - bs));
            return new UInt256(w0, w1, w2, w3);
        }

        public static UInt256 operator &(UInt256 a, UInt256 b)
        {
            return new UInt256(a.L000 & b.L000, a.L001 & b.L001, a.L002 & b.L002, a.L003 & b.L003);
        }

        public static UInt256 operator |(UInt256 a, UInt256 b)
        {
            return new UInt256(a.L000 | b.L000, a.L001 | b.L001, a.L002 | b.L002, a.L003 | b.L003);
        }

        public static UInt256 operator ^(UInt256 a, UInt256 b)
        {
            return new UInt256(a.L000 ^ b.L000, a.L001 ^ b.L001, a.L002 ^ b.L002, a.L003 ^ b.L003);
        }

        public static UInt256 operator ~(UInt256 n)
        {
            return new UInt256(~n.L000, ~n.L001, ~n.L002, ~n.L003);
        }

        public static UInt256 LeadingZeroCount(UInt256 n)
        {
            UInt128 hi = (UInt128)(n >> 128);
            return hi == 0
                ? 128 + UInt128.LeadingZeroCount((UInt128)n)
                : UInt128.LeadingZeroCount(hi);
        }

        public static UInt256 TrailingZeroCount(UInt256 n)
        {
            UInt128 lo = (UInt128)n;
            return lo == 0
                ? 128 + UInt128.TrailingZeroCount((UInt128)(n >> 128))
                : UInt128.TrailingZeroCount(lo);
        }

        public static UInt256 PopCount(UInt256 n)
        {
            return UInt128.PopCount((UInt128)n) + (UInt256)UInt128.PopCount((UInt128)(n >> 128));
        }

        public static UInt256 Min(UInt256 a, UInt256 b)
        {
            return a < b ? a : b;
        }

        public static UInt256 Max(UInt256 a, UInt256 b)
        {
            return a > b ? a : b;
        }

        public static bool operator >(UInt256 a, UInt256 b)
        {
            return a.CompareTo(b) > 0;
        }

        public static bool operator <(UInt256 a, UInt256 b)
        {
            return a.CompareTo(b) < 0;
        }

        public static bool operator >=(UInt256 a, UInt256 b)
        {
            return a.CompareTo(b) >= 0;
        }

        public static bool operator <=(UInt256 a, UInt256 b)
        {
            return a.CompareTo(b) <= 0;
        }

        public int CompareTo(UInt256 other)
        {
            if (other.L003 != L003) return L003 < other.L003 ? -1 : 1;
            if (other.L002 != L002) return L002 < other.L002 ? -1 : 1;
            if (other.L001 != L001) return L001 < other.L001 ? -1 : 1;
            return L000.CompareTo(other.L000);
        }

        public int CompareTo(object? obj)
        {
            return obj is UInt256 @int ? CompareTo(@int) :
                throw new InvalidOperationException();
        }

        public static bool operator ==(UInt256 left, UInt256 right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(UInt256 left, UInt256 right)
        {
            return !(left == right);
        }

        public override bool Equals(object? obj)
        {
            return obj is UInt256 @int && Equals(@int);
        }

        public bool Equals(UInt256 other)
        {
            return L000 == other.L000 &&
                   L001 == other.L001 &&
                   L002 == other.L002 &&
                   L003 == other.L003;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(L000, L001, L002, L003);
        }

        public override string ToString()
        {
            BigInteger v = L003;
            v = (v << 64) | L002;
            v = (v << 64) | L001;
            v = (v << 64) | L000;
            return v.ToString();
        }
    }
}