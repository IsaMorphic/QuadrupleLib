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

public interface IAccelerator<TAccelerator>
    where TAccelerator : IAccelerator<TAccelerator>
{
    static abstract ulong BigMul(ulong a, ulong b, out ulong low);

    static abstract (UInt256 Quotient, UInt128 Remainder) DivRem(UInt256 a, UInt128 b);

    static abstract (Float128<TAccelerator> Hi, Float128<TAccelerator> Lo) GetInverseFactorial(int n);

    static abstract Float128<TAccelerator> GetOddReciprocal(int n);

    static abstract Float128<TAccelerator> GetPow10(int n);

    /// <summary>
    /// Whether the trigonometric reduction derives the 2 / pi constant on the
    /// fly instead of reading it from the constant table. Suited to
    /// accelerators whose kernels cannot hold a static array (e.g. ILGPU); the
    /// CPU accelerator declines it to keep the table path.
    /// </summary>
    static abstract bool UsesOnTheFlyReduction();

    /// <summary>
    /// The 11-word 2 / pi slice for exponent <paramref name="e"/> (consumed by
    /// the on-the-fly reduction; see <c>TwoOverPiGenerator</c>). The domain is
    /// <c>0 &lt;= e &lt;= 16383</c>; the dispatch only passes <c>e &gt;= 383</c>.
    /// Enforcement varies by implementation: the generator rejects an out-of-domain
    /// exponent with <see cref="ArgumentOutOfRangeException"/>, while a table-window
    /// read substitutes zero for limbs past the end of the table.
    /// </summary>
    static abstract TwoOverPiSlice GetTwoOverPiSlice(int e);
}
