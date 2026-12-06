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
    public struct UInt256 : IEquatable<UInt256>, IComparable<UInt256>, IComparable
    {
        // Fieldless on purpose: ILGPU v2.0's transpiler corrupts static fields of structs
        // containing UInt128 (the compiler-intrinsic type exposes no reflection-visible
        // fields, so the field lowers to an empty struct). The .NET framework's own
        // UInt128.Zero/One properties use this same fieldless shape.
        public static UInt256 Zero => new();

        public static UInt256 One => new(UInt128.One, UInt128.Zero);

        public static UInt256 MinValue => new();

        public static UInt256 MaxValue => ~Zero;

        public readonly UInt128 _lo;
        public readonly UInt128 _hi;

        private UInt256(UInt128 lo, UInt128 hi)
        {
            _lo = lo;
            _hi = hi;
        }

        public static explicit operator UInt256(BigInteger n)
        {
            return new UInt256((UInt128)(n & UInt128.MaxValue), (UInt128)(n >> 128));
        }

        public static implicit operator BigInteger(UInt256 n)
        {
            return ((BigInteger)n._hi << 128) | n._lo;
        }

        public static implicit operator UInt256(UInt128 n)
        {
            return new UInt256(n, UInt128.Zero);
        }

        public static explicit operator UInt128(UInt256 n)
        {
            return n._lo;
        }

        public static explicit operator UInt256(Int128 n)
        {
            return new UInt256((UInt128)n, UInt128.Zero);
        }

        public static explicit operator Int128(UInt256 n)
        {
            return (Int128)n._lo;
        }

        public static implicit operator UInt256(ulong n)
        {
            return new UInt256(n, UInt128.Zero);
        }

        public static explicit operator ulong(UInt256 n)
        {
            return (ulong)n._lo;
        }

        public static explicit operator UInt256(long n)
        {
            return new UInt256((UInt128)n, UInt128.Zero);
        }

        public static explicit operator long(UInt256 n)
        {
            return (long)n._lo;
        }

        public static implicit operator UInt256(uint n)
        {
            return new UInt256(n, UInt128.Zero);
        }

        public static explicit operator uint(UInt256 n)
        {
            return (uint)n._lo;
        }

        public static explicit operator UInt256(int n)
        {
            return new UInt256((UInt128)n, UInt128.Zero);
        }

        public static explicit operator int(UInt256 n)
        {
            return (int)n._lo;
        }

        public static UInt256 operator +(UInt256 a, UInt256 b)
        {
            UInt128 lo = a._lo + b._lo;
            UInt128 carry = lo < a._lo ? UInt128.One : UInt128.Zero;
            UInt128 hi = a._hi + b._hi + carry;
            return new(lo, hi);
        }

        public static UInt256 operator ++(UInt256 n)
        {
            return n + One;
        }

        public static UInt256 operator -(UInt256 a, UInt256 b)
        {
            UInt128 lo = a._lo - b._lo;
            UInt128 borrow = lo > a._lo ? UInt128.One : UInt128.Zero;
            UInt128 hi = a._hi - b._hi - borrow;
            return new(lo, hi);
        }

        public static UInt256 operator --(UInt256 n)
        {
            return n - One;
        }

        public static UInt256 operator >>(UInt256 n, int amt)
        {
            switch (amt)
            {
                case 0:
                    return n;
                case >= 256:
                    return Zero;
                case >= 128:
                    return new(n._hi >> (amt - 128), UInt128.Zero);
                default:
                    return new((n._lo >> amt) | ((n._hi & (UInt128.MaxValue >> (128 - amt))) << (128 - amt)), n._hi >> amt);
            }
        }

        public static UInt256 operator <<(UInt256 n, int amt)
        {
            switch (amt)
            {
                case 0:
                    return n;
                case >= 256:
                    return Zero;
                case >= 128:
                    return new(UInt128.Zero, n._lo << (amt - 128));
                default:
                    return new(n._lo << amt, (n._hi << amt) | ((n._lo & (UInt128.MaxValue << (128 - amt))) >> (128 - amt)));
            }
        }

        public static UInt256 operator &(UInt256 a, UInt256 b)
        {
            return new(a._lo & b._lo, a._hi & b._hi);
        }

        public static UInt256 operator |(UInt256 a, UInt256 b)
        {
            return new(a._lo | b._lo, a._hi | b._hi);
        }

        public static UInt256 operator ^(UInt256 a, UInt256 b)
        {
            return new(a._lo ^ b._lo, a._hi ^ b._hi);
        }

        public static UInt256 operator ~(UInt256 n)
        {
            return new(~n._lo, ~n._hi);
        }

        public static UInt256 LeadingZeroCount(UInt256 n)
        {
            return n._hi == 0 ? 128 + UInt128.LeadingZeroCount(n._lo) : UInt128.LeadingZeroCount(n._hi);
        }

        public static UInt256 TrailingZeroCount(UInt256 n)
        {
            return n._lo == 0 ? 128 + UInt128.TrailingZeroCount(n._hi) : UInt128.TrailingZeroCount(n._lo);
        }

        public static UInt256 PopCount(UInt256 n)
        {
            return UInt128.PopCount(n._lo) + (UInt256)UInt128.PopCount(n._hi);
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
            return _hi == other._hi ? _lo.CompareTo(other._lo) : _hi.CompareTo(other._hi);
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
            return _lo.Equals(other._lo) &&
                   _hi.Equals(other._hi);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_lo, _hi);
        }

        public override string ToString()
        {
            BigInteger n = _hi;
            n = (n << 128) | _lo;
            return n.ToString();
        }
    }
}