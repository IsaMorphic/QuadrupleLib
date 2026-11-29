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

using QuadrupleLib.Utilities;

namespace QuadrupleLib;

public partial struct Float128<TAccelerator>
{
    #region Public API (trig functions)

    public static Float128<TAccelerator> Hypot(Float128<TAccelerator> x, Float128<TAccelerator> y)
    {
        Float128<TAccelerator> ax = Abs(x);
        Float128<TAccelerator> ay = Abs(y);
        if (IsPositiveInfinity(ax) || IsPositiveInfinity(ay))
        {
            return _pInf;
        }
        else if (ax == Zero && ay == Zero)
        {
            return Zero;
        }
        else
        {
            // scale by 2^k
            int scale = Math.Max(ax.Exponent, ay.Exponent);
            Float128<TAccelerator> sx = ScaleB(ax, -scale);
            Float128<TAccelerator> sy = ScaleB(ay, -scale);
            (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) root = DDSqrt(DDAdd(DDTwoProd(sx, sx), DDTwoProd(sy, sy)));
            return ScaleB(root.Hi + root.Lo, scale);
        }
    }

    public static Float128<TAccelerator> Cos(Float128<TAccelerator> x)
    {
        return SinCos(x).Cos;
    }

    public static Float128<TAccelerator> CosPi(Float128<TAccelerator> x)
    {
        return SinCosPi(x).CosPi;
    }

    public static Float128<TAccelerator> Sin(Float128<TAccelerator> x)
    {
        return SinCos(x).Sin;
    }

    public static Float128<TAccelerator> SinPi(Float128<TAccelerator> x)
    {
        return SinCosPi(x).SinPi;
    }

    public static (Float128<TAccelerator> Sin, Float128<TAccelerator> Cos) SinCos(Float128<TAccelerator> alpha)
    {
        if (IsNaN(alpha) || IsInfinity(alpha))
        {
            return (_qNaN, _qNaN);
        }
        else if (IsZero(alpha))
        {
            return (alpha, One);
        }
        else if (Abs(alpha) < QuarterPi)
        {
            return SinCosSmall(alpha);
        }
        else
        {
            return SinCosReduced(alpha);
        }
    }

    // The Taylor kernel for |alpha| < pi / 4, where the argument needs no reduction. The input is a single
    // binary128, so it is the Hi part of the double-double; the series runs in double-double and rounds once.
    private static (Float128<TAccelerator> Sin, Float128<TAccelerator> Cos) SinCosSmall(Float128<TAccelerator> alpha)
    {
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) phi = (alpha, Zero);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) s = DDSinSmall(phi);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) c = DDCosSmall(phi);
        return (s.Hi + s.Lo, c.Hi + c.Lo);
    }

    // Larger arguments: reduce by pi / 2 with Payne-Hanek, then the double-double Taylor kernels.
    private static (Float128<TAccelerator> Sin, Float128<TAccelerator> Cos) SinCosReduced(Float128<TAccelerator> alpha)
    {
        (int Quadrant, (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) Remainder) reduced = ReduceHalfPi(alpha);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) s = DDSinSmall(reduced.Remainder);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) c = DDCosSmall(reduced.Remainder);

        // rotate by the quadrant: sin(x) = sin(quadrant * pi / 2 + phi)
        Float128<TAccelerator> sin, cos;
        switch (reduced.Quadrant)
        {
            case 1:
                (sin, cos) = (c.Hi + c.Lo, -s.Hi - s.Lo);
                break;
            case 2:
                (sin, cos) = (-s.Hi - s.Lo, -c.Hi - c.Lo);
                break;
            case 3:
                (sin, cos) = (-c.Hi - c.Lo, s.Hi + s.Lo);
                break;
            default:
                (sin, cos) = (s.Hi + s.Lo, c.Hi + c.Lo);
                break;
        }

        return (sin, cos);
    }

    // Number of fraction bits kept by the Payne-Hanek reduction. Far more than the double-double needs; the surplus
    // bounds the error from the dropped low words of the significand * table product.
    private const int REDUCTION_FRACTION_BITS = 512;

    // Reduces x by pi / 2 for |x| >= pi / 4 (the only range SinCosReduced feeds it). The table holds the first
    // TwoOverPi.Bits bits of 2 / pi. For x = m * 2^(e - 112) with m the 113-bit significand, x * 2 / pi =
    // m * T * 2^(e - 112 - N), where T is the table integer and N = TwoOverPi.Bits. The words of m * T are formed
    // exactly with UInt256 arithmetic, starting from a word low enough that the dropped words sum to less than 2^low
    // (so they cannot carry into the kept bits), and REDUCTION_FRACTION_BITS bits below the binary point are kept.
    // Returns quadrant = round(x * 2 / pi) mod 4 and remainder = x - quadrant * pi / 2 as a double-double,
    // |remainder| <= pi / 4.
    private static (int Quadrant, (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) Remainder) ReduceHalfPi(Float128<TAccelerator> x)
    {
        UInt128 m = x.Significand;
        int q = TwoOverPi.Bits - (x.Exponent - 112);      // binary point of m * T
        int low = q - REDUCTION_FRACTION_BITS;            // lowest kept bit of m * T
        int first = Math.Max(0, (low - 113) / 64);       // words below first sum to less than 2^low
        int last = (q + 1) / 64;                         // word holding bit q + 1, the top kept bit

        // three windows over bits [low, low + 768): w0 and w1 hold the fraction, w2 holds bits q and q + 1
        UInt256 w0 = UInt256.Zero, w1 = UInt256.Zero, w2 = UInt256.Zero;
        UInt128 carry = UInt128.Zero;
        for (int k = first; k <= last; k++)
        {
            ulong t = k < TwoOverPi.Words.Length ? TwoOverPi.Words[k] : 0UL;
            BigMul256 product = BigMul256.Multiply2x2<TAccelerator>(m, t);
            UInt256 value = ((UInt256)(((UInt128)product._3 << 64) | product._2) << 128)
                | (UInt256)(((UInt128)product._1 << 64) | product._0);
            value += carry;
            ulong word = (ulong)value;
            carry = (UInt128)(value >> 64);

            int offset = 64 * k - low;
            w0 |= DepositWord(offset, word);
            w1 |= DepositWord(offset - 256, word);
            w2 |= DepositWord(offset - 512, word);
        }

        int quadrant = (int)((ulong)w2 & 3UL);
        bool roundUp = (w1 >> 255) != UInt256.Zero;           // the fraction is at least one half
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) fraction;
        if (roundUp)
        {
            // the signed fraction is fraction - 1 = -(2^512 - fraction)
            (w1, w0) = Negate512(w1, w0);
            quadrant = (quadrant + 1) & 3;
            fraction = DDNegate(FractionToDD(w1, w0));
        }
        else
        {
            fraction = FractionToDD(w1, w0);
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) remainder = DDMul(fraction, (ScaleB(_piHi, -1), ScaleB(_piLo, -1)));

        // reduce the magnitude, then apply the sign of x
        if (x.RawSignBit)
        {
            return ((4 - quadrant) & 3, DDNegate(remainder));
        }
        return (quadrant, remainder);
    }

    // the word at a bit offset relative to a window's base, restricted to that window's 256 bits
    private static UInt256 DepositWord(int offset, ulong word)
    {
        if (offset >= 256 || offset <= -64)
        {
            return UInt256.Zero;
        }
        return offset >= 0 ? (UInt256)word << offset : (UInt256)(word >> -offset);
    }

    // (hi:lo) * 2^-512 as a double-double, for a 512-bit unsigned value hi:lo.
    //
    // The Payne-Hanek reduction feeds this the kept fraction |f| = dist(x * 2/pi, Z) scaled by 2^512.
    // The leading bit is located in the full 512-bit value (not assumed to sit in the top limb) and the
    // two 113-bit windows that follow it form the double-double; a window that would start below bit 0
    // contributes 0. The reduction keeps |f| >= 2^-115 for every representable x (the tightest case is
    // checked in SinCosNearestHalfPiMatchesReference), so in practice the leading bit is in the top limb,
    // but locating it generally keeps the path well-formed if that margin ever thins. Internal so the
    // unit test can exercise the low-leading-bit and all-zero paths no real reduction input reaches.
    internal static (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) FractionToDD(UInt256 hi, UInt256 lo)
    {
        // Position of the leading bit of hi:lo, or -1 if the value is zero.
        int lead = hi != UInt256.Zero
            ? 511 - (int)UInt256.LeadingZeroCount(hi)      // leading bit in the upper 256 bits
            : 255 - (int)UInt256.LeadingZeroCount(lo);    // leading bit in the lower 256 bits, or -1 if zero
        if (lead < 0)
        {
            return (Zero, Zero);
        }

        // The leading 113 bits, with the leading bit as the window's top bit; a window that would start
        // below bit 0 is clamped to bit 0 (the value then fits in a single limb).
        int shift = Math.Max(lead - 112, 0);
        Float128<TAccelerator> top = ScaleB((Float128<TAccelerator>)BitsAt(hi, lo, shift, 113), shift - 512);
        // The next 113 bits, or 0 if the window would start below bit 0.
        Float128<TAccelerator> next = lead >= 225
            ? ScaleB((Float128<TAccelerator>)BitsAt(hi, lo, lead - 225, 113), lead - 225 - 512)
            : Zero;
        return DDQuickTwoSum(top, next);
    }

    // bits [shift, shift + width) of hi:lo, for width <= 113
    private static UInt128 BitsAt(UInt256 hi, UInt256 lo, int shift, int width)
    {
        UInt256 part = shift >= 256 ? hi >> (shift - 256) : (lo >> shift) | (hi << (256 - shift));
        UInt256 mask = (UInt256.One << width) - UInt256.One;
        return (UInt128)(part & mask);
    }

    // 2^512 - (hi:lo), the two's complement of the 512-bit window hi:lo. Exposed so the unit test can
    // exercise the borrow-into-hi path (lo == 0), which no real reduction input reaches.
    internal static (UInt256 Hi, UInt256 Lo) Negate512(UInt256 hi, UInt256 lo)
    {
        UInt256 borrow = lo == UInt256.Zero ? UInt256.One : UInt256.Zero;
        return (~hi + borrow, ~lo + UInt256.One);
    }

    public static (Float128<TAccelerator> SinPi, Float128<TAccelerator> CosPi) SinCosPi(Float128<TAccelerator> x)
    {
        if (IsNaN(x) || IsInfinity(x))
        {
            return (_qNaN, _qNaN);
        }
        else if (IsZero(x))
        {
            return (x, One);
        }

        // sin(pi x) and cos(pi x) have period 2 in x, so reduce exactly modulo 2: r lies in [-1, 1].
        Float128<TAccelerator> r = Ieee754Remainder(x, 2);

        // n = round(2r) in {-2, -1, 0, 1, 2}, ties to even. 2r - n is exact (Sterbenz) and lies in [-1/2, 1/2],
        // so phi = (pi / 2) * (2r - n) lies in [-pi / 4, pi / 4] for the kernels.
        Float128<TAccelerator> twoR = r + r;
        int n;
        if (twoR >= 1.5)
        {
            n = 2;
        }
        else if (twoR > 0.5)
        {
            n = 1;
        }
        else if (twoR >= -0.5)
        {
            n = 0;
        }
        else if (twoR > -1.5)
        {
            n = -1;
        }
        else
        {
            n = -2;
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) phi = DDMul((twoR - n, Zero), (ScaleB(_piHi, -1), ScaleB(_piLo, -1)));
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) s = DDSinSmall(phi);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) c = DDCosSmall(phi);

        // rotate by n quarter turns: sin(pi x) = sin(n pi / 2 + phi)
        Float128<TAccelerator> sin, cos;
        switch (n)
        {
            case 1:
                (sin, cos) = (c.Hi + c.Lo, -s.Hi - s.Lo);
                break;
            case 2:
            case -2:
                (sin, cos) = (-s.Hi - s.Lo, -c.Hi - c.Lo);
                break;
            case -1:
                (sin, cos) = (-c.Hi - c.Lo, s.Hi + s.Lo);
                break;
            default:
                (sin, cos) = (s.Hi + s.Lo, c.Hi + c.Lo);
                break;
        }

        if (IsZero(sin))
        {
            // sinpi is odd: sinpi(+-1) = +-0, sinpi(+-2) = +-0
            sin = CopySign(Zero, x);
        }
        if (IsZero(cos))
        {
            // cospi is even: cospi(+-1/2) = +0
            cos = Zero;
        }
        return (sin, cos);
    }

    public static Float128<TAccelerator> Asin(Float128<TAccelerator> x)
    {
        if (IsNaN(x) || x > One || x < NegativeOne)
        {
            return _qNaN;
        }
        else if (IsZero(x))
        {
            return x;
        }
        else if (x == NegativeOne || x == One)
        {
            return CopySign(HalfPi, x);
        }
        else if (Abs(x) < _smallArgument)
        {
            // asin(x) rounds to x
            return x;
        }

        // asin(x) = atan(x / sqrt(1 - x^2))
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) oneMinusSquare = DDAdd((One, Zero), DDNegate(DDTwoProd(x, x)));
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) a = DDAtan(DDDiv((x, Zero), DDSqrt(oneMinusSquare)));
        return a.Hi + a.Lo;
    }

    public static Float128<TAccelerator> AsinPi(Float128<TAccelerator> x)
    {
        if (x > One || x < NegativeOne)
        {
            return _qNaN;
        }
        else
        {
            return Atan2Pi(x, Sqrt(-FusedMultiplyAdd(x, x, NegativeOne)));
        }
    }

    public static Float128<TAccelerator> Acos(Float128<TAccelerator> x)
    {
        if (IsNaN(x) || x > One || x < NegativeOne)
        {
            return _qNaN;
        }
        else if (x == One)
        {
            return Zero;
        }
        else if (x == NegativeOne)
        {
            return Pi;
        }

        // acos(x) = 2 atan(sqrt((1 - x) / (1 + x)))
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) ratio = DDSqrt(DDDiv(DDTwoSum(One, -x), DDTwoSum(One, x)));
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) a = DDAtan(ratio);
        return ScaleB(a.Hi + a.Lo, 1);
    }

    public static Float128<TAccelerator> AcosPi(Float128<TAccelerator> x)
    {
        if (x > One || x < NegativeOne)
        {
            return _qNaN;
        }
        else
        {
            // 1 - x^2 is +0 at x = +-1, so the radicand is +0 and AcosPi(-1) = 1, AcosPi(1) = +0
            return Atan2Pi(Sqrt(FusedMultiplyAdd(-x, x, One)), x);
        }
    }

    public static Float128<TAccelerator> Tan(Float128<TAccelerator> alpha)
    {
        (Float128<TAccelerator> y, Float128<TAccelerator> x) = SinCos(alpha);
        return y / x;
    }

    public static Float128<TAccelerator> TanPi(Float128<TAccelerator> alpha)
    {
        (Float128<TAccelerator> y, Float128<TAccelerator> x) = SinCosPi(alpha);
        return y / x;
    }

    public static Float128<TAccelerator> Atan(Float128<TAccelerator> z)
    {
        if (IsNaN(z))
        {
            return _qNaN;
        }
        else if (IsPositiveInfinity(z))
        {
            return HalfPi;
        }
        else if (IsNegativeInfinity(z))
        {
            return -HalfPi;
        }
        else if (IsZero(z) || Abs(z) < _smallArgument)
        {
            // atan(z) rounds to z
            return z;
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) a = DDAtan((z, Zero));
        return a.Hi + a.Lo;
    }

    public static Float128<TAccelerator> AtanPi(Float128<TAccelerator> x)
    {
        return Atan(x) / Pi;
    }

    public static Float128<TAccelerator> Atan2(Float128<TAccelerator> y, Float128<TAccelerator> x)
    {
        if (IsNaN(y) || IsNaN(x))
        {
            return _qNaN;
        }
        else if (IsInfinity(y) && IsInfinity(x))
        {
            return CopySign(x > Zero ? PiTimes(ScaleB(One, -2)) : PiTimes(ScaleB(3, -2)), y);
        }
        else if (IsInfinity(y))
        {
            return CopySign(HalfPi, y);
        }
        else if (IsInfinity(x))
        {
            return x > Zero ? CopySign(Zero, y) : CopySign(Pi, y);
        }
        else if (IsZero(y))
        {
            return x > Zero || (IsZero(x) && !IsNegative(x)) ? y : CopySign(Pi, y);
        }
        else if (IsZero(x))
        {
            return CopySign(HalfPi, y);
        }
        else if (ILogB(y) - ILogB(x) > 16380)
        {
            // +/- pi / 2
            return CopySign(HalfPi, y);
        }
        else if (ILogB(y) - ILogB(x) < -120)
        {
            // y / x, or +/- pi when x < 0
            return x > Zero ? y / x : CopySign(Pi, y);
        }

        // atan(y / x), plus or minus pi for x < 0
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) ratio = DDDiv((y, Zero), (x, Zero));
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) a = DDAtan(ratio);
        if (x < Zero)
        {
            a = DDAdd(a, (IsNegative(y) ? DDNegate((_piHi, _piLo)) : (_piHi, _piLo)));
        }
        return a.Hi + a.Lo;
    }

    // pi * factor, rounded once
    private static Float128<TAccelerator> PiTimes(Float128<TAccelerator> factor)
    {
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) product = DDMul((_piHi, _piLo), (factor, Zero));
        return product.Hi + product.Lo;
    }

    public static Float128<TAccelerator> Atan2Pi(Float128<TAccelerator> y, Float128<TAccelerator> x)
    {
        return Atan2(y, x) / Pi;
    }

    #endregion

    #region Public API (hyperbolic trig functions)

    public static Float128<TAccelerator> Cosh(Float128<TAccelerator> x)
    {
        Float128<TAccelerator> ax = Abs(x);
        if (IsNaN(x))
        {
            return _qNaN;
        }
        else if (IsZero(x))
        {
            return One;
        }
        else if (IsInfinity(x))
        {
            return _pInf;
        }
        else if (ax >= _hyperbolicLargeArgument)
        {
            return HalfExp(ax);
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) e = DDExpOf(ax);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) sum = DDAdd(e, DDDiv((One, Zero), e));
        return ScaleB(sum.Hi + sum.Lo, -1);
    }

    public static Float128<TAccelerator> Sinh(Float128<TAccelerator> x)
    {
        Float128<TAccelerator> ax = Abs(x);
        if (IsNaN(x))
        {
            return _qNaN;
        }
        else if (IsInfinity(x) || IsZero(x))
        {
            return x;
        }
        else if (ax < _smallArgument)
        {
            return x;
        }
        else if (ax >= _hyperbolicLargeArgument)
        {
            return CopySign(HalfExp(ax), x);
        }

        // sinh(x) = (e^x - e^-x) / 2
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) e = DDExpOf(ax);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) difference = DDAdd(e, DDNegate(DDDiv((One, Zero), e)));
        return CopySign(ScaleB(difference.Hi + difference.Lo, -1), x);
    }

    public static Float128<TAccelerator> Tanh(Float128<TAccelerator> x)
    {
        Float128<TAccelerator> ax = Abs(x);
        if (IsNaN(x))
        {
            return _qNaN;
        }
        else if (IsZero(x) || ax < _smallArgument)
        {
            return x;
        }
        else if (IsInfinity(x) || ax >= _hyperbolicLargeArgument)
        {
            // rounds to +-1
            return CopySign(One, x);
        }

        // tanh(x) = (e^2x - 1) / (e^2x + 1)
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) e2 = DDExpOf(2 * ax);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) ratio = DDDiv(DDAdd(e2, (-One, Zero)), DDAdd(e2, (One, Zero)));
        return CopySign(ratio.Hi + ratio.Lo, x);
    }

    public static Float128<TAccelerator> Acosh(Float128<TAccelerator> x)
    {
        if (IsNaN(x))
        {
            return _qNaN;
        }
        else if (IsPositiveInfinity(x))
        {
            return _pInf;
        }
        else if (x == One)
        {
            return Zero;
        }
        else if (x < One)
        {
            return _qNaN;
        }
        else if (x > _logLargeArgument)
        {
            // large x: ln(2x)
            (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) big = DDAdd(DDLog(x), (_ln2Hi, _ln2Lo));
            return big.Hi + big.Lo;
        }

        // acosh(x) = ln(x + sqrt(x^2 - 1))
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) root = DDSqrt(DDAdd(DDTwoProd(x, x), (-One, Zero)));
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) u = DDAdd((x, Zero), root);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) a = DDLogOf(u);
        return a.Hi + a.Lo;
    }

    public static Float128<TAccelerator> Asinh(Float128<TAccelerator> x)
    {
        if (IsNaN(x))
        {
            return _qNaN;
        }
        else if (IsInfinity(x) || IsZero(x) || Abs(x) < _smallArgument)
        {
            return x;
        }

        Float128<TAccelerator> absX = Abs(x);
        if (absX > _logLargeArgument)
        {
            // large |x|: ln(2|x|)
            (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) big = DDAdd(DDLog(absX), (_ln2Hi, _ln2Lo));
            return CopySign(big.Hi + big.Lo, x);
        }

        // asinh(|x|) = ln(|x| + sqrt(x^2 + 1))
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) root = DDSqrt(DDAdd(DDTwoProd(absX, absX), (One, Zero)));
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) u = DDAdd((absX, Zero), root);
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) a = DDLogOf(u);
        return CopySign(a.Hi + a.Lo, x);
    }

    public static Float128<TAccelerator> Atanh(Float128<TAccelerator> x)
    {
        Float128<TAccelerator> absX = Abs(x);
        if (IsNaN(x) || absX > One)
        {
            return _qNaN;
        }
        else if (IsZero(x) || absX < _smallArgument)
        {
            return x;
        }
        else if (absX == One)
        {
            return CopySign(_pInf, x);
        }

        // atanh(x) = ln((1 + x) / (1 - x)) / 2
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) ratio = DDDiv(DDTwoSum(One, x), DDTwoSum(One, -x));
        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) a = DDLogOf(ratio);
        return ScaleB(a.Hi + a.Lo, -1);
    }

    #endregion

    #region Public API (logarithm functions)

    public static int ILogB(Float128<TAccelerator> x)
    {
        return x.Exponent - (int)UInt128.LeadingZeroCount(x.Significand) + 15;
    }

    public static Float128<TAccelerator> Log2(Float128<TAccelerator> x)
    {
        if (IsNaN(x) || x < Zero)
        {
            return _qNaN;
        }
        else if (IsZero(x))
        {
            return _nInf;
        }
        else if (IsPositiveInfinity(x))
        {
            return _pInf;
        }

        // exact for powers of two
        int n = ILogB(x);
        if (ScaleB(x, -n) == One)
        {
            return n;
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) result = DDLog2(x);
        return result.Hi + result.Lo;
    }

    public static Float128<TAccelerator> Log(Float128<TAccelerator> y)
    {
        if (IsNaN(y) || y < Zero)
        {
            return _qNaN;
        }
        else if (IsZero(y))
        {
            return _nInf;
        }
        else if (y == One)
        {
            return Zero;
        }
        else if (IsPositiveInfinity(y))
        {
            return _pInf;
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) result = DDLog(y);
        return result.Hi + result.Lo;
    }

    public static Float128<TAccelerator> Log(Float128<TAccelerator> y, Float128<TAccelerator> newBase)
    {
        if (IsNaN(y) || IsNaN(newBase))
        {
            return _qNaN;
        }
        else if (y == One && IsZero(newBase))
        {
            // ln(1) = +0 divided by ln(+-0) = -inf gives -0, as System.Math.Log(1, +-0)
            return NegativeZero;
        }
        else if (y < Zero || newBase <= Zero)
        {
            return _qNaN;
        }
        else if (newBase == One)
        {
            // newBase == 1: NaN, as System.Math.Log(x, 1)
            return _qNaN;
        }
        else if (y == One)
        {
            // ln(1) = +0, divided by ln(newBase)
            return newBase < One ? NegativeZero : Zero;
        }
        else if (IsPositiveInfinity(newBase))
        {
            // NaN for y != 1, as System.Math.Log(a, +inf)
            return _qNaN;
        }
        else if (IsZero(y))
        {
            return newBase < One ? _pInf : _nInf;
        }
        else if (IsPositiveInfinity(y))
        {
            return newBase < One ? _nInf : _pInf;
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) quotient = DDDiv(DDLog(y), DDLog(newBase));
        return quotient.Hi + quotient.Lo;
    }

    public static Float128<TAccelerator> Log10(Float128<TAccelerator> y)
    {
        if (IsNaN(y) || y < Zero)
        {
            return _qNaN;
        }
        else if (IsZero(y))
        {
            return _nInf;
        }
        else if (y == One)
        {
            return Zero;
        }
        else if (IsPositiveInfinity(y))
        {
            return _pInf;
        }

        (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) result = DDMul(DDLog(y), (_invLn10Hi, _invLn10Lo));
        return result.Hi + result.Lo;
    }

    #endregion

    #region Public API (exponential functions)

    public static Float128<TAccelerator> Exp(Float128<TAccelerator> y)
    {
        if (IsNaN(y))
        {
            return _qNaN;
        }
        else if (IsInfinity(y))
        {
            return y > Zero ? _pInf : Zero;
        }
        else if (y > 11357)
        {
            // beyond ln(MaxValue)
            return _pInf;
        }
        else if (y < -11434)
        {
            // beyond ln(smallest subnormal / 2)
            return Zero;
        }

        // exp(y) = exp2(y / ln(2))
        return Exp2FromDD(DDMul((y, Zero), (_invLn2Hi, _invLn2Lo)));
    }

    public static Float128<TAccelerator> Exp10(Float128<TAccelerator> y)
    {
        if (IsNaN(y))
        {
            return _qNaN;
        }
        else if (IsInfinity(y))
        {
            return y > Zero ? _pInf : Zero;
        }

        // 10^y = 2^(y log2 10)
        return Exp2FromDD(DDMul((y, Zero), (_log210Hi, _log210Lo)));
    }

    public static Float128<TAccelerator> Exp2(Float128<TAccelerator> y)
    {
        if (IsNaN(y))
        {
            return _qNaN;
        }

        return Exp2FromDD((y, Zero));
    }

    public static Float128<TAccelerator> Pow(Float128<TAccelerator> x, Float128<TAccelerator> y)
    {
        if (IsZero(y) || x == One)
        {
            return One;
        }
        else if (IsNaN(x) || IsNaN(y))
        {
            return _qNaN;
        }
        else if (IsInfinity(y))
        {
            Float128<TAccelerator> absX = Abs(x);
            if (absX == One)
            {
                return One;
            }
            else
            {
                return (absX > One) == IsPositive(y) ? _pInf : Zero;
            }
        }

        bool isOddPower = IsOddInteger(y);
        if (IsZero(x))
        {
            Float128<TAccelerator> result = IsNegative(y) ? _pInf : Zero;
            return isOddPower ? CopySign(result, x) : result;
        }
        else if (IsInfinity(x))
        {
            Float128<TAccelerator> result = y > Zero ? _pInf : Zero;
            return isOddPower ? CopySign(result, x) : result;
        }
        else if (IsNegative(x) && !IsInteger(y))
        {
            return _qNaN;
        }

        Float128<TAccelerator> baseMagnitude = Abs(x);
        Float128<TAccelerator> magnitude;

        // y = 2, then integer y
        if (y == 2)
        {
            magnitude = baseMagnitude * baseMagnitude;
        }
        else if (IsInteger(y) && Abs(y) < ScaleB(One, 20) && Abs(y) * (Math.Abs(ILogB(baseMagnitude)) + 1) < EXPONENT_BIAS - 3)
        {
            (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) power = DDPowInt((baseMagnitude, Zero), (ulong)Abs(y));
            if (IsNegative(y))
            {
                power = DDDiv((One, Zero), power);
            }
            magnitude = power.Hi + power.Lo;
        }
        else
        {
            // |x|^y = 2^(y log2|x|)
            (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) logMagnitude = DDMul((y, Zero), DDLog2(baseMagnitude));
            magnitude = Exp2FromDD(logMagnitude);
        }

        // sign
        return IsNegative(x) && isOddPower ? -magnitude : magnitude;
    }

    #endregion

    #region Public API (root functions)

    public static Float128<TAccelerator> Sqrt(Float128<TAccelerator> x)
    {
        if (IsNaN(x))
        {
            return _qNaN;
        }
        else if (x < Zero)
        {
            return _qNaN;
        }
        else if (x == Zero)
        {
            return x;
        }
        else if (IsPositiveInfinity(x))
        {
            return x;
        }
        else
        {
            // x = radicand * 2^power with power even
            int power = x.Exponent - 112;
            UInt256 radicand = x.Significand;
            if ((power & 1) != 0)
            {
                radicand <<= 1;
                power--;
            }

            // shift so the root has exactly 116 bits
            int bitLength = 256 - (int)UInt256.LeadingZeroCount(radicand);
            int shift = 232 - bitLength - (bitLength & 1);
            radicand <<= shift;
            power -= shift;

            // bit-by-bit sqrt; 2^230 is the top power of four
            UInt256 bit = UInt256.One << 230;
            UInt256 root = UInt256.Zero;
            UInt256 remainder = radicand;
            while (bit != UInt256.Zero)
            {
                if (remainder >= root + bit)
                {
                    remainder -= root + bit;
                    root = (root >> 1) + bit;
                }
                else
                {
                    root >>= 1;
                }
                bit >>= 2;
            }

            // set sticky bit
            UInt128 significand = (UInt128)root | (remainder != UInt256.Zero ? UInt128.One : UInt128.Zero);
            return Compose(RoundToNearestEven(significand), power / 2 + 115, false);
        }
    }

    public static Float128<TAccelerator> Cbrt(Float128<TAccelerator> x)
    {
        if (IsNaN(x))
        {
            return _qNaN;
        }
        else if (x == Zero || IsInfinity(x))
        {
            // IEEE 754: keeps the sign of zero
            return x;
        }

        // cbrt(x) = 2^(log2(|x|) / 3)
        return CopySign(Exp2FromDD(DDDiv(DDLog2(Abs(x)), (3, Zero))), x);
    }

    public static Float128<TAccelerator> RootN(Float128<TAccelerator> x, int n)
    {
        if (IsNaN(x) || n == 0)
        {
            return _qNaN;
        }
        else if (x < Zero)
        {
            return (n & 1) == 0 ? _qNaN : -RootN(-x, n);
        }
        else if (x == Zero)
        {
            // zero: n < 0 is a pole, signed for odd n
            bool oddDegree = (n & 1) != 0;
            if (n < 0)
            {
                return oddDegree && x.RawSignBit ? _nInf : _pInf;
            }
            return oddDegree ? x : Zero;
        }
        else if (IsPositiveInfinity(x))
        {
            return n > 0 ? _pInf : Zero;
        }
        else
        {
            switch (n)
            {
                case 1:
                    return x;
                case 2:
                    return Sqrt(x);
                case 3:
                    return Cbrt(x);
                case -1:
                    return One / x;
                default:
                    // x^(1/n) = 2^(log2(x) / n)
                    return Exp2FromDD(DDDiv(DDLog2(x), (n, Zero)));
            }
        }
    }

    #endregion
}
