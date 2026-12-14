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

using System.Globalization;
using System.Numerics;
using QuadrupleLib;
using QuadrupleLib.Accelerators;
using QuadrupleLib.Tests;
using QuadrupleLib.Utilities;
using Xunit;

namespace QuadrupleLib.Tests.Math;

/// <summary>
/// Verification of the table-free reduction (issue #215, Q4): the on-the-fly engine
/// (S1 for e &lt; 383, generated slice above) must hold the table engine to one ulp
/// at the sampled exponents, including the dispatch boundary where the two meet (apart from the
/// S1 near-quadrant-boundary case noted in BREAKING_CHANGES §7, which no sampled
/// argument reaches); the S1 constants are provenanced against the table rather
/// than trusted; and the white-box seams (round-up tie, ProductToDD windows) are
/// pinned with fixtures. The class is concrete rather than the <c>XTests&lt;TAccelerator&gt;</c>
/// two-subclass pattern because its core comparisons pair the two accelerators on one
/// argument; the on-the-fly path's absolute correctness against an independent reference
/// is additionally covered by the generic <c>TrigonometryTests_SoftwareAccelerator</c>.
/// </summary>
public class OnTheFlyReductionTests
{
    // ------------------------------------------------------------------
    // Cross-accelerator comparison: exact dyadic decode, no float arithmetic
    // ------------------------------------------------------------------

    // Decodes a binary128 bit pattern to the exact dyad (mantissa, power of two):
    // value = mantissa * 2^power, mantissa in [2^112, 2^113) for normals, [0, 2^112)
    // for subnormals; (0, -16494) for zero (the subnormal scale; the zero mantissa
    // makes the power immaterial to the comparisons). Throws on infinities and NaNs.
    private static (BigInteger Mantissa, int Power) DecodeDyad(UInt128 bits)
    {
        bool negative = (bits >> 127) != UInt128.Zero;
        UInt128 biased = (bits >> 112) & ((UInt128.One << 15) - 1);
        UInt128 sig = bits & ((UInt128.One << 112) - 1);
        Assert.NotEqual((UInt128)0x7FFF, biased);   // inf/NaN: all-ones exponent field
        BigInteger mantissa = sig;
        int power = -16382 - 112;                          // subnormal scale
        if (biased != UInt128.Zero)
        {
            mantissa = sig | (BigInteger.One << 112);
            power = (int)biased - 16383 - 112;            // the binary128 exponent bias is 16383
        }
        if (negative)
        {
            mantissa = -mantissa;
        }
        return (mantissa, power);
    }

    private static void AssertWithinUlps(UInt128 softBits, UInt128 tableBits, int maxUlps)
    {
        (BigInteger ma, int pa) = DecodeDyad(softBits);
        (BigInteger mb, int pb) = DecodeDyad(tableBits);
        if (ma == 0 && mb == 0)
        {
            return;
        }
        // Lift both dyads to the smaller power (exact, no division), then compare.
        int m = System.Math.Min(pa, pb);
        BigInteger va = ma * BigInteger.Pow(2, pa - m);
        BigInteger vb = mb * BigInteger.Pow(2, pb - m);
        BigInteger diff = BigInteger.Abs(va - vb);
        // ulp of the larger magnitude: |v| in [2^(p+112), 2^(p+113)) has ulp 2^p; expressed at
        // the common scale m (pLarge - m >= 0, since m is the minimum of the two powers). For a
        // subnormal result the mantissa sits below 2^112, so that bracket does not hold literally,
        // but the ulp is likewise 2^p and the comparison is unaffected.
        int pLarge = BigInteger.Abs(va) >= BigInteger.Abs(vb) ? pa : pb;
        BigInteger ulp = BigInteger.Pow(2, pLarge - m);
        Assert.True(diff <= maxUlps * ulp,
            $"differ by {diff / ulp} ulp (max {maxUlps}): software {softBits:X} vs table {tableBits:X}");
    }

    // The same argument for both accelerators (shared RNG stream, so the significands match).
    private static (Float128<SoftwareAccelerator> Soft, Float128<DefaultAccelerator> Table) PairedArg(int e, Random rng, bool negative = false)
    {
        UInt128 m = (UInt128)RawStorage<SoftwareAccelerator>.RandomSignificand(rng);
        return (
            RawStorage<SoftwareAccelerator>.FromParts(m, e, negative),
            RawStorage<DefaultAccelerator>.FromParts(m, e, negative));
    }

    // ------------------------------------------------------------------
    // S1 (e < 383) vs table: one ulp
    //
    // Engine-parity checks, not accuracy checks: both sides are library code, so
    // agreement between them says nothing about either being correctly rounded.
    // Independent references pin 2^382 and 2^383 at the dispatch boundary, and
    // 2^500, 2^8000 and 2^16383 across the slice range, in this file (see
    // SoftwarePathMatchesIndependentReferenceAcrossDispatch below), with the
    // broader coverage (2^112, 2^1935, pi/2) in the generic
    // TrigonometryTests_SoftwareAccelerator. Most exponents swept here carry no
    // reference pin at all.
    // ------------------------------------------------------------------

    // e < 112 covers |x| < 2^112 (the S1 path also serves these; every value
    // here is >= 1 > pi/4, so all of them reach the reduction).
    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    [InlineData(111)]
    [InlineData(112)]
    [InlineData(113)]
    [InlineData(128)]
    [InlineData(200)]
    [InlineData(300)]
    [InlineData(350)]
    [InlineData(380)]
    [InlineData(381)]
    [InlineData(382)]
    public void S1AgainstTableIsWithinOneUlp(int e)
    {
        var rng = new Random(e);
        for (int i = 0; i < 3; i++)
        {
            (Float128<SoftwareAccelerator> soft, Float128<DefaultAccelerator> table) = PairedArg(e, rng, negative: i % 2 == 1);
            var (ss, sc) = Float128<SoftwareAccelerator>.SinCos(soft);
            var (ts, tc) = Float128<DefaultAccelerator>.SinCos(table);
            AssertWithinUlps(RawStorage<SoftwareAccelerator>.Bits(ss), RawStorage<DefaultAccelerator>.Bits(ts), 1);
            AssertWithinUlps(RawStorage<SoftwareAccelerator>.Bits(sc), RawStorage<DefaultAccelerator>.Bits(tc), 1);
        }
    }

    // ------------------------------------------------------------------
    // Slice path (e >= 383) vs table: one ulp
    //
    // Engine parity, as above: library against library, not against a reference.
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(383)]
    [InlineData(384)]
    [InlineData(400)]
    [InlineData(500)]
    [InlineData(700)]
    [InlineData(1000)]
    [InlineData(1500)]
    [InlineData(2000)]
    [InlineData(3000)]
    [InlineData(5000)]
    [InlineData(8000)]
    [InlineData(12000)]
    [InlineData(16383)]
    public void SliceAgainstTableIsWithinOneUlp(int e)
    {
        var rng = new Random(e);
        for (int i = 0; i < 2; i++)
        {
            (Float128<SoftwareAccelerator> soft, Float128<DefaultAccelerator> table) = PairedArg(e, rng, negative: i % 2 == 1);
            var (ss, sc) = Float128<SoftwareAccelerator>.SinCos(soft);
            var (ts, tc) = Float128<DefaultAccelerator>.SinCos(table);
            AssertWithinUlps(RawStorage<SoftwareAccelerator>.Bits(ss), RawStorage<DefaultAccelerator>.Bits(ts), 1);
            AssertWithinUlps(RawStorage<SoftwareAccelerator>.Bits(sc), RawStorage<DefaultAccelerator>.Bits(tc), 1);
        }
    }

    // ------------------------------------------------------------------
    // Dispatch boundary: the S1/slice crossover at |x| = 2^383 must not introduce
    // a discontinuity (the bug class this design uniquely brings). Parity, not
    // accuracy, and it cannot exclude the ambiguous zone: MathOperations.cs records
    // that random significands almost certainly never land inside a zone that thin,
    // so the analytic argument there is what the claim actually rests on.
    // ------------------------------------------------------------------

    [Fact]
    public void DispatchBoundaryIsContinuous()
    {
        var rng = new Random(383);
        for (int e = 380; e <= 386; e++)
        {
            for (int i = 0; i < 10; i++)
            {
                (Float128<SoftwareAccelerator> soft, Float128<DefaultAccelerator> table) = PairedArg(e, rng, negative: i % 2 == 1);
                var (ss, sc) = Float128<SoftwareAccelerator>.SinCos(soft);
                var (ts, tc) = Float128<DefaultAccelerator>.SinCos(table);
                AssertWithinUlps(RawStorage<SoftwareAccelerator>.Bits(ss), RawStorage<DefaultAccelerator>.Bits(ts), 1);
                AssertWithinUlps(RawStorage<SoftwareAccelerator>.Bits(sc), RawStorage<DefaultAccelerator>.Bits(tc), 1);
            }
        }
    }

    // ------------------------------------------------------------------
    // Independent reference: the on-the-fly path checked against values computed
    // outside the library (mpmath, at a precision matched to each argument), not
    // against the table path. Pins the absolute correctness of the software engine
    // at the S1/slice dispatch (2^382, 2^383) and across the slice path's exponent
    // range (2^500, 2^8000, 2^16383), so absolute correctness does not rest on the
    // table-path agreement alone; the broader independent coverage (2^112, 2^1935,
    // pi/2) lives in the generic TrigonometryTests_SoftwareAccelerator.
    // ------------------------------------------------------------------

    [Fact]
    public void SoftwarePathMatchesIndependentReferenceAcrossDispatch()
    {
        // 2^382 takes the S1 path (e < 383); 2^383 takes the slice path (e >= 383).
        var (s382, c382) = Float128<SoftwareAccelerator>.SinCos(Float128<SoftwareAccelerator>.ScaleB(Float128<SoftwareAccelerator>.One, 382));
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("-0.92498112901588253123679606240721182456276740164871578210797"), s382, 2);
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("0.380013040519010709975632483342871075068216699621606263067324"), c382, 2);

        var (s383, c383) = Float128<SoftwareAccelerator>.SinCos(Float128<SoftwareAccelerator>.ScaleB(Float128<SoftwareAccelerator>.One, 383));
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("-0.703009782520065682925570264560753098249576131233036166866344"), s383, 2);
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("-0.711180178070993448699662062189684610224460746217561515104131"), c383, 2);

        // Spread across the slice path's exponent range (near the threshold, mid-range,
        // and the top of the finite range) so absolute correctness is not pinned by the
        // two dispatch-boundary points alone.
        var (s500, c500) = Float128<SoftwareAccelerator>.SinCos(Float128<SoftwareAccelerator>.ScaleB(Float128<SoftwareAccelerator>.One, 500));
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("0.429257392342428277735329299112473759079115476327819897621165"), s500, 2);
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("0.903182202614388652783611437651834023450442359097822405062017"), c500, 2);

        var (s8000, c8000) = Float128<SoftwareAccelerator>.SinCos(Float128<SoftwareAccelerator>.ScaleB(Float128<SoftwareAccelerator>.One, 8000));
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("0.0403770062419896557194466349931073918855962558630376207985355"), s8000, 2);
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("-0.999184516176533996824082436188645624782824056926746302413363"), c8000, 2);

        var (s16383, c16383) = Float128<SoftwareAccelerator>.SinCos(Float128<SoftwareAccelerator>.ScaleB(Float128<SoftwareAccelerator>.One, 16383));
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("0.389362998589420812694811585261059540556260475096172672944883"), s16383, 2);
        AssertX.WithinUlps(Float128<SoftwareAccelerator>.Parse("0.921084390992190620687450952250575625160867059212434043986657"), c16383, 2);
    }

    // ------------------------------------------------------------------
    // round-up tie fixtures: the 512-bit fraction landing exactly on one half
    // ------------------------------------------------------------------

    private static readonly UInt256 _half512 = UInt256.One << 255;   // bit 511 of the 512-bit fraction

    // The full 17,408-bit table integer, T = floor((2/pi) * 2^17408) — the ground truth of this file.
    private static BigInteger TableInteger()
    {
        BigInteger t = 0;
        for (int i = TwoOverPi.Words.Length - 1; i >= 0; i--) t = (t << 64) | TwoOverPi.Words[i];
        return t;
    }

    // The double-double remainder decoded to an exact dyad sum, compared against the table-derived
    // pi / 4. T / 2^17408 <= 2 / pi < (T + 1) / 2^17408, so pi / 4 = (1 / 2) * (2 / pi)^-1 lies in
    // (2^17407 / (T + 1), 2^17407 / T] — an interval of width < 2^-17408, so at 2^2048 resolution
    // one integer sits within 2 of pi / 4 * 2^2048. The bound is a generous 2^-200 absolute (the
    // seam error is < 2^-112); it exists to catch quadrant, sign, and factor-of-two mistakes at
    // the round-up tie, not to measure the error.
    private static void AssertRemainderNearPiQuarter((Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo) remainder, bool negative)
    {
        (BigInteger mh, int ph) = DecodeDyad(RawStorage<DefaultAccelerator>.Bits(remainder.Hi));
        (BigInteger ml, int pl) = DecodeDyad(RawStorage<DefaultAccelerator>.Bits(remainder.Lo));
        int m = System.Math.Min(ph, pl);
        BigInteger sumInt = mh * BigInteger.Pow(2, ph - m) + ml * BigInteger.Pow(2, pl - m);
        if (!negative)
        {
            Assert.True(sumInt > 0, "expected a positive remainder");
        }
        else
        {
            Assert.True(sumInt < 0, "expected a negative remainder");
        }

        const int R = 2048;
        Assert.True(m + R >= 0, $"remainder dyad power {m} too small for the 2^{R} resolution");
        BigInteger p = BigInteger.Pow(2, 17407 + R) / TableInteger();   // the integer near pi / 4 * 2^R
        if (negative) p = -p;                                           // the round-up tie folds to -pi / 4
        BigInteger lhs = BigInteger.Abs(sumInt * BigInteger.Pow(2, m + R) - p);
        BigInteger bound = BigInteger.Pow(2, R - 200) + 2;
        Assert.True(lhs <= bound, $"remainder is farther than 2^-200 from {(negative ? "-" : "")}pi / 4 (lhs {lhs}, bound {bound})");
    }

    private static Float128<DefaultAccelerator> PositiveOne => Float128<DefaultAccelerator>.One;

    [Fact]
    public void FinishReduction_ExactlyHalfRoundUpBumpsQuadrant()
    {
        var (quadrant, remainder) = Float128<DefaultAccelerator>.FinishReduction(0, UInt256.Zero, _half512, PositiveOne);
        Assert.Equal(1, quadrant);
        AssertRemainderNearPiQuarter(remainder, negative: true);
    }

    [Fact]
    public void FinishReduction_JustBelowHalfKeepsQuadrant()
    {
        var (quadrant, remainder) = Float128<DefaultAccelerator>.FinishReduction(0, UInt256.Zero, _half512 - 1, PositiveOne);
        Assert.Equal(0, quadrant);
        AssertRemainderNearPiQuarter(remainder, negative: false);
    }

    [Fact]
    public void FinishReduction_JustAboveHalfBumpsQuadrant()
    {
        var (quadrant, remainder) = Float128<DefaultAccelerator>.FinishReduction(0, UInt256.One, _half512, PositiveOne);
        Assert.Equal(1, quadrant);
        AssertRemainderNearPiQuarter(remainder, negative: true);
    }

    [Fact]
    public void FinishReduction_AllZeroFractionStaysPut()
    {
        var (quadrant, remainder) = Float128<DefaultAccelerator>.FinishReduction(2, UInt256.Zero, UInt256.Zero, PositiveOne);
        Assert.Equal(2, quadrant);
        Assert.Equal(UInt128.Zero, RawStorage<DefaultAccelerator>.Bits(remainder.Hi));
        Assert.Equal(UInt128.Zero, RawStorage<DefaultAccelerator>.Bits(remainder.Lo));
    }

    [Fact]
    public void FinishReduction_NegativeInputFlipsQuadrantAndSign()
    {
        Float128<DefaultAccelerator> minusOne = -PositiveOne;
        var (quadrant, remainder) = Float128<DefaultAccelerator>.FinishReduction(0, UInt256.Zero, _half512, minusOne);
        Assert.Equal(3, quadrant);
        AssertRemainderNearPiQuarter(remainder, negative: false);
    }

    // ------------------------------------------------------------------
    // S1 constant provenance: derived from the table, not trusted
    // ------------------------------------------------------------------

    [Fact]
    public void S1ChunkConstantsTileTheTopOfTheTable()
    {
        BigInteger t = 0;
        for (int i = TwoOverPi.Words.Length - 1; i >= 0; i--) t = (t << 64) | TwoOverPi.Words[i];
        BigInteger c = t >> 16512;                                  // the top 896 bits of the table
        UInt128[] chunks =
        {
            new UInt128(Float128<DefaultAccelerator>.c_0_w1, Float128<DefaultAccelerator>.c_0_w0),
            new UInt128(Float128<DefaultAccelerator>.c_1_w1, Float128<DefaultAccelerator>.c_1_w0),
            new UInt128(Float128<DefaultAccelerator>.c_2_w1, Float128<DefaultAccelerator>.c_2_w0),
            new UInt128(Float128<DefaultAccelerator>.c_3_w1, Float128<DefaultAccelerator>.c_3_w0),
            new UInt128(Float128<DefaultAccelerator>.c_4_w1, Float128<DefaultAccelerator>.c_4_w0),
            new UInt128(Float128<DefaultAccelerator>.c_5_w1, Float128<DefaultAccelerator>.c_5_w0),
            new UInt128(Float128<DefaultAccelerator>.c_6_w1, Float128<DefaultAccelerator>.c_6_w0),
            new UInt128(Float128<DefaultAccelerator>.c_7_w1, Float128<DefaultAccelerator>.c_7_w0),
        };
        for (int i = 0; i < 8; i++)
        {
            BigInteger expected = (c >> (113 * i)) & ((BigInteger.One << 113) - 1);
            Assert.Equal(expected, (BigInteger)chunks[i]);
        }
    }

    // pi as an exact decimal rational (offline fixture): 3.xxx with 150 fractional digits,
    // truncated. The denominator is derived from the digit count so the pair cannot drift apart.
    private static readonly string _piDigits =
        "3141592653589793238462643383279502884197169399375105820974944592307816406286208998628034825342117067982148086513282306647093844609550582231725359408128";
    private static readonly BigInteger _piNumerator = BigInteger.Parse(_piDigits, NumberStyles.None, CultureInfo.InvariantCulture);
    private static readonly BigInteger _piDenominator = BigInteger.Pow(10, _piDigits.Length - 1);

    [Fact]
    public void S1KConstantIsPiScaledToAnInteger()
    {
        // K = round((pi/2) * 2^226) = round(pi * 2^225); the 150-digit pi is accurate to
        // 10^-150, so pi * 2^225 is known to 10^-150 * 2^225 < 2^-82 and the rounding is unambiguous.
        BigInteger k = (_piNumerator * BigInteger.Pow(2, 225) + _piDenominator / 2) / _piDenominator;
        BigInteger actual = (BigInteger)Float128<DefaultAccelerator>.K0
            | ((BigInteger)Float128<DefaultAccelerator>.K1 << 64)
            | ((BigInteger)Float128<DefaultAccelerator>.K2 << 128)
            | ((BigInteger)Float128<DefaultAccelerator>.K3 << 192);
        Assert.Equal(k, actual);
    }

    // ------------------------------------------------------------------
    // ProductToDD white-box: the leading-bit window branches
    // ------------------------------------------------------------------

    private static (Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo) ProductToDD(params ulong[] limbs)
    {
        Wide33 p = default;
        for (int i = 0; i < limbs.Length; i++) p[i] = limbs[i];
        return Float128<DefaultAccelerator>.ProductToDD(ref p, 1000);
    }

    private static UInt128 PowerOfTwoBits(int exponent)
    {
        // exact power of two: the fraction is zero (there is no stored implicit bit), so the
        // pattern is just the biased exponent shifted into place
        return (UInt128)(exponent + 16383) << 112;
    }

    [Fact]
    public void ProductToDD_AllZeroGivesZero()
    {
        var (hi, lo) = ProductToDD();
        Assert.Equal(UInt128.Zero, RawStorage<DefaultAccelerator>.Bits(hi));
        Assert.Equal(UInt128.Zero, RawStorage<DefaultAccelerator>.Bits(lo));
    }

    [Fact]
    public void ProductToDD_TopBitAt225()
    {
        // p = 2^225: hi window = 2^112 scaled to 2^(113 + e - 1234), lo window empty
        var (hi, lo) = ProductToDD(0UL, 0UL, 0UL, 1UL << 33);
        Assert.Equal(PowerOfTwoBits(1000 - 1009), RawStorage<DefaultAccelerator>.Bits(hi));
        Assert.Equal(UInt128.Zero, RawStorage<DefaultAccelerator>.Bits(lo));
    }

    [Fact]
    public void ProductToDD_TopBitBetween112And225()
    {
        // p = 2^150: leading bit in [112, 225), so shiftHi = 150 - 112 = 38 > 0 and shiftLo = 0;
        // the single 113-bit window anchors on the leading bit and the lo part is zero.
        var (hi, lo) = ProductToDD(0UL, 0UL, 1UL << 22);
        Assert.Equal(PowerOfTwoBits(1000 - 1084), RawStorage<DefaultAccelerator>.Bits(hi));
        Assert.Equal(UInt128.Zero, RawStorage<DefaultAccelerator>.Bits(lo));
    }

    [Fact]
    public void ProductToDD_TopBitBelow112()
    {
        // p = 2^50: a single window, no shift
        var (hi, lo) = ProductToDD(1UL << 50);
        Assert.Equal(PowerOfTwoBits(1000 - 1184), RawStorage<DefaultAccelerator>.Bits(hi));
        Assert.Equal(UInt128.Zero, RawStorage<DefaultAccelerator>.Bits(lo));
    }

    [Fact]
    public void ProductToDD_TwoSeparatedPowersFormExactDoubleDouble()
    {
        // p = 2^225 + 2^112: both 113-bit windows are exactly 2^112, scaling to 2^(e - 1009) and
        // 2^(e - 1122) — half an ulp apart at the hi scale, so the sum is a tie that rounds to
        // the even hi part and the lo part keeps the residual: the double-double represents
        // p * 2^(e - 1234) exactly.
        var (hi, lo) = ProductToDD(0UL, 1UL << 48, 0UL, 1UL << 33);
        Assert.Equal(PowerOfTwoBits(1000 - 1009), RawStorage<DefaultAccelerator>.Bits(hi));
        Assert.Equal(PowerOfTwoBits(1000 - 1122), RawStorage<DefaultAccelerator>.Bits(lo));
    }

    // ------------------------------------------------------------------
    // Endianness: the wide-int primitives are functions of logical limb values.
    // Operands with distinctive byte patterns (gradients and their reversals)
    // would expose any accidental byte-order dependence against the oracle.
    // ------------------------------------------------------------------

    [Fact]
    public void WideIntPrimitives_TrackLogicalValuesUnderByteDistinctiveOperands()
    {
        var rng = new Random(7);
        for (int i = 0; i < 50; i++)
        {
            Wide33 a = default, b = default;
            for (int k = 0; k < 33; k++)
            {
                // gradient limb and its byte reversal, interleaved with random limbs
                a[k] = k % 3 == 0 ? 0x0102030405060708UL
                      : k % 3 == 1 ? 0x0807060504030201UL
                      : (uint)rng.Next() | ((ulong)rng.Next() << 32) | ((ulong)rng.Next() << 63);
                b[k] = k % 2 == 0 ? 0x8001020304050607UL
                         : (uint)rng.Next() | ((ulong)rng.Next() << 32) | ((ulong)rng.Next() << 63);
            }
            BigInteger ea = 0, eb = 0;
            for (int k = 32; k >= 0; k--) { ea = (ea << 64) | a[k]; eb = (eb << 64) | b[k]; }

            Wide33 sub = default;
            WideInt.SubWide(ref a, 33, ref b, 33, ref sub, 33);
            BigInteger esub = 0;
            for (int k = 32; k >= 0; k--) esub = (esub << 64) | sub[k];
            BigInteger mod = BigInteger.Pow(2, 2112);
            BigInteger wrapped = (ea - eb) % mod;
            if (wrapped < 0) wrapped += mod;             // SubWide wraps positively, C# % does not
            Assert.Equal(wrapped, esub);

            // MulWide with na = nb = 16 multiplies the low 16 limbs; np = 32 = na + nb holds the
            // full product, so the oracle is exact (no truncation).
            Wide33 prod = default;
            WideInt.MulWide(ref a, 16, ref b, 16, ref prod, 32);
            BigInteger eprod = 0;
            for (int k = 31; k >= 0; k--) eprod = (eprod << 64) | prod[k];
            BigInteger mask16 = BigInteger.Pow(2, 1024) - 1;
            Assert.Equal((ea & mask16) * (eb & mask16), eprod);
        }
    }
}
