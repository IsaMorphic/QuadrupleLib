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
using QuadrupleLib;
using QuadrupleLib.Accelerators;
using QuadrupleLib.Utilities;
using Xunit;

namespace QuadrupleLib.Tests.Utilities;

/// <summary>
/// Differential tests for the on-the-fly 2 / pi slice generator (issue #215, Q4): the
/// constant table is ground truth at every tail depth, so the generated slice must
/// reproduce the table's delta-aligned window bit-for-bit in the reliable output zone
/// (bits 288 and up; the reduction never consumes the lower bits). Sampled, not swept,
/// to respect the CI budget.
/// </summary>
public class TwoOverPiGeneratorTests
{
    // The full 17,408-bit table integer, T = floor((2/pi) * 2^17408).
    private static BigInteger TableInteger()
    {
        BigInteger t = 0;
        for (int i = TwoOverPi.Words.Length - 1; i >= 0; i--) t = (t << 64) | TwoOverPi.Words[i];
        return t;
    }

    private static BigInteger SliceToBig(TwoOverPiSlice s)
    {
        BigInteger v = 0;
        for (int i = 10; i >= 0; i--) v = (v << 64) | s[i];
        return v;
    }

    // The raw 11-word table window the CPU path reads for exponent e (zero-padded past
    // the end of the table); the same read DefaultAccelerator.GetTwoOverPiSlice performs.
    private static TwoOverPiSlice TableSlice(int e)
    {
        int first = (16895 - e) / 64;
        TwoOverPiSlice slice = default;
        for (int i = 0; i < 11; i++)
        {
            slice[i] = first + i < TwoOverPi.Words.Length ? TwoOverPi.Words[first + i] : 0UL;
        }
        return slice;
    }

    // The reliable output zone of the 704-bit slice: bits 288 and up must match the table.
    private static readonly BigInteger ReliableZoneMask = (BigInteger.One << 704) - (BigInteger.One << 288);

    private static void AssertMatchesTableReliableZone(int e)
    {
        TwoOverPiSlice gen = TwoOverPiGenerator.GenerateSlice(e);
        TwoOverPiSlice tbl = TableSlice(e);
        BigInteger xor = SliceToBig(gen) ^ SliceToBig(tbl);
        Assert.True((xor & ReliableZoneMask) == 0,
            $"e = {e}: generated slice differs from the table in the reliable zone (top differing bit {((int)xor.GetBitLength()) - 1})");
        Assert.Equal(tbl[10], gen[10]);   // the top word is deep inside the reliable zone
    }

    // Geometric exponent sweep across the on-the-fly range, plus the dispatch boundary
    // and the top of the finite exponent range.
    public static IEnumerable<object[]> ExponentSweep()
    {
        var seen = new HashSet<int>();
        for (int e = 383; e <= 392; e++)
        {
            if (seen.Add(e)) yield return new object[] { e };
        }
        for (int i = 0; ; i++)
        {
            int e = (int)(383 * System.Math.Pow(2, i / 16.0));
            if (e > 16383) break;
            if (seen.Add(e)) yield return new object[] { e };
        }
        for (int e = 16380; e <= 16383; e++)
        {
            if (seen.Add(e)) yield return new object[] { e };
        }
    }

    [Theory]
    [MemberData(nameof(ExponentSweep))]
    public void GenerateSlice_MatchesTableInReliableZone(int e)
    {
        AssertMatchesTableReliableZone(e);
    }

    // Below the dispatch threshold the generator is never called in production, but its
    // documented domain is 0 <= e <= 16383; lock the whole domain against the table.
    // The table-derived window is the low 704 bits of (2/pi) * 2^(e + 514), delta-aligned
    // exactly as the generator does (and truncated to 704 bits, mirroring the 11-word slice).
    public static IEnumerable<object[]> SmallExponents()
    {
        yield return new object[] { 0 };
        yield return new object[] { 1 };
        yield return new object[] { 100 };
        yield return new object[] { 113 };
        yield return new object[] { 189 };
        yield return new object[] { 190 };
        yield return new object[] { 300 };
        yield return new object[] { 382 };
    }

    [Theory]
    [MemberData(nameof(SmallExponents))]
    public void GenerateSlice_SmallExponents_MatchTableDerivedWindow(int e)
    {
        TwoOverPiSlice gen = TwoOverPiGenerator.GenerateSlice(e);
        int delta = 1 - ((16895 - e) & 63);
        BigInteger mask = (BigInteger.One << 704) - 1;
        BigInteger refv = (TableInteger() >> (16894 - e)) & mask;
        if (delta >= 0) refv >>= delta;
        else refv = (refv << -delta) & mask;
        BigInteger xor = SliceToBig(gen) ^ refv;
        Assert.True((xor & ReliableZoneMask) == 0,
            $"e = {e}: generated slice differs from the table-derived window in the reliable zone (top differing bit {((int)xor.GetBitLength()) - 1})");
    }

    [Theory]
    [InlineData(383)]
    [InlineData(1000)]
    [InlineData(16383)]
    public void GenerateSlice_IsDeterministic(int e)
    {
        TwoOverPiSlice a = TwoOverPiGenerator.GenerateSlice(e);
        TwoOverPiSlice b = TwoOverPiGenerator.GenerateSlice(e);
        for (int i = 0; i < 11; i++)
        {
            Assert.Equal(a[i], b[i]);
        }
    }

    // White-box: the table read's zero-padding branch (words past the end of the table)
    // and its word alignment, exercised through the accelerator's slice member.
    private static TwoOverPiSlice GetSliceViaAccelerator(int e)
    {
        return SliceReader.Read<DefaultAccelerator>(e);
    }

    private static class SliceReader
    {
        public static TwoOverPiSlice Read<TAccelerator>(int e)
            where TAccelerator : IAccelerator<TAccelerator>
        {
            return TAccelerator.GetTwoOverPiSlice(e);
        }
    }

    [Theory]
    [InlineData(0)]     // first = 263: the last two words fall past the end of the table
    [InlineData(127)]   // first = 262: the top word falls past the end of the table
    [InlineData(128)]   // first = 261: the first padding-free read
    [InlineData(16383)] // first = 8: deep inside the table
    public void GetTwoOverPiSlice_ReadsAlignedWindowWithZeroPadding(int e)
    {
        TwoOverPiSlice slice = GetSliceViaAccelerator(e);
        int first = (16895 - e) / 64;
        for (int i = 0; i < 11; i++)
        {
            ulong expected = first + i < TwoOverPi.Words.Length ? TwoOverPi.Words[first + i] : 0UL;
            Assert.Equal(expected, slice[i]);
        }
    }
}
