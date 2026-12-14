/*
 *  Copyright 2025-2026 Chosen Few Software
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

using QuadrupleLib.Accelerators;
using QuadrupleLib.Tests.Assertions.Types;
using QuadrupleLib.Utilities;
using Xunit;

namespace QuadrupleLib.Tests.Math
{
    public abstract class TrigonometryTests<TAccelerator>
        where TAccelerator : IAccelerator<TAccelerator>
    {
        private readonly ITestOutputHelper _outputHelper;

        private static readonly Float128<TAccelerator> _relativeTolerance = Float128<TAccelerator>.Parse("1E-32");

        public TrigonometryTests(ITestOutputHelper outputHelper)
        {
            _outputHelper = outputHelper;
        }

        [Fact]
        public void ComputeTable()
        {
            _outputHelper.WriteLine($"{new string(' ', 2)}x{new string(' ', 42)}sin(x){new string(' ', 42)}cos(x)");
            for (int i = 0; i <= 360; i += 15)
            {
                (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(i * Float128<TAccelerator>.Pi / 180);
                _outputHelper.WriteLine($"{i,3}{sin,48}{cos,48}");
            }
        }

        [Theory]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        public void IsFirstQuadrant(double thetaDeg)
        {
            (Float128<TAccelerator> y, Float128<TAccelerator> x) = Float128<TAccelerator>.SinCos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Assert.True(y > Float128<TAccelerator>.Zero && x > Float128<TAccelerator>.Zero);
        }

        [Theory]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        public void IsSecondQuadrant(double thetaDeg)
        {
            (Float128<TAccelerator> y, Float128<TAccelerator> x) = Float128<TAccelerator>.SinCos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Assert.True(y > Float128<TAccelerator>.Zero && x < Float128<TAccelerator>.Zero);
        }

        [Theory]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        public void IsThirdQuadrant(double thetaDeg)
        {
            (Float128<TAccelerator> y, Float128<TAccelerator> x) = Float128<TAccelerator>.SinCos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Assert.True(y < Float128<TAccelerator>.Zero && x < Float128<TAccelerator>.Zero);
        }

        [Theory]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        public void IsFourthQuadrant(double thetaDeg)
        {
            (Float128<TAccelerator> y, Float128<TAccelerator> x) = Float128<TAccelerator>.SinCos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Assert.True(y < Float128<TAccelerator>.Zero && x > Float128<TAccelerator>.Zero);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsSinEqualSinCos(double thetaDeg)
        {
            (Float128<TAccelerator> sinA, _) = Float128<TAccelerator>.SinCos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Float128<TAccelerator> sinB = Float128<TAccelerator>.Sin(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Assert.Equal(sinA, sinB);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsCosEqualSinCos(double thetaDeg)
        {
            (_, Float128<TAccelerator> cosA) = Float128<TAccelerator>.SinCos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Float128<TAccelerator> cosB = Float128<TAccelerator>.Cos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Assert.Equal(cosA, cosB);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsTanEqualSinCos(double thetaDeg)
        {
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Float128<TAccelerator> tan = Float128<TAccelerator>.Tan(thetaDeg * Float128<TAccelerator>.Pi / 180);
            Assert.Equal(sin / cos, tan);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsSinPiEqualSinCosPi(double thetaDeg)
        {
            (Float128<TAccelerator> sinPiA, _) = Float128<TAccelerator>.SinCosPi(thetaDeg / 180);
            Float128<TAccelerator> sinPiB = Float128<TAccelerator>.SinPi(thetaDeg / 180);
            Assert.Equal(sinPiA, sinPiB);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsCosPiEqualSinCosPi(double thetaDeg)
        {
            (_, Float128<TAccelerator> cosPiA) = Float128<TAccelerator>.SinCosPi(thetaDeg / 180);
            Float128<TAccelerator> cosPiB = Float128<TAccelerator>.CosPi(thetaDeg / 180);
            Assert.Equal(cosPiA, cosPiB);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsTanPiEqualSinCosPi(double thetaDeg)
        {
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(thetaDeg / 180);
            Float128<TAccelerator> tanPi = Float128<TAccelerator>.TanPi(thetaDeg / 180);
            Assert.Equal(sinPi / cosPi, tanPi);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsSinCosPiAgreesWithSinCos(double thetaDeg)
        {
            // The pi group reduces exactly modulo 2 and the radians path reduces by pi / 2; both then evaluate the
            // same double-double Taylor kernel. The reductions differ, so the two implementations agree to well
            // within 1E-9, but not bit for bit.
            (Float128<TAccelerator> sinA, Float128<TAccelerator> cosA) = Float128<TAccelerator>.SinCos(thetaDeg / 180 * Float128<TAccelerator>.Pi);
            (Float128<TAccelerator> sinB, Float128<TAccelerator> cosB) = Float128<TAccelerator>.SinCosPi(thetaDeg / 180);
            Float128<TAccelerator> tolerance = Float128<TAccelerator>.Parse("1E-9");

            Assert.True(Float128<TAccelerator>.Abs(sinA - sinB) <= tolerance);
            Assert.True(Float128<TAccelerator>.Abs(cosA - cosB) <= tolerance);
        }

        [Fact]
        public void AsinOfNaNIsNaN()
        {
            Float128<TAccelerator> y = Float128<TAccelerator>.Asin(Float128<TAccelerator>.NaN);
            Assert.True(Float128<TAccelerator>.IsNaN(y));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(y));
        }

        [Fact]
        public void AcosOfNaNIsNaN()
        {
            Float128<TAccelerator> y = Float128<TAccelerator>.Acos(Float128<TAccelerator>.NaN);
            Assert.True(Float128<TAccelerator>.IsNaN(y));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(y));
        }

        [Theory]
        [InlineData(-1.3)]
        [InlineData(1.5)]
        [InlineData(123.456)]
        public void AsinOfOutOfDomainIsNaN(double x)
        {
            Float128<TAccelerator> y = Float128<TAccelerator>.Asin(x);
            Assert.True(Float128<TAccelerator>.IsNaN(y));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(y));
        }

        [Theory]
        [InlineData(-1.3)]
        [InlineData(1.5)]
        [InlineData(123.456)]
        public void AcosOfOutOfDomainIsNaN(double x)
        {
            Float128<TAccelerator> y = Float128<TAccelerator>.Acos(x);
            Assert.True(Float128<TAccelerator>.IsNaN(y));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(y));
        }

        [Theory]
        [InlineData(-1.3)]
        [InlineData(1.5)]
        [InlineData(123.456)]
        public void AsinPiOfOutOfDomainIsNaN(double x)
        {
            Float128<TAccelerator> y = Float128<TAccelerator>.AsinPi(x);
            Assert.True(Float128<TAccelerator>.IsNaN(y));
        }

        [Theory]
        [InlineData(-1.3)]
        [InlineData(1.5)]
        [InlineData(123.456)]
        public void AcosPiOfOutOfDomainIsNaN(double x)
        {
            Float128<TAccelerator> y = Float128<TAccelerator>.AcosPi(x);
            Assert.True(Float128<TAccelerator>.IsNaN(y));
        }

        [Theory]
        [InlineData(3.0, 4.0)]
        [InlineData(1.5, 2.0)]
        [InlineData(1.0, 1.0)]
        [InlineData(5.6, 7.125)]
        public void HypotOfFiniteLegsIsDoubleHypot(double a, double b)
        {
            double c = double.Hypot(a, b);
            AssertX.RelativelyEqual(c, Float128<TAccelerator>.Hypot(a, b), Float128<TAccelerator>.Parse("1E-15"));
        }

        [Fact]
        public void HypotWithInfiniteLegIsPositiveInfinity()
        {
            // infinite leg gives +Inf
            Assert.True(Float128<TAccelerator>.IsPositiveInfinity(Float128<TAccelerator>.Hypot(Float128<TAccelerator>.PositiveInfinity, (Float128<TAccelerator>)3.0)));
            Assert.True(Float128<TAccelerator>.IsPositiveInfinity(Float128<TAccelerator>.Hypot((Float128<TAccelerator>)3.0, Float128<TAccelerator>.NegativeInfinity)));
        }

        [Fact]
        public void HypotWithInfiniteLegAndNaNLegIsPositiveInfinity()
        {
            // IEEE 754-2019: hypot(+Inf, NaN) is +Inf
            Assert.True(Float128<TAccelerator>.IsPositiveInfinity(Float128<TAccelerator>.Hypot(Float128<TAccelerator>.PositiveInfinity, Float128<TAccelerator>.NaN)));
        }

        [Fact]
        public void HypotOfZeroLegsIsPositiveZero()
        {
            // IEEE 754: hypot(±0, ±0) is +0
            Float128<TAccelerator> result = Float128<TAccelerator>.Hypot(Float128<TAccelerator>.Zero, Float128<TAccelerator>.NegativeZero);
            Assert.True(Float128<TAccelerator>.IsZero(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void HypotWithPositiveInfinityAndZeroIsPositiveInfinity()
        {
            // IEEE 754: hypot(+Inf, 0) is +Inf
            Assert.True(Float128<TAccelerator>.IsPositiveInfinity(Float128<TAccelerator>.Hypot(Float128<TAccelerator>.PositiveInfinity, Float128<TAccelerator>.Zero)));
        }

        [Theory]
        [InlineData(3.0, 4.0, 5.0)]
        [InlineData(-5.0, 12.0, 13.0)]
        [InlineData(0.0, -7.0, 7.0)]
        [InlineData(20.0, 21.0, 29.0)]
        public void HypotOfPythagoreanLegsIsExact(double a, double b, double expected)
        {
            // exact integer hypotenuse
            Assert.Equal((Float128<TAccelerator>)expected, Float128<TAccelerator>.Hypot(a, b));
        }

        [Fact]
        public void SinCosOfNegativeZeroIsNegativeZeroAndOne()
        {
            // IEEE 754: sin(-0) is -0 and cos(-0) is 1
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(Float128<TAccelerator>.NegativeZero);
            Assert.True(Float128<TAccelerator>.IsZero(sin));
            Assert.True(RawStorage<TAccelerator>.IsSignSet(sin));
            Assert.True(cos == Float128<TAccelerator>.One);
        }

        [Fact]
        public void SinOfNaNIsNaN()
        {
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.Sin(Float128<TAccelerator>.NaN)));
        }

        [Fact]
        public void SinOfPositiveInfinityIsNaN()
        {
            // IEEE 754: sin of an infinity is an invalid operation; this library then returns Float128.NaN, whose sign bit is clear
            Float128<TAccelerator> result = Float128<TAccelerator>.Sin(Float128<TAccelerator>.PositiveInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void SinOfNegativeInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.Sin(Float128<TAccelerator>.NegativeInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void CosOfPositiveInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.Cos(Float128<TAccelerator>.PositiveInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void TanOfPositiveInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.Tan(Float128<TAccelerator>.PositiveInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void SinCosOfPositiveInfinityIsNaN()
        {
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(Float128<TAccelerator>.PositiveInfinity);

            Assert.True(Float128<TAccelerator>.IsNaN(sin));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(sin));
            Assert.True(Float128<TAccelerator>.IsNaN(cos));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(cos));
        }

        [Fact]
        public void CosOfNegativeInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.Cos(Float128<TAccelerator>.NegativeInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void TanOfNegativeInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.Tan(Float128<TAccelerator>.NegativeInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void SinCosOfNegativeInfinityIsNaN()
        {
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(Float128<TAccelerator>.NegativeInfinity);

            Assert.True(Float128<TAccelerator>.IsNaN(sin));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(sin));
            Assert.True(Float128<TAccelerator>.IsNaN(cos));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(cos));
        }

        [Fact]
        public void SinPiOfNaNIsNaN()
        {
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.SinPi(Float128<TAccelerator>.NaN)));
        }

        [Fact]
        public void CosPiOfNaNIsNaN()
        {
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.CosPi(Float128<TAccelerator>.NaN)));
        }

        [Fact]
        public void TanPiOfNaNIsNaN()
        {
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.TanPi(Float128<TAccelerator>.NaN)));
        }

        [Fact]
        public void SinCosPiOfNaNIsNaN()
        {
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCosPi(Float128<TAccelerator>.NaN);

            Assert.True(Float128<TAccelerator>.IsNaN(sin));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(sin));
            Assert.True(Float128<TAccelerator>.IsNaN(cos));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(cos));
        }

        [Fact]
        public void SinPiOfPositiveInfinityIsNaN()
        {
            // IEEE 754: sin/cos of an infinity is an invalid operation; this library then returns Float128.NaN, whose sign bit is clear
            Float128<TAccelerator> result = Float128<TAccelerator>.SinPi(Float128<TAccelerator>.PositiveInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void CosPiOfPositiveInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.CosPi(Float128<TAccelerator>.PositiveInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void TanPiOfPositiveInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.TanPi(Float128<TAccelerator>.PositiveInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void SinCosPiOfPositiveInfinityIsNaN()
        {
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCosPi(Float128<TAccelerator>.PositiveInfinity);

            Assert.True(Float128<TAccelerator>.IsNaN(sin));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(sin));
            Assert.True(Float128<TAccelerator>.IsNaN(cos));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(cos));
        }

        [Fact]
        public void SinPiOfNegativeInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.SinPi(Float128<TAccelerator>.NegativeInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void CosPiOfNegativeInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.CosPi(Float128<TAccelerator>.NegativeInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void TanPiOfNegativeInfinityIsNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.TanPi(Float128<TAccelerator>.NegativeInfinity);
            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void SinCosPiOfNegativeInfinityIsNaN()
        {
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCosPi(Float128<TAccelerator>.NegativeInfinity);

            Assert.True(Float128<TAccelerator>.IsNaN(sin));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(sin));
            Assert.True(Float128<TAccelerator>.IsNaN(cos));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(cos));
        }

        [Fact]
        public void SinOf2To112MatchesReference()
        {
            // BREAKING_CHANGES.md §2: finite |x| >= 2^112 now returns a finite, correctly-rounded value
            // instead of the 0.6.0 library NaN. Reference: independent fixed-point sin/cos (Machin pi).
            Float128<TAccelerator> arg = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 112);

            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFEF4BCC8700E5D5B0949226CAB82BF"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Sin(arg)));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("BFFEF4BCC8700E5D5B0949226CAB82BF"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Sin(-arg)));
        }

        [Fact]
        public void CosOf2To112MatchesReference()
        {
            Float128<TAccelerator> arg = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 112);

            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFCAB322894D70A4EC06CBF2740004F"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Cos(arg)));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFCAB322894D70A4EC06CBF2740004F"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Cos(-arg)));
        }

        [Fact]
        public void TanOf2To112MatchesReference()
        {
            // Tan divides the separately-rounded sin and cos, so allow one ulp against the reference ratio.
            Float128<TAccelerator> arg = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 112);

            AssertX.WithinUlps(RawStorage<TAccelerator>.FromBits(RawStorage<TAccelerator>.ParseBits("40012C11FAD1B6B6AF9B319CEC0EF439")), Float128<TAccelerator>.Tan(arg), 1);
            AssertX.WithinUlps(RawStorage<TAccelerator>.FromBits(RawStorage<TAccelerator>.ParseBits("C0012C11FAD1B6B6AF9B319CEC0EF439")), Float128<TAccelerator>.Tan(-arg), 1);
        }

        [Fact]
        public void SinCosOf2To112MatchesReference()
        {
            Float128<TAccelerator> arg = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 112);
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(arg);

            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFEF4BCC8700E5D5B0949226CAB82BF"), RawStorage<TAccelerator>.Bits(sin));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFCAB322894D70A4EC06CBF2740004F"), RawStorage<TAccelerator>.Bits(cos));

            (sin, cos) = Float128<TAccelerator>.SinCos(-arg);

            Assert.Equal(RawStorage<TAccelerator>.ParseBits("BFFEF4BCC8700E5D5B0949226CAB82BF"), RawStorage<TAccelerator>.Bits(sin));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFCAB322894D70A4EC06CBF2740004F"), RawStorage<TAccelerator>.Bits(cos));
        }

        [Fact]
        public void SinCosOf2To1935MatchesReference()
        {
            // 2^1935 is far beyond the 0.6.0 guard; the Payne-Hanek reduction must keep the result accurate.
            // Reference: independent Machin pi + Taylor, 55 digits, computed outside the library.
            Float128<TAccelerator> arg = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 1935);
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(arg);

            AssertX.WithinUlps(Float128<TAccelerator>.Parse("-0.7863324609047525506563410174908094458327600478772266403"), sin, 1);
            AssertX.WithinUlps(Float128<TAccelerator>.Parse("-0.6178035779497200366498559301006919810470663442805247119"), cos, 1);

            // sin is odd and cos is even, bitwise including the sign of zero
            (Float128<TAccelerator> sinNeg, Float128<TAccelerator> cosNeg) = Float128<TAccelerator>.SinCos(-arg);
            Assert.Equal(-sin, sinNeg);
            Assert.Equal(cos, cosNeg);
        }

        [Fact]
        public void SinCosNearestHalfPiMatchesReference()
        {
            // The representable value nearest pi/2 is the tightest Payne-Hanek reduction: its distance from
            // the pole is about 4.3E-35, so the residual the reduction recovers is that small. This pins the
            // reduction at its worst case against an independent reference (mpmath, 50 digits).
            Float128<TAccelerator> arg = Float128<TAccelerator>.Parse("1.5707963267948966192313216916397513987395340490686");
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(arg));
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(arg);

            AssertX.WithinUlps(Float128<TAccelerator>.Parse("1.0"), sin, 1);
            AssertX.WithinUlps(Float128<TAccelerator>.Parse("4.3359050650618905123985220130216759843811616731283E-35"), cos, 1);

            // 3*pi/2 sits in the next binade (a coarser grid), so its nearest value is farther from the pole.
            Float128<TAccelerator> arg3 = Float128<TAccelerator>.Parse("4.7123889803846898576939650749192541962186021472059");
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("40012D97C7F3321D234F272993D1414A"), RawStorage<TAccelerator>.Bits(arg3));
            (Float128<TAccelerator> sin3, Float128<TAccelerator> cos3) = Float128<TAccelerator>.SinCos(arg3);

            AssertX.WithinUlps(Float128<TAccelerator>.Parse("-1.0"), sin3, 1);
            AssertX.WithinUlps(Float128<TAccelerator>.Parse("-1.3007715195185671537195566039065027953143485019385E-34"), cos3, 1);
        }

        [Fact]
        public void SinPiOf2To111IsZero()
        {
            // 2^111 is an even integer, so the exact reduction modulo 2 is 0 and sinpi is +0
            Float128<TAccelerator> result = Float128<TAccelerator>.SinPi(Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 111));

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(result));
        }

        [Fact]
        public void CosPiOf2To111IsOne()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.CosPi(Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 111));

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(result));
        }

        [Fact]
        public void TanPiOf2To111IsZero()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.TanPi(Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 111));

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(result));
        }

        [Fact]
        public void SinCosPiOf2To111IsZeroAndOne()
        {
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 111));

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(cosPi));
        }

        [Fact]
        public void SinAndCosOfArgumentJustBelowLimitIsFinite()
        {
            // the largest finite value below 2^112
            Float128<TAccelerator> below = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 112) - Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, -1);
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(below);

            Assert.True(Float128<TAccelerator>.IsFinite(sin));
            Assert.True(Float128<TAccelerator>.IsFinite(cos));
            Assert.True(Float128<TAccelerator>.IsFinite(Float128<TAccelerator>.Tan(below)));
        }

        [Fact]
        public void PiVariantsOfArgumentBelowLimitIsFinite()
        {
            // x * Pi is below 2^112 at x = 2^110, about 20% below the limit of about 1.65E+33
            Float128<TAccelerator> x = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 110);
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);

            Assert.True(Float128<TAccelerator>.IsFinite(sinPi));
            Assert.True(Float128<TAccelerator>.IsFinite(cosPi));
            Assert.True(Float128<TAccelerator>.IsFinite(Float128<TAccelerator>.TanPi(x)));
        }

        [Theory]
        [InlineData("1.6E+33")]
        [InlineData("-1.6E+33")]
        public void PiVariantsJustBelowLimitAreFinite(string text)
        {
            // 2^112 / Pi is about 1.6528E+33, so x * Pi is below 2^112 at 1.6E+33
            Float128<TAccelerator> x = Float128<TAccelerator>.Parse(text);
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);

            Assert.True(Float128<TAccelerator>.IsFinite(sinPi));
            Assert.True(Float128<TAccelerator>.IsFinite(cosPi));
            Assert.True(Float128<TAccelerator>.IsFinite(Float128<TAccelerator>.TanPi(x)));
        }

        [Theory]
        [InlineData("1.7E+33")]
        [InlineData("-1.7E+33")]
        public void PiVariantsOf1Point7E33AreExact(string text)
        {
            // 1.7E+33 is an even integer, so the exact reduction modulo 2 is 0: sinpi and tanpi are +/-0, cospi is 1
            Float128<TAccelerator> x = Float128<TAccelerator>.Parse(text);
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);
            Float128<TAccelerator> tanPi = Float128<TAccelerator>.TanPi(x);
            Float128<TAccelerator> zero = Float128<TAccelerator>.IsNegative(x) ? Float128<TAccelerator>.NegativeZero : Float128<TAccelerator>.Zero;

            Assert.Equal(RawStorage<TAccelerator>.Bits(zero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(zero), RawStorage<TAccelerator>.Bits(tanPi));
        }

        [Theory]
        [InlineData("1E+34")]
        [InlineData("-1E+34")]
        public void PiVariantsOf1E34AreExact(string text)
        {
            // 1E+34 is an even integer, so the exact reduction modulo 2 is 0: sinpi and tanpi are +/-0, cospi is 1
            Float128<TAccelerator> x = Float128<TAccelerator>.Parse(text);
            Float128<TAccelerator>[] results =
            [
                Float128<TAccelerator>.SinPi(x),
                Float128<TAccelerator>.CosPi(x),
                Float128<TAccelerator>.TanPi(x),
                Float128<TAccelerator>.SinCosPi(x).SinPi,
                Float128<TAccelerator>.SinCosPi(x).CosPi,
            ];
            Float128<TAccelerator> zero = Float128<TAccelerator>.IsNegative(x) ? Float128<TAccelerator>.NegativeZero : Float128<TAccelerator>.Zero;

            Assert.Equal(RawStorage<TAccelerator>.Bits(zero), RawStorage<TAccelerator>.Bits(results[0]));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(results[1]));
            Assert.Equal(RawStorage<TAccelerator>.Bits(zero), RawStorage<TAccelerator>.Bits(results[2]));
            Assert.Equal(RawStorage<TAccelerator>.Bits(zero), RawStorage<TAccelerator>.Bits(results[3]));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(results[4]));
        }

        [Fact]
        public void PiVariantsOfThreeQuartersAreWithinKernelTolerance()
        {
            // sqrt(2)/2 to 55 digits. The double-double Taylor kernel is within 1 ulp of the true value, so the
            // 1E-30 tolerance is about ten thousand times the expected error.
            Float128<TAccelerator> root = Float128<TAccelerator>.Parse("0.70710678118654752440084436210484903928483593768847403658834");
            Float128<TAccelerator> tolerance = Float128<TAccelerator>.Parse("1E-30");
            Float128<TAccelerator> threeQuarters = Float128<TAccelerator>.Parse("0.75");

            // sin(3Pi/4) = +sqrt(2)/2, cos(3Pi/4) = -sqrt(2)/2
            AssertX.RelativelyEqual(root, Float128<TAccelerator>.SinPi(threeQuarters), tolerance);
            AssertX.RelativelyEqual(root, Float128<TAccelerator>.SinCosPi(threeQuarters).SinPi, tolerance);
            AssertX.RelativelyEqual(-root, Float128<TAccelerator>.CosPi(threeQuarters), tolerance);

            // sin is odd and cos is even: sin(-3Pi/4) = -sqrt(2)/2, cos(-3Pi/4) = -sqrt(2)/2
            AssertX.RelativelyEqual(-root, Float128<TAccelerator>.SinPi(-threeQuarters), tolerance);
            AssertX.RelativelyEqual(-root, Float128<TAccelerator>.CosPi(-threeQuarters), tolerance);
        }

        private static Float128<TAccelerator> ParseSpecial(string text)
        {
            if (text == "inf")
            {
                return Float128<TAccelerator>.PositiveInfinity;
            }
            if (text == "-inf")
            {
                return Float128<TAccelerator>.NegativeInfinity;
            }
            return Float128<TAccelerator>.Parse(text);
        }

        [Theory]
        [InlineData("-0", "-0", "1", "-0")]
        [InlineData("0", "0", "1", "0")]
        [InlineData("0.5", "1", "0", "inf")]
        [InlineData("-0.5", "-1", "0", "-inf")]
        [InlineData("1", "0", "-1", "-0")]
        [InlineData("-1", "-0", "-1", "0")]
        [InlineData("2", "0", "1", "0")]
        [InlineData("-2", "-0", "1", "-0")]
        [InlineData("3", "0", "-1", "-0")]
        [InlineData("-3", "-0", "-1", "0")]
        [InlineData("1.5", "-1", "0", "-inf")]
        [InlineData("-1.5", "1", "0", "inf")]
        [InlineData("2.5", "1", "0", "inf")]
        [InlineData("-2.5", "-1", "0", "-inf")]
        [InlineData("1E+34", "0", "1", "0")]
        [InlineData("-1E+34", "-0", "1", "-0")]
        [InlineData("1.6E+33", "0", "1", "0")]
        [InlineData("-1.6E+33", "-0", "1", "-0")]
        [InlineData("1.7E+33", "0", "1", "0")]
        [InlineData("-1.7E+33", "-0", "1", "-0")]
        public void PiVariantsOfSpecialArgumentsAreExact(string text, string sinText, string cosText, string tanText)
        {
            // Integers reduce to 0 or +-1 modulo 2 and halves to +-1/2, so the kernels see phi = 0 and the results
            // are exact. sinpi is odd, cospi is even, and tanpi = sinpi / cospi, so the zero signs follow IEEE division.
            Float128<TAccelerator> x = Float128<TAccelerator>.Parse(text);
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);
            Float128<TAccelerator> tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.Equal(RawStorage<TAccelerator>.Bits(ParseSpecial(sinText)), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(ParseSpecial(cosText)), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(ParseSpecial(tanText)), RawStorage<TAccelerator>.Bits(tanPi));
        }

        [Theory]
        [InlineData(111)]
        [InlineData(113)]
        public void PiVariantsOfEvenPowersOfTwoAreExact(int exponent)
        {
            // 2^e is an even integer for e >= 1, so the exact reduction modulo 2 is 0
            Float128<TAccelerator> x = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, exponent);
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);
            Float128<TAccelerator> tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(tanPi));

            x = -x;
            (sinPi, cosPi) = Float128<TAccelerator>.SinCosPi(x);
            tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeZero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeZero), RawStorage<TAccelerator>.Bits(tanPi));
        }

        [Fact]
        public void PiVariantsOfOddNeighborOf2To111AreExact()
        {
            // 2^111 + 1 is an odd integer, so the exact reduction modulo 2 is +-1: sinpi is +/-0, cospi is -1, tanpi is -/+0
            Float128<TAccelerator> x = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 111) + Float128<TAccelerator>.One;
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);
            Float128<TAccelerator> tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeOne), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeZero), RawStorage<TAccelerator>.Bits(tanPi));

            x = -x;
            (sinPi, cosPi) = Float128<TAccelerator>.SinCosPi(x);
            tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeZero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeOne), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(tanPi));
        }

        [Fact]
        public void PiVariantsOfLargestFiniteAreExact()
        {
            // the largest finite value is an even integer, so the exact reduction modulo 2 is 0
            Float128<TAccelerator> x = RawStorage<TAccelerator>.LargestFinite();
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);
            Float128<TAccelerator> tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(tanPi));

            x = -x;
            (sinPi, cosPi) = Float128<TAccelerator>.SinCosPi(x);
            tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeZero), RawStorage<TAccelerator>.Bits(sinPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(cosPi));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeZero), RawStorage<TAccelerator>.Bits(tanPi));
        }

        [Theory]
        [InlineData(0, "0", "1")]
        [InlineData(15, "0.25881904510252074831130608376321791373635355736765514828497", "0.96592582628906829051110484180288658260491960082254133394633")]
        [InlineData(30, "0.499999999999999974828477297208758281215243487594783744556028", "0.866025403784438661296508579122235400418932003482579792793802")]
        [InlineData(45, "0.707106781186547524400844362104848992173623194579313708127756", "0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(60, "0.866025403784438617698152354014335563868843143192214251496238", "0.500000000000000050343045405582482185715049173107128024502281")]
        [InlineData(75, "0.965925826289068301795189768024853207836728516853423556960053", "0.258819045102520706198527822180726327403560291347057487488504")]
        [InlineData(90, "1", "0")]
        [InlineData(-285, "0.965925826289068346931529472912701123540000844150970458827799", "0.258819045102520537747414775850755070951029039813241551558889")]
        [InlineData(-300, "0.866025403784438530501439903798516149986735453443989345127199", "0.500000000000000201372181622329918631727988659440283554124926")]
        [InlineData(-315, "0.707106781186547524400844362104848992173623194579313708127756", "0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(-330, "0.500000000000000201372181622329918631727988659440283554124926", "0.866025403784438530501439903798516149986735453443989345127199")]
        [InlineData(-345, "0.258819045102520537747414775850755070951029039813241551558889", "0.965925826289068346931529472912701123540000844150970458827799")]
        [InlineData(-360, "-0", "1")]
        [InlineData(105, "0.965925826289068256658850063136975921701804284209117551428683", "-0.258819045102520874649640868510689687543319555213875893908555")]
        [InlineData(120, "0.866025403784438704894864804230128688807209947171044943766361", "-0.49999999999999989931390918883503052485554902761073335265389")]
        [InlineData(135, "0.707106781186547524400844362104848992173623194579313708127756", "-0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(150, "0.49999999999999989931390918883503052485554902761073335265389", "-0.866025403784438704894864804230128688807209947171044943766361")]
        [InlineData(165, "0.258819045102520874649640868510689687543319555213875893908555", "-0.965925826289068256658850063136975921701804284209117551428683")]
        [InlineData(180, "0", "-1")]
        [InlineData(-195, "0.258819045102520537747414775850755070951029039813241551558889", "-0.965925826289068346931529472912701123540000844150970458827799")]
        [InlineData(-210, "0.500000000000000201372181622329918631727988659440283554124926", "-0.866025403784438530501439903798516149986735453443989345127199")]
        [InlineData(-225, "0.707106781186547524400844362104848992173623194579313708127756", "-0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(-240, "0.866025403784438530501439903798516149986735453443989345127199", "-0.500000000000000201372181622329918631727988659440283554124926")]
        [InlineData(-255, "0.965925826289068346931529472912701123540000844150970458827799", "-0.258819045102520537747414775850755070951029039813241551558889")]
        [InlineData(-270, "1", "0")]
        [InlineData(195, "-0.258819045102520537747414775850755070951029039813241551558889", "-0.965925826289068346931529472912701123540000844150970458827799")]
        [InlineData(210, "-0.500000000000000201372181622329918631727988659440283554124926", "-0.866025403784438530501439903798516149986735453443989345127199")]
        [InlineData(225, "-0.707106781186547524400844362104848992173623194579313708127756", "-0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(240, "-0.866025403784438530501439903798516149986735453443989345127199", "-0.500000000000000201372181622329918631727988659440283554124926")]
        [InlineData(255, "-0.965925826289068346931529472912701123540000844150970458827799", "-0.258819045102520537747414775850755070951029039813241551558889")]
        [InlineData(-180, "-0", "-1")]
        [InlineData(-105, "-0.965925826289068256658850063136975921701804284209117551428683", "-0.258819045102520874649640868510689687543319555213875893908555")]
        [InlineData(-120, "-0.866025403784438704894864804230128688807209947171044943766361", "-0.49999999999999989931390918883503052485554902761073335265389")]
        [InlineData(-135, "-0.707106781186547524400844362104848992173623194579313708127756", "-0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(-150, "-0.49999999999999989931390918883503052485554902761073335265389", "-0.866025403784438704894864804230128688807209947171044943766361")]
        [InlineData(-165, "-0.258819045102520874649640868510689687543319555213875893908555", "-0.965925826289068256658850063136975921701804284209117551428683")]
        [InlineData(270, "-1", "0")]
        [InlineData(285, "-0.965925826289068346931529472912701123540000844150970458827799", "0.258819045102520537747414775850755070951029039813241551558889")]
        [InlineData(300, "-0.866025403784438530501439903798516149986735453443989345127199", "0.500000000000000201372181622329918631727988659440283554124926")]
        [InlineData(315, "-0.707106781186547524400844362104848992173623194579313708127756", "0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(330, "-0.500000000000000201372181622329918631727988659440283554124926", "0.866025403784438530501439903798516149986735453443989345127199")]
        [InlineData(345, "-0.258819045102520537747414775850755070951029039813241551558889", "0.965925826289068346931529472912701123540000844150970458827799")]
        [InlineData(360, "0", "1")]
        [InlineData(-15, "-0.25881904510252074831130608376321791373635355736765514828497", "0.96592582628906829051110484180288658260491960082254133394633")]
        [InlineData(-30, "-0.499999999999999974828477297208758281215243487594783744556028", "0.866025403784438661296508579122235400418932003482579792793802")]
        [InlineData(-45, "-0.707106781186547524400844362104848992173623194579313708127756", "0.707106781186547524400844362104848992173623194579313708127756")]
        [InlineData(-60, "-0.866025403784438617698152354014335563868843143192214251496238", "0.500000000000000050343045405582482185715049173107128024502281")]
        [InlineData(-75, "-0.965925826289068301795189768024853207836728516853423556960053", "0.258819045102520706198527822180726327403560291347057487488504")]
        [InlineData(-90, "-1", "0")]
        public void IsSinPiWithinOneUlpOfReference(double thetaDeg, string sinRef, string cosRef)
        {
            // References are the correctly-rounded binary128 of sin(pi x) and cos(pi x), computed outside the
            // library from a 380-digit pi (Machin) and the Taylor series, with the tail below 2^-350.
            // x is the exact binary128 promotion of the double thetaDeg / 180.
            Float128<TAccelerator> x = thetaDeg / 180;

            AssertX.WithinUlps(Float128<TAccelerator>.Parse(sinRef), Float128<TAccelerator>.SinPi(x), 1);
            AssertX.WithinUlps(Float128<TAccelerator>.Parse(cosRef), Float128<TAccelerator>.CosPi(x), 1);
        }

        [Fact]
        public void IsSinPiOfTinyArgumentExactlyPiTimesArgument()
        {
            // For x = 2^-60 the first correction phi^3 / 6 is below half an ulp of phi, so sin(pi x) rounds to
            // pi x itself. Reference: the correctly-rounded binary128 of pi * 2^-60, computed outside the library.
            Float128<TAccelerator> x = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, -60);

            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FC4921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.SinPi(x)));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.CosPi(x)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsSinPiOddAndCosPiEven(double thetaDeg)
        {
            // sinpi is odd and cospi is even, bitwise including the sign of zero
            Float128<TAccelerator> x = thetaDeg / 180;

            Assert.Equal(RawStorage<TAccelerator>.Bits(-Float128<TAccelerator>.SinPi(x)), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.SinPi(-x)));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.CosPi(x)), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.CosPi(-x)));
        }

        [Theory]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsSinPiPeriodTwo(double thetaDeg)
        {
            // sinpi and cospi have period 2 in x, and the exact reduction makes the results bit for bit identical.
            // -180 and -360 are excluded: at negative integer x the sine is -0, while at x + 2 it is +0.
            Float128<TAccelerator> x = thetaDeg / 180;

            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.SinPi(x)), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.SinPi(x + 2)));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.CosPi(x)), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.CosPi(x + 2)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(30)]
        [InlineData(45)]
        [InlineData(60)]
        [InlineData(75)]
        [InlineData(90)]
        [InlineData(-285)]
        [InlineData(-300)]
        [InlineData(-315)]
        [InlineData(-330)]
        [InlineData(-345)]
        [InlineData(-360)]
        [InlineData(105)]
        [InlineData(120)]
        [InlineData(135)]
        [InlineData(150)]
        [InlineData(165)]
        [InlineData(180)]
        [InlineData(-195)]
        [InlineData(-210)]
        [InlineData(-225)]
        [InlineData(-240)]
        [InlineData(-255)]
        [InlineData(-270)]
        [InlineData(195)]
        [InlineData(210)]
        [InlineData(225)]
        [InlineData(240)]
        [InlineData(255)]
        [InlineData(-180)]
        [InlineData(-105)]
        [InlineData(-120)]
        [InlineData(-135)]
        [InlineData(-150)]
        [InlineData(-165)]
        [InlineData(270)]
        [InlineData(285)]
        [InlineData(300)]
        [InlineData(315)]
        [InlineData(330)]
        [InlineData(345)]
        [InlineData(360)]
        [InlineData(-15)]
        [InlineData(-30)]
        [InlineData(-45)]
        [InlineData(-60)]
        [InlineData(-75)]
        [InlineData(-90)]
        public void IsSinSquaredPlusCosSquaredOne(double thetaDeg)
        {
            // sin^2 + cos^2 = 1 to within the kernel error, about 1 ulp
            Float128<TAccelerator> x = thetaDeg / 180;
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);
            Float128<TAccelerator> deviation = sinPi * sinPi + cosPi * cosPi - Float128<TAccelerator>.One;

            Assert.True(Float128<TAccelerator>.Abs(deviation) <= Float128<TAccelerator>.Parse("1E-30"));
        }

        [Fact]
        public void SinOfNegativeZeroIsNegativeZero()
        {
            // IEEE 754: sin preserves the sign of a zero argument
            Float128<TAccelerator> result = Float128<TAccelerator>.Sin(-Float128<TAccelerator>.Zero);

            Assert.True(Float128<TAccelerator>.IsZero(result));
            Assert.True(Float128<TAccelerator>.IsNegative(result));
        }

        [Fact]
        public void AtanOfNaNIsNaN()
        {
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.Atan(Float128<TAccelerator>.NaN)));
        }

        [Fact]
        public void AtanOfPositiveInfinityIsHalfPi()
        {
            // reference: pi/2 to 100 digits
            Float128<TAccelerator> halfPi = Float128<TAccelerator>.Parse("1.5707963267948966192313216916397514420985846996875529104874722961539082031431044993140174126710585339");
            AssertX.RelativelyEqual(halfPi, Float128<TAccelerator>.Atan(Float128<TAccelerator>.PositiveInfinity), _relativeTolerance);
        }

        [Fact]
        public void AtanOfNegativeInfinityIsNegativeHalfPi()
        {
            // reference: pi/2 to 100 digits
            Float128<TAccelerator> halfPi = Float128<TAccelerator>.Parse("1.5707963267948966192313216916397514420985846996875529104874722961539082031431044993140174126710585339");
            AssertX.RelativelyEqual(-halfPi, Float128<TAccelerator>.Atan(Float128<TAccelerator>.NegativeInfinity), _relativeTolerance);
        }

        [Fact]
        public void AtanOfSmallArgumentIsArgument()
        {
            // atan(x) rounds to x
            Float128<TAccelerator> tiny = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, -57);
            Float128<TAccelerator> subnormal = RawStorage<TAccelerator>.FromBits((UInt128)1);
            Assert.Equal(RawStorage<TAccelerator>.Bits(tiny), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan(tiny)));
            Assert.Equal(RawStorage<TAccelerator>.Bits(subnormal), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan(subnormal)));
        }

        [Fact]
        public void Atan2OfZeroAndZeroIsPositiveZero()
        {
            // IEEE 754-2008: atan2(+0, +0) is +0
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(Float128<TAccelerator>.Zero, Float128<TAccelerator>.Zero);

            Assert.True(Float128<TAccelerator>.IsZero(result));
            Assert.False(Float128<TAccelerator>.IsNegative(result));
        }

        [Fact]
        public void Atan2OfPositiveZeroAndNegativeZeroIsPi()
        {
            // reference: pi
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(Float128<TAccelerator>.Zero, -Float128<TAccelerator>.Zero);

            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("3.14159265358979323846264338327950288"), result, _relativeTolerance);
            Assert.False(Float128<TAccelerator>.IsNegative(result));
        }

        [Fact]
        public void Atan2OfNegativeZeroAndNegativeZeroIsNegativePi()
        {
            // reference: -pi (atan2(-0, -0) is negative pi)
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(-Float128<TAccelerator>.Zero, -Float128<TAccelerator>.Zero);

            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("-3.14159265358979323846264338327950288"), result, _relativeTolerance);
            Assert.True(Float128<TAccelerator>.IsNegative(result));
        }

        [Fact]
        public void Atan2WithNaNOperandIsPositiveNaN()
        {
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(Float128<TAccelerator>.NaN, Float128<TAccelerator>.Zero);

            Assert.True(Float128<TAccelerator>.IsNaN(result));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(result));
        }

        [Fact]
        public void Atan2OfPositiveOneAndZeroIsHalfPi()
        {
            // reference: pi / 2
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(1.0, 0.0);

            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("1.57079632679489661923132169163975144"), result, _relativeTolerance);
        }

        [Fact]
        public void Atan2OfNegativeOneAndZeroIsNegativeHalfPi()
        {
            // reference: pi / 2
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(-1.0, 0.0);

            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("-1.57079632679489661923132169163975144"), result, _relativeTolerance);
        }

        [Fact]
        public void Atan2OfPositiveInfinityAndNegativeInfinityIsThreePiOverFour()
        {
            // reference: 3 pi / 4
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(Float128<TAccelerator>.PositiveInfinity, Float128<TAccelerator>.NegativeInfinity);

            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("2.35619449019234492884698253745962716"), result, _relativeTolerance);
        }

        [Fact]
        public void Atan2OfNegativeInfinityAndNegativeInfinityIsNegativeThreePiOverFour()
        {
            // reference: 3 pi / 4
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(Float128<TAccelerator>.NegativeInfinity, Float128<TAccelerator>.NegativeInfinity);

            AssertX.RelativelyEqual(-Float128<TAccelerator>.Parse("2.35619449019234492884698253745962716"), result, _relativeTolerance);
        }

        [Fact]
        public void Atan2OfPositiveInfinityAndPositiveInfinityIsPiOverFour()
        {
            // reference: pi / 4
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(Float128<TAccelerator>.PositiveInfinity, Float128<TAccelerator>.PositiveInfinity);

            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.785398163397448309615660845819875721"), result, _relativeTolerance);
        }

        [Fact]
        public void Atan2OfNegativeInfinityAndPositiveInfinityIsNegativePiOverFour()
        {
            // reference: pi / 4
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(Float128<TAccelerator>.NegativeInfinity, Float128<TAccelerator>.PositiveInfinity);

            AssertX.RelativelyEqual(-Float128<TAccelerator>.Parse("0.785398163397448309615660845819875721"), result, _relativeTolerance);
        }

        [Fact]
        public void Atan2OfInfiniteYAndFiniteXIsHalfPiWithSignOfY()
        {
            // reference: pi / 2
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(Float128<TAccelerator>.PositiveInfinity, 1.0)));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("BFFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(Float128<TAccelerator>.NegativeInfinity, 1.0)));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(Float128<TAccelerator>.PositiveInfinity, -1.0)));
        }

        [Fact]
        public void Atan2OfFiniteYAndPositiveInfinityXIsZeroWithSignOfY()
        {
            // IEEE 754-2008: atan2(y, +inf) is +/- 0 for finite y
            Float128<TAccelerator> positive = Float128<TAccelerator>.Atan2(1.0, Float128<TAccelerator>.PositiveInfinity);
            Float128<TAccelerator> negative = Float128<TAccelerator>.Atan2(-1.0, Float128<TAccelerator>.PositiveInfinity);

            Assert.True(Float128<TAccelerator>.IsZero(positive));
            Assert.False(Float128<TAccelerator>.IsNegative(positive));
            Assert.True(Float128<TAccelerator>.IsZero(negative));
            Assert.True(Float128<TAccelerator>.IsNegative(negative));
        }

        [Fact]
        public void Atan2OfFiniteYAndNegativeInfinityXIsPiWithSignOfY()
        {
            // reference: pi
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("4000921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(1.0, Float128<TAccelerator>.NegativeInfinity)));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("C000921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(-1.0, Float128<TAccelerator>.NegativeInfinity)));
        }

        [Fact]
        public void Atan2OfNegativeZeroAndPositiveZeroIsNegativeZero()
        {
            // IEEE 754-2008: atan2(-0, +0) is -0
            Float128<TAccelerator> result = Float128<TAccelerator>.Atan2(-Float128<TAccelerator>.Zero, Float128<TAccelerator>.Zero);

            Assert.True(Float128<TAccelerator>.IsZero(result));
            Assert.True(Float128<TAccelerator>.IsNegative(result));
        }

        [Fact]
        public void Atan2OfNegativeZeroAndNegativeInfinityIsNegativePi()
        {
            // reference: pi
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("C000921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(-Float128<TAccelerator>.Zero, Float128<TAccelerator>.NegativeInfinity)));
        }

        [Fact]
        public void Atan2OfNegativeZeroAndNegativeOneIsNegativePi()
        {
            // reference: -pi (C99 F.9.1.4: atan2(±0, x) is ±pi for x < 0)
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("C000921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(-Float128<TAccelerator>.Zero, -Float128<TAccelerator>.One)));
        }

        [Fact]
        public void Atan2OfHugeRatioIsHalfPi()
        {
            // reference: pi / 2
            Float128<TAccelerator> y = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 16381);
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(y, Float128<TAccelerator>.One)));
        }

        [Fact]
        public void Atan2OfTinyRatioWithPositiveXIsRatio()
        {
            // atan(t) = t for tiny t
            Float128<TAccelerator> tiny = Float128<TAccelerator>.Parse("1E-4900");
            Assert.Equal(tiny, Float128<TAccelerator>.Atan2(tiny, Float128<TAccelerator>.One));
        }

        [Fact]
        public void Atan2OfTinyRatioWithNegativeXIsPi()
        {
            // reference: pi
            Float128<TAccelerator> tiny = Float128<TAccelerator>.Parse("1E-4900");
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("4000921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(tiny, -Float128<TAccelerator>.One)));
        }

        [Fact]
        public void Atan2OfFiniteYAndNegativeZeroXIsHalfPiWithSignOfY()
        {
            // reference: pi / 2
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(1.0, -Float128<TAccelerator>.Zero)));
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("BFFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan2(-1.0, -Float128<TAccelerator>.Zero)));
        }

        [Fact]
        public void AsinOfOneIsHalfPi()
        {
            // reference: pi / 2
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("3FFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Asin(Float128<TAccelerator>.One)));
        }

        [Fact]
        public void AsinOfNegativeOneIsNegativeHalfPi()
        {
            // reference: -pi / 2
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("BFFF921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Asin(-Float128<TAccelerator>.One)));
        }

        [Fact]
        public void AsinOfSmallArgumentIsArgument()
        {
            // asin(x) rounds to x
            Float128<TAccelerator> tiny = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, -57);
            Float128<TAccelerator> subnormal = RawStorage<TAccelerator>.FromBits((UInt128)1);
            Assert.Equal(RawStorage<TAccelerator>.Bits(tiny), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Asin(tiny)));
            Assert.Equal(RawStorage<TAccelerator>.Bits(subnormal), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Asin(subnormal)));
        }

        [Fact]
        public void AsinOfSignedZeroIsSignedZero()
        {
            // IEEE 754 and C99: asin(+-0) = +-0
            Float128<TAccelerator> positive = Float128<TAccelerator>.Asin(Float128<TAccelerator>.Zero);
            Assert.True(Float128<TAccelerator>.IsZero(positive));
            Assert.False(RawStorage<TAccelerator>.IsSignSet(positive));

            Float128<TAccelerator> negative = Float128<TAccelerator>.Asin(Float128<TAccelerator>.NegativeZero);
            Assert.True(Float128<TAccelerator>.IsZero(negative));
            Assert.True(RawStorage<TAccelerator>.IsSignSet(negative));
        }

        [Fact]
        public void AcosOfOneIsZero()
        {
            // reference: acos(1) = 0
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Acos(Float128<TAccelerator>.One)));
        }

        [Fact]
        public void AcosOfNegativeOneIsPi()
        {
            // reference: pi
            Assert.Equal(RawStorage<TAccelerator>.ParseBits("4000921FB54442D18469898CC51701B8"), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Acos(-Float128<TAccelerator>.One)));
        }

        [Fact]
        public void HypotOfLargeEqualLegsIsScaledSquareRootOfTwo()
        {
            // reference: sqrt(2)
            Float128<TAccelerator> leg = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, 16000);
            Float128<TAccelerator> ratio = Float128<TAccelerator>.Hypot(leg, leg) / leg;
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("1.41421356237309504880168872420969807856967"), ratio, _relativeTolerance);
        }

        [Fact]
        public void HypotOfSubnormalLegsIsExact()
        {
            // subnormal operands
            Float128<TAccelerator> three = RawStorage<TAccelerator>.FromBits((UInt128)3);
            Float128<TAccelerator> four = RawStorage<TAccelerator>.FromBits((UInt128)4);
            Assert.Equal(RawStorage<TAccelerator>.FromBits((UInt128)5), Float128<TAccelerator>.Hypot(three, four));
        }

        [Fact]
        public void HypotWithNaNLegIsNaN()
        {
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.Hypot(Float128<TAccelerator>.NaN, (Float128<TAccelerator>)3.0)));
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.Hypot((Float128<TAccelerator>)3.0, Float128<TAccelerator>.NaN)));
            Assert.True(Float128<TAccelerator>.IsNaN(Float128<TAccelerator>.Hypot(Float128<TAccelerator>.NaN, Float128<TAccelerator>.NaN)));
        }

        [Fact]
        public void AcosOfInteriorPointsMatchesReference()
        {
            // reference: acos(1/2) = pi/3, acos(-1/2) = 2pi/3, acos(0) = pi/2
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("1.047197551196597746154214461093167628"), Float128<TAccelerator>.Acos(0.5), _relativeTolerance);
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("2.094395102393195492308428922186335256"), Float128<TAccelerator>.Acos(-0.5), _relativeTolerance);
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("1.570796326794896619231321691639751442"), Float128<TAccelerator>.Acos(0.0), _relativeTolerance);
        }

        [Fact]
        public void AsinPiOfInteriorPointsMatchesReference()
        {
            // reference: asin(1/2) / pi = 1/6, asin(-1/2) / pi = -1/6
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.1666666666666666666666666666666666666667"), Float128<TAccelerator>.AsinPi(0.5), _relativeTolerance);
            AssertX.RelativelyEqual(-Float128<TAccelerator>.Parse("0.1666666666666666666666666666666666666667"), Float128<TAccelerator>.AsinPi(-0.5), _relativeTolerance);
        }

        [Fact]
        public void AcosPiOfEndpointsIsExact()
        {
            // acos(1) = 0 and acos(-1) = pi, so AcosPi(1) = +0 and AcosPi(-1) = 1
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.AcosPi(Float128<TAccelerator>.One)));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.One), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.AcosPi(-Float128<TAccelerator>.One)));
        }

        [Fact]
        public void AcosPiOfInteriorPointsMatchesReference()
        {
            // reference: acos(1/2) / pi = 1/3, acos(-1/2) / pi = 2/3
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.3333333333333333333333333333333333333333"), Float128<TAccelerator>.AcosPi(0.5), _relativeTolerance);
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.6666666666666666666666666666666666666667"), Float128<TAccelerator>.AcosPi(-0.5), _relativeTolerance);
        }

        [Fact]
        public void AtanOfInteriorPointsMatchesReference()
        {
            // reference: atan(-1/2) = -atan(1/2), atan(2) = pi/2 - atan(1/2)
            AssertX.RelativelyEqual(-Float128<TAccelerator>.Parse("0.4636476090008061162142562314612144020285"), Float128<TAccelerator>.Atan(-0.5), _relativeTolerance);
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("1.107148717794090503017065460178537040070"), Float128<TAccelerator>.Atan(2.0), _relativeTolerance);
        }

        [Fact]
        public void AtanOfSignedZeroIsSignedZero()
        {
            // IEEE 754 and C99: atan(+-0) = +-0
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Zero), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan(Float128<TAccelerator>.Zero)));
            Assert.Equal(RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.NegativeZero), RawStorage<TAccelerator>.Bits(Float128<TAccelerator>.Atan(Float128<TAccelerator>.NegativeZero)));
        }

        [Fact]
        public void AtanPiOfInteriorPointsMatchesReference()
        {
            // reference: atan(1) / pi = 1/4, atan(-1) / pi = -1/4
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.25"), Float128<TAccelerator>.AtanPi(1.0), _relativeTolerance);
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("-0.25"), Float128<TAccelerator>.AtanPi(-1.0), _relativeTolerance);
        }

        [Fact]
        public void Atan2OfFiniteNonZeroOperandsMatchesReference()
        {
            // reference: quadrants I, IV, II, III: pi/4, -pi/4, 3pi/4, -3pi/4
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.7853981633974483096156608458198757210"), Float128<TAccelerator>.Atan2(1.0, 1.0), _relativeTolerance);
            AssertX.RelativelyEqual(-Float128<TAccelerator>.Parse("0.7853981633974483096156608458198757210"), Float128<TAccelerator>.Atan2(-1.0, 1.0), _relativeTolerance);
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("2.356194490192344928846982537459627163"), Float128<TAccelerator>.Atan2(1.0, -1.0), _relativeTolerance);
            AssertX.RelativelyEqual(-Float128<TAccelerator>.Parse("2.356194490192344928846982537459627163"), Float128<TAccelerator>.Atan2(-1.0, -1.0), _relativeTolerance);
        }

        [Fact]
        public void Atan2PiOfFiniteNonZeroOperandsMatchesReference()
        {
            // reference: atan2(y, x) / pi for (1, 1), (1, -1), (-1, -1)
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.25"), Float128<TAccelerator>.Atan2Pi(1.0, 1.0), _relativeTolerance);
            AssertX.RelativelyEqual(Float128<TAccelerator>.Parse("0.75"), Float128<TAccelerator>.Atan2Pi(1.0, -1.0), _relativeTolerance);
            AssertX.RelativelyEqual(-Float128<TAccelerator>.Parse("0.75"), Float128<TAccelerator>.Atan2Pi(-1.0, -1.0), _relativeTolerance);
        }

        [Fact]
        public void Negate512ComputesTwosComplementWithBorrow()
        {
            // lo == 0: the borrow ripples into hi. 2^512 - (1 * 2^256 + 0) = (2^256 - 1) * 2^256 + 0
            var (hi, lo) = Float128<TAccelerator>.Negate512(UInt256.One, UInt256.Zero);
            Assert.Equal(UInt256.MaxValue, hi);
            Assert.Equal(UInt256.Zero, lo);

            // lo == 0, hi maximal: 2^512 - ((2^256 - 1) * 2^256 + 0) = 2^256
            (hi, lo) = Float128<TAccelerator>.Negate512(UInt256.MaxValue, UInt256.Zero);
            Assert.Equal(UInt256.One, hi);
            Assert.Equal(UInt256.Zero, lo);

            // lo != 0: no borrow. 2^512 - (1 * 2^256 + 1) = (2^256 - 2) * 2^256 + (2^256 - 1)
            (hi, lo) = Float128<TAccelerator>.Negate512(UInt256.One, UInt256.One);
            Assert.Equal(UInt256.MaxValue - UInt256.One, hi);
            Assert.Equal(UInt256.MaxValue, lo);

            // lo != 0, both maximal: 2^512 - ((2^256 - 1) * 2^256 + (2^256 - 1)) = 1
            (hi, lo) = Float128<TAccelerator>.Negate512(UInt256.MaxValue, UInt256.MaxValue);
            Assert.Equal(UInt256.Zero, hi);
            Assert.Equal(UInt256.One, lo);
        }

        [Fact]
        public void FractionToDDNormalizesFractionsWhoseLeadingBitIsOutOfTheTopLimb()
        {
            // All-zero fraction: the value is 0.
            var (hi, lo) = Float128<TAccelerator>.FractionToDD(UInt256.Zero, UInt256.Zero);
            Assert.True(Float128<TAccelerator>.IsZero(hi));
            Assert.True(Float128<TAccelerator>.IsZero(lo));

            // Leading bit in the low limb, below bit 112: the window clamps to bit 0, one limb.
            (hi, lo) = Float128<TAccelerator>.FractionToDD(UInt256.Zero, UInt256.One);
            Assert.Equal(Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, -512), hi);
            Assert.True(Float128<TAccelerator>.IsZero(lo));

            // Leading bit in the low limb, above bit 112 but below 225: the second window is 0.
            (hi, lo) = Float128<TAccelerator>.FractionToDD(UInt256.Zero, UInt256.One << 200);
            Assert.Equal(Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, -312), hi);
            Assert.True(Float128<TAccelerator>.IsZero(lo));

            // Leading bit in the low limb, above 225: both windows are active.
            (hi, lo) = Float128<TAccelerator>.FractionToDD(UInt256.Zero, UInt256.One << 250);
            Assert.Equal(Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, -262), hi);
            Assert.True(Float128<TAccelerator>.IsZero(lo));
        }

        // The Payne-Hanek reduction path (|x| >= pi / 4) at the extreme of the binary128 range. These are property
        // checks that need no reference value: the results must stay finite and bounded, preserve the odd/even
        // symmetry exactly, and satisfy the Pythagorean identity. Sweeping the exponent exercises the reduction
        // across the whole table, up to the largest finite value.

        [Theory]
        [InlineData(112)]
        [InlineData(200)]
        [InlineData(500)]
        [InlineData(1000)]
        [InlineData(2000)]
        [InlineData(5000)]
        [InlineData(10000)]
        [InlineData(16383)]
        public void RadialFunctionsOfLargePowersOfTwoStayFiniteAndBounded(int exponent)
        {
            Float128<TAccelerator> x = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, exponent);
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(x);
            Float128<TAccelerator> tan = Float128<TAccelerator>.Tan(x);

            Assert.True(Float128<TAccelerator>.IsFinite(sin));
            Assert.True(Float128<TAccelerator>.IsFinite(cos));
            Assert.True(Float128<TAccelerator>.IsFinite(tan));
            Assert.True(Float128<TAccelerator>.Abs(sin) <= Float128<TAccelerator>.One);
            Assert.True(Float128<TAccelerator>.Abs(cos) <= Float128<TAccelerator>.One);
        }

        [Theory]
        [InlineData(112)]
        [InlineData(500)]
        [InlineData(2000)]
        [InlineData(10000)]
        [InlineData(16383)]
        public void RadialFunctionsOfLargeArgumentsPreserveSymmetry(int exponent)
        {
            Float128<TAccelerator> x = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, exponent);
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(x);
            (Float128<TAccelerator> sinNeg, Float128<TAccelerator> cosNeg) = Float128<TAccelerator>.SinCos(-x);
            Float128<TAccelerator> tan = Float128<TAccelerator>.Tan(x);
            Float128<TAccelerator> tanNeg = Float128<TAccelerator>.Tan(-x);

            // sin is odd, cos is even, tan is odd; the reduction handles the sign exactly, so these hold bit for bit
            Assert.Equal(-sin, sinNeg);
            Assert.Equal(cos, cosNeg);
            Assert.Equal(-tan, tanNeg);
        }

        [Theory]
        [InlineData(112)]
        [InlineData(500)]
        [InlineData(2000)]
        [InlineData(10000)]
        [InlineData(16383)]
        public void SinSquaredPlusCosSquaredIsOneForLargeArguments(int exponent)
        {
            Float128<TAccelerator> x = Float128<TAccelerator>.ScaleB(Float128<TAccelerator>.One, exponent);
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(x);
            Float128<TAccelerator> sum = sin * sin + cos * cos;

            // sin^2 + cos^2 = 1. The two squarings and the add each round once, so the deviation from 1 is a
            // handful of ulps of 1 (about 2^-110); 1E-30 is orders wider. Deliberately does not assume sin and cos
            // are each within 1 ulp of the true value: that would be an accuracy claim, and this test compares the
            // two engines' identities, not either against a reference.
            AssertX.RelativelyEqual(Float128<TAccelerator>.One, sum, Float128<TAccelerator>.Parse("1E-30"));
        }

        [Theory]
        [InlineData("1E+300")]
        [InlineData("-1E+300")]
        public void RadialFunctionsOf1E300StayFiniteAndBounded(string text)
        {
            // 1E+300 is the canonical large argument: 0.5.2 returned +0 for Sin, 0.6.0 returned library NaN.
            // Now the Payne-Hanek reduction yields a finite value in [-1, 1].
            Float128<TAccelerator> x = Float128<TAccelerator>.Parse(text);
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(x);
            Float128<TAccelerator> tan = Float128<TAccelerator>.Tan(x);

            Assert.True(Float128<TAccelerator>.IsFinite(sin));
            Assert.True(Float128<TAccelerator>.IsFinite(cos));
            Assert.True(Float128<TAccelerator>.IsFinite(tan));
            Assert.True(Float128<TAccelerator>.Abs(sin) <= Float128<TAccelerator>.One);
            Assert.True(Float128<TAccelerator>.Abs(cos) <= Float128<TAccelerator>.One);
        }

        [Fact]
        public void RadialFunctionsOfLargestFiniteStayFiniteAndBounded()
        {
            Float128<TAccelerator> x = RawStorage<TAccelerator>.LargestFinite();
            (Float128<TAccelerator> sin, Float128<TAccelerator> cos) = Float128<TAccelerator>.SinCos(x);
            Float128<TAccelerator> tan = Float128<TAccelerator>.Tan(x);

            Assert.True(Float128<TAccelerator>.IsFinite(sin));
            Assert.True(Float128<TAccelerator>.IsFinite(cos));
            Assert.True(Float128<TAccelerator>.IsFinite(tan));
            Assert.True(Float128<TAccelerator>.Abs(sin) <= Float128<TAccelerator>.One);
            Assert.True(Float128<TAccelerator>.Abs(cos) <= Float128<TAccelerator>.One);
        }

        [Theory]
        [InlineData("1E+300")]
        [InlineData("-1E+300")]
        public void PiVariantsOf1E300StayFiniteAndBounded(string text)
        {
            // 1E+300 is far beyond the 0.6.0 guard; the exact reduction modulo 2 keeps the result in [-1, 1].
            Float128<TAccelerator> x = Float128<TAccelerator>.Parse(text);
            (Float128<TAccelerator> sinPi, Float128<TAccelerator> cosPi) = Float128<TAccelerator>.SinCosPi(x);
            Float128<TAccelerator> tanPi = Float128<TAccelerator>.TanPi(x);

            Assert.True(Float128<TAccelerator>.IsFinite(sinPi));
            Assert.True(Float128<TAccelerator>.IsFinite(cosPi));
            Assert.True(Float128<TAccelerator>.IsFinite(tanPi));
            Assert.True(Float128<TAccelerator>.Abs(sinPi) <= Float128<TAccelerator>.One);
            Assert.True(Float128<TAccelerator>.Abs(cosPi) <= Float128<TAccelerator>.One);
        }
    }

    public class TrigonometryTests_DefaultAccelerator :
        TrigonometryTests<DefaultAccelerator>
    {
        public TrigonometryTests_DefaultAccelerator(ITestOutputHelper outputHelper) : base(outputHelper)
        {
        }
    }

    public class TrigonometryTests_SoftwareAccelerator :
        TrigonometryTests<SoftwareAccelerator>
    {
        public TrigonometryTests_SoftwareAccelerator(ITestOutputHelper outputHelper) : base(outputHelper)
        {
        }
    }
}