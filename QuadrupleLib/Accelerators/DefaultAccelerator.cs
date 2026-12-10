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

public sealed class DefaultAccelerator :
    BaseAccelerator<DefaultAccelerator>,
    IAccelerator<DefaultAccelerator>
{
    // The accelerator is used only through its static members, so the private constructor is never called.
    [ExcludeFromCodeCoverage]
    private DefaultAccelerator() { }

    static ulong IAccelerator<DefaultAccelerator>.BigMul(ulong a, ulong b, out ulong low)
    {
        return Math.BigMul(a, b, out low);
    }

    static (UInt256 Quotient, UInt128 Remainder) IAccelerator<DefaultAccelerator>.DivRem(UInt256 a, UInt128 b)
    {
        return (Divide(a, b, out UInt128 r), r);
    }

    // 1/k!, for k = 0 .. 2 * TRIG_SERIES_TERMS - 1, built on first use. DDExpSmall also reads index EXP_SERIES_TERMS,
    // so 2 * TRIG_SERIES_TERMS must stay greater than EXP_SERIES_TERMS.
    private static readonly Lazy<(Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo)[]> _inverseFactorials =
        new Lazy<(Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo)[]>(BuildInverseFactorials);

    private static (Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo)[] InverseFactorials => _inverseFactorials.Value;

    private static (Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo)[] BuildInverseFactorials()
    {
        (Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo)[] table = new (Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo)[2 * TRIG_SERIES_TERMS];
        table[0] = (Float128<DefaultAccelerator>.One, Float128<DefaultAccelerator>.Zero);
        for (int n = 1; n < table.Length; n++)
        {
            table[n] = Float128<DefaultAccelerator>.DDDiv(table[n - 1], (n, Float128<DefaultAccelerator>.Zero));
        }
        return table;
    }

    static (Float128<DefaultAccelerator> Hi, Float128<DefaultAccelerator> Lo) IAccelerator<DefaultAccelerator>.GetInverseFactorial(int n)
    {
        if (n is < 0 or >= TRIG_SERIES_TERMS * 2) 
        {
            throw new ArgumentOutOfRangeException(nameof(n));
        }

        return InverseFactorials[n];
    }


    // 1/(2n+1) for n = 0 .. ODD_SERIES_TERMS, built on first use
    private static readonly Lazy<Float128<DefaultAccelerator>[]> _oddReciprocals =
        new Lazy<Float128<DefaultAccelerator>[]>(BuildOddReciprocals);

    private static Float128<DefaultAccelerator>[] OddReciprocals => _oddReciprocals.Value;

    private static Float128<DefaultAccelerator>[] BuildOddReciprocals()
    {
        Float128<DefaultAccelerator>[] table = new Float128<DefaultAccelerator>[ODD_SERIES_TERMS + 1];
        for (int n = 0; n <= ODD_SERIES_TERMS; n++)
        {
            table[n] = Float128<DefaultAccelerator>.One / (2 * n + 1);
        }
        return table;
    }

    static Float128<DefaultAccelerator> IAccelerator<DefaultAccelerator>.GetOddReciprocal(int n)
    {
        if (n is < 0 or >= ODD_SERIES_TERMS + 1)
        {
            throw new ArgumentOutOfRangeException(nameof(n));
        }

        return OddReciprocals[n];
    }

    private static readonly Lazy<Float128<DefaultAccelerator>[]> _pow10Table =
        new Lazy<Float128<DefaultAccelerator>[]>(BuildPow10Table);

    private static Float128<DefaultAccelerator>[] Pow10Table => _pow10Table.Value;

    private static Float128<DefaultAccelerator>[] BuildPow10Table()
    {
        Float128<DefaultAccelerator>[] table = new Float128<DefaultAccelerator>[POW10_TABLE_LEN];
        table[0] = Float128<DefaultAccelerator>.One;
        for (int n = 1; n < POW10_TABLE_LEN; n++)
        {
            table[n] = table[n - 1] * 10;
        }
        return table;
    }

    static Float128<DefaultAccelerator> IAccelerator<DefaultAccelerator>.GetPow10(int n)
    {
        if (n is < 0 or >= POW10_TABLE_LEN)
        {
            throw new ArgumentOutOfRangeException(nameof(n));
        }

        return Pow10Table[n];
    }

    // The CPU path keeps the constant table, avoiding the on-the-fly generation
    // cost for large arguments. Its window start is tighter than the historical
    // one, so a negligible fraction of results move; ReduceHalfPiTable bounds it.
    static bool IAccelerator<DefaultAccelerator>.UsesOnTheFlyReduction()
    {
        return false;
    }

    // Unreachable in production: UsesOnTheFlyReduction is false, so the dispatch
    // always takes the table path above, and the library never invokes this member.
    static TwoOverPiSlice IAccelerator<DefaultAccelerator>.GetTwoOverPiSlice(int e)
    {
        // Table word (first + i) is the delta-aligned slice word i (see
        // TwoOverPiGenerator); the low bits may differ from the generated
        // slice by a few bits of unreliably-carried remainder, which the
        // reduction never consumes.
        int first = (16895 - e) / 64;
        TwoOverPiSlice slice = default;
        for (int i = 0; i < 11; i++)
        {
            slice[i] = first + i < TwoOverPi.Words.Length ? TwoOverPi.Words[first + i] : 0UL;
        }
        return slice;
    }
}
