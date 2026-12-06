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

using System.Diagnostics.CodeAnalysis;
using QuadrupleLib.Utilities;

namespace QuadrupleLib.Accelerators;

/// <summary>
/// Reference accelerator for the on-the-fly (table-free) trigonometric reduction. The test
/// suite uses it to exercise that engine end to end; it is not the default accelerator
/// (<see cref="DefaultAccelerator"/> is the CPU default and keeps the table path). Its
/// radian functions take the table-free route the tests target: it implements
/// <c>IAccelerator&lt;T&gt;.UsesOnTheFlyReduction</c> as true and draws its slices
/// from the generator.
/// </summary>
public sealed class SoftwareAccelerator :
    BaseAccelerator<SoftwareAccelerator>,
    IAccelerator<SoftwareAccelerator>
{
    // The accelerator is used only through its static members, so the private constructor is never called.
    [ExcludeFromCodeCoverage]
    private SoftwareAccelerator() { }

    static ulong IAccelerator<SoftwareAccelerator>.BigMul(ulong a, ulong b, out ulong low)
    {
        BigMul128 prod = BigMul128.Multiply(a, b);
        (low, ulong high) = (
            prod._0 | ((ulong)prod._1 << 32),
            prod._2 | ((ulong)prod._3 << 32)
            );
        return high;
    }

    static (UInt256 Quotient, UInt128 Remainder) IAccelerator<SoftwareAccelerator>.DivRem(UInt256 a, UInt128 b)
    {
        return (Divide(a, b, out UInt128 r), r);
    }

    static (Float128<SoftwareAccelerator> Hi, Float128<SoftwareAccelerator> Lo) IAccelerator<SoftwareAccelerator>.GetInverseFactorial(int n)
    {
        var x = (Float128<SoftwareAccelerator>.One, Float128<SoftwareAccelerator>.Zero);
        for (int m = 1; m <= n; m++)
        {
            x = Float128<SoftwareAccelerator>.DDDiv(x, (m, Float128<SoftwareAccelerator>.Zero));
        }
        return x;
    }

    static Float128<SoftwareAccelerator> IAccelerator<SoftwareAccelerator>.GetOddReciprocal(int n)
    {
        return Float128<SoftwareAccelerator>.One / (2 * n + 1);
    }

    static Float128<SoftwareAccelerator> IAccelerator<SoftwareAccelerator>.GetPow10(int n)
    {
        return Float128<SoftwareAccelerator>.Pow(10, n);
    }

    // The software accelerator is the reference for the on-the-fly engine: it derives
    // the 2/pi constant from the generator rather than reading a baked-in table.
    static bool IAccelerator<SoftwareAccelerator>.UsesOnTheFlyReduction()
    {
        return true;
    }

    static TwoOverPiSlice IAccelerator<SoftwareAccelerator>.GetTwoOverPiSlice(int e)
    {
        return TwoOverPiGenerator.GenerateSlice(e);
    }
}
