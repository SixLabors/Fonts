// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Diagnostics.CodeAnalysis;

namespace SixLabors.Fonts.Tables.AdvancedTypographic.GPos;

/// <summary>
/// A pair adjustment positioning subtable (PairPos) is used to adjust the placement or advances of two glyphs in relation to one another —
/// for instance, to specify kerning data for pairs of glyphs. Compared to a typical kerning table, however,
/// a PairPos subtable offers more flexibility and precise control over glyph positioning.
/// The PairPos subtable can adjust each glyph in a pair independently in both the X and Y directions,
/// and it can explicitly describe the particular type of adjustment applied to each glyph.
/// PairPos subtables can be either of two formats: one that identifies glyphs individually by index(Format 1), and one that identifies glyphs by class (Format 2).
/// <see href="https://docs.microsoft.com/en-us/typography/opentype/spec/gpos#lookup-type-2-pair-adjustment-positioning-subtable"/>
/// </summary>
internal static class LookupType2SubTable
{
    /// <summary>
    /// Loads the pair adjustment positioning subtable from the specified reader.
    /// </summary>
    /// <param name="reader">The big endian binary reader.</param>
    /// <param name="offset">The offset to the beginning of the subtable.</param>
    /// <param name="lookupFlags">The lookup qualifiers.</param>
    /// <param name="markFilteringSet">The mark filtering set index.</param>
    /// <returns>The loaded <see cref="LookupSubTable"/>.</returns>
    public static LookupSubTable Load(BigEndianBinaryReader reader, long offset, LookupFlags lookupFlags, ushort markFilteringSet)
    {
        reader.Seek(offset, SeekOrigin.Begin);
        ushort posFormat = reader.ReadUInt16();

        return posFormat switch
        {
            1 => LookupType2Format1SubTable.Load(reader, offset, lookupFlags, markFilteringSet),
            2 => LookupType2Format2SubTable.Load(reader, offset, lookupFlags, markFilteringSet),
            _ => new NotImplementedSubTable(),
        };
    }

    /// <summary>
    /// Pair Adjustment Positioning Format 1: adjustments for glyph pairs identified individually by glyph index.
    /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/gpos#pair-adjustment-positioning-format-1-adjustments-for-glyph-pairs"/>
    /// </summary>
    internal sealed class LookupType2Format1SubTable : LookupSubTable
    {
        private readonly CoverageTable coverageTable;
        private readonly PairSetTable[] pairSets;
        private readonly ValueFormat valueFormat2;

        /// <summary>
        /// Initializes a new instance of the <see cref="LookupType2Format1SubTable"/> class.
        /// </summary>
        /// <param name="coverageTable">The coverage table.</param>
        /// <param name="pairSets">The array of pair set tables.</param>
        /// <param name="valueFormat2">The value format of the second glyph's record.</param>
        /// <param name="lookupFlags">The lookup qualifiers.</param>
        /// <param name="markFilteringSet">The mark filtering set index.</param>
        public LookupType2Format1SubTable(
            CoverageTable coverageTable,
            PairSetTable[] pairSets,
            ValueFormat valueFormat2,
            LookupFlags lookupFlags,
            ushort markFilteringSet)
            : base(lookupFlags, markFilteringSet)
        {
            this.coverageTable = coverageTable;
            this.pairSets = pairSets;
            this.valueFormat2 = valueFormat2;
        }

        /// <summary>
        /// Loads the Format 1 pair adjustment positioning subtable.
        /// </summary>
        /// <param name="reader">The big endian binary reader.</param>
        /// <param name="offset">The offset to the beginning of the subtable.</param>
        /// <param name="lookupFlags">The lookup qualifiers.</param>
        /// <param name="markFilteringSet">The mark filtering set index.</param>
        /// <returns>The loaded <see cref="LookupType2Format1SubTable"/>.</returns>
        public static LookupType2Format1SubTable Load(BigEndianBinaryReader reader, long offset, LookupFlags lookupFlags, ushort markFilteringSet)
        {
            // Pair Adjustment Positioning Subtable format 1.
            // +-------------+------------------------------+------------------------------------------------+
            // | Type        |  Name                        | Description                                    |
            // +=============+==============================+================================================+
            // | uint16      | posFormat                    | Format identifier: format = 1                  |
            // +-------------+------------------------------+------------------------------------------------+
            // | Offset16    | coverageOffset               | Offset to Coverage table, from beginning of    |
            // |             |                              | PairPos subtable.                              |
            // +-------------+------------------------------+------------------------------------------------+
            // | uint16      | valueFormat1                 | Defines the types of data in valueRecord1 —    |
            // |             |                              | for the first glyph in the pair (may be zero). |
            // +-------------+------------------------------+------------------------------------------------+
            // | uint16      | valueFormat2                 | Defines the types of data in valueRecord2 —    |
            // |             |                              | for the second glyph in the pair (may be zero).|
            // +-------------+------------------------------+------------------------------------------------+
            // | uint16      | pairSetCount                 | Number of PairSet tables                       |
            // +-------------+------------------------------+------------------------------------------------+
            // | Offset16    | pairSetOffsets[pairSetCount] | Array of offsets to PairSet tables.            |
            // |             |                              | Offsets are from beginning of PairPos subtable,|
            // |             |                              | ordered by Coverage Index.                     |
            // +-------------+------------------------------+------------------------------------------------+
            ushort coverageOffset = reader.ReadOffset16();
            ValueFormat valueFormat1 = reader.ReadUInt16<ValueFormat>();
            ValueFormat valueFormat2 = reader.ReadUInt16<ValueFormat>();
            ushort pairSetCount = reader.ReadUInt16();

            using Buffer<ushort> pairSetOffsetsBuffer = new(pairSetCount);
            Span<ushort> pairSetOffsets = pairSetOffsetsBuffer.GetSpan();
            reader.ReadUInt16Array(pairSetOffsets);

            PairSetTable[] pairSets = new PairSetTable[pairSetCount];
            for (int i = 0; i < pairSetCount; i++)
            {
                reader.Seek(offset + pairSetOffsets[i], SeekOrigin.Begin);
                long pairSetBase = offset + pairSetOffsets[i];
                pairSets[i] = PairSetTable.Load(reader, pairSetBase, valueFormat1, valueFormat2);
            }

            CoverageTable coverageTable = CoverageTable.Load(reader, offset + coverageOffset);

            return new LookupType2Format1SubTable(coverageTable, pairSets, valueFormat2, lookupFlags, markFilteringSet);
        }

        /// <inheritdoc/>
        public override void CollectDigest(ref GlyphSetDigest digest) => this.coverageTable.CollectDigest(ref digest);

        /// <inheritdoc/>
        public override bool TryUpdatePosition(
            FontMetrics fontMetrics,
            GPosTable table,
            ShapingBuffer buffer,
            Tag feature,
            int index,
            int count)
        {
            if (count <= 1)
            {
                return false;
            }

            ushort glyphId = buffer[index].GlyphId;
            if (glyphId == 0)
            {
                return false;
            }

            int coverage = this.coverageTable.CoverageIndexOf(glyphId);
            if (coverage > -1 && coverage < this.pairSets.Length)
            {
                PairSetTable pairSet = this.pairSets[coverage];
                SkippingGlyphIterator iterator = new(fontMetrics, buffer, index, this.LookupFlags, this.MarkFilteringSet);
                iterator.SetMatchContext(uint.MaxValue, false);

                // Lookup flags and positioning transparency determine the second
                // member of the pair; ignored glyphs may remain between both members.
                int secondIndex = iterator.Next();
                if (secondIndex >= index + count)
                {
                    return false;
                }

                ushort glyphId2 = buffer[secondIndex].GlyphId;
                if (glyphId2 == 0)
                {
                    return false;
                }

                if (pairSet.TryGetPairValueRecord(glyphId2, out PairValueRecord pairValueRecord))
                {
                    ValueRecord record1 = pairValueRecord.ValueRecord1;
                    AdvancedTypographicUtils.ApplyPosition(fontMetrics, buffer, index, record1, feature);

                    ValueRecord record2 = pairValueRecord.ValueRecord2;
                    AdvancedTypographicUtils.ApplyPosition(fontMetrics, buffer, secondIndex, record2, feature);

                    // With no second value record the second glyph is the next
                    // glyph a lookup is performed for; with one, the pair is
                    // closed and the walk resumes after it.
                    buffer.MoveTo(this.valueFormat2 == 0 ? secondIndex : secondIndex + 1);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Represents a PairSet table containing an array of PairValueRecords, ordered by the glyph ID of the second glyph.
        /// </summary>
        internal sealed class PairSetTable
        {
            private readonly PairValueRecord[] pairValueRecords;

            /// <summary>
            /// Initializes a new instance of the <see cref="PairSetTable"/> class.
            /// </summary>
            /// <param name="pairValueRecords">The array of pair value records.</param>
            private PairSetTable(PairValueRecord[] pairValueRecords)
                => this.pairValueRecords = pairValueRecords;

            /// <summary>
            /// Loads the pair set table from the specified reader.
            /// </summary>
            /// <param name="reader">The big endian binary reader.</param>
            /// <param name="offset">The offset to the beginning of the pair set table.</param>
            /// <param name="valueFormat1">The value format for the first glyph.</param>
            /// <param name="valueFormat2">The value format for the second glyph.</param>
            /// <returns>The loaded <see cref="PairSetTable"/>.</returns>
            public static PairSetTable Load(BigEndianBinaryReader reader, long offset, ValueFormat valueFormat1, ValueFormat valueFormat2)
            {
                // +-----------------+----------------------------------+---------------------------------------+
                // | Type            | Name                             | Description                           |
                // +=================+==================================+=======================================+
                // | uint16          | pairValueCount                   | Number of PairValueRecords            |
                // +-----------------+----------------------------------+---------------------------------------+
                // | PairValueRecord | pairValueRecords[pairValueCount] | Array of PairValueRecords, ordered by |
                // |                 |                                  | glyph ID of the second glyph.         |
                // +-----------------+----------------------------------+---------------------------------------+
                reader.Seek(offset, SeekOrigin.Begin);
                ushort pairValueCount = reader.ReadUInt16();
                PairValueRecord[] pairValueRecords = new PairValueRecord[pairValueCount];
                for (int i = 0; i < pairValueRecords.Length; i++)
                {
                    pairValueRecords[i] = new PairValueRecord(reader, valueFormat1, valueFormat2, offset);
                }

                return new PairSetTable(pairValueRecords);
            }

            /// <summary>
            /// Tries to find a <see cref="PairValueRecord"/> for the specified second glyph ID using binary search.
            /// </summary>
            /// <param name="glyphId">The glyph ID of the second glyph in the pair.</param>
            /// <param name="pairValueRecord">When this method returns, contains the matching pair value record if found.</param>
            /// <returns><see langword="true"/> if a matching record was found; otherwise, <see langword="false"/>.</returns>
            public bool TryGetPairValueRecord(ushort glyphId, [NotNullWhen(true)] out PairValueRecord pairValueRecord)
            {
                // Records are ordered by SecondGlyph, so use binary search.
                PairValueRecord[] records = this.pairValueRecords;
                int lo = 0;
                int hi = records.Length - 1;
                while (lo <= hi)
                {
                    int mid = (int)(((uint)lo + (uint)hi) >> 1);
                    ushort midGlyph = records[mid].SecondGlyph;
                    if (glyphId < midGlyph)
                    {
                        hi = mid - 1;
                    }
                    else if (glyphId > midGlyph)
                    {
                        lo = mid + 1;
                    }
                    else
                    {
                        pairValueRecord = records[mid];
                        return true;
                    }
                }

                pairValueRecord = default;
                return false;
            }
        }
    }

    /// <summary>
    /// Pair Adjustment Positioning Format 2: adjustments for glyph pairs identified by glyph class.
    /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/gpos#pair-adjustment-positioning-format-2-class-pair-adjustment"/>
    /// </summary>
    internal sealed class LookupType2Format2SubTable : LookupSubTable
    {
        private readonly CoverageTable coverageTable;
        private readonly Class1Record[] class1Records;
        private readonly ClassDefinitionTable classDefinitionTable1;
        private readonly ClassDefinitionTable classDefinitionTable2;
        private readonly ValueFormat valueFormat2;

        /// <summary>
        /// Initializes a new instance of the <see cref="LookupType2Format2SubTable"/> class.
        /// </summary>
        /// <param name="coverageTable">The coverage table.</param>
        /// <param name="class1Records">The array of Class1 records.</param>
        /// <param name="classDefinitionTable1">The class definition table for the first glyph.</param>
        /// <param name="classDefinitionTable2">The class definition table for the second glyph.</param>
        /// <param name="valueFormat2">The value format of the second glyph's record.</param>
        /// <param name="lookupFlags">The lookup qualifiers.</param>
        /// <param name="markFilteringSet">The mark filtering set index.</param>
        public LookupType2Format2SubTable(
            CoverageTable coverageTable,
            Class1Record[] class1Records,
            ClassDefinitionTable classDefinitionTable1,
            ClassDefinitionTable classDefinitionTable2,
            ValueFormat valueFormat2,
            LookupFlags lookupFlags,
            ushort markFilteringSet)
            : base(lookupFlags, markFilteringSet)
        {
            this.coverageTable = coverageTable;
            this.class1Records = class1Records;
            this.classDefinitionTable1 = classDefinitionTable1;
            this.classDefinitionTable2 = classDefinitionTable2;
            this.valueFormat2 = valueFormat2;
        }

        /// <summary>
        /// Loads the Format 2 pair adjustment positioning subtable.
        /// </summary>
        /// <param name="reader">The big endian binary reader.</param>
        /// <param name="offset">The offset to the beginning of the subtable.</param>
        /// <param name="lookupFlags">The lookup qualifiers.</param>
        /// <param name="markFilteringSet">The mark filtering set index.</param>
        /// <returns>The loaded <see cref="LookupType2Format2SubTable"/>.</returns>
        public static LookupType2Format2SubTable Load(BigEndianBinaryReader reader, long offset, LookupFlags lookupFlags, ushort markFilteringSet)
        {
            // Pair Adjustment Positioning Subtable format 2.
            // +-------------+------------------------------+------------------------------------------------+
            // | Type        |  Name                        | Description                                    |
            // +=============+==============================+================================================+
            // | uint16      | posFormat                    | Format identifier: format = 2                  |
            // +-------------+------------------------------+------------------------------------------------+
            // | Offset16    | coverageOffset               | Offset to Coverage table, from beginning of    |
            // |             |                              | PairPos subtable.                              |
            // +-------------+------------------------------+------------------------------------------------+
            // | uint16      | valueFormat1                 | Defines the types of data in valueRecord1 —    |
            // |             |                              | for the first glyph in the pair (may be zero). |
            // +-------------+------------------------------+------------------------------------------------+
            // | uint16      | valueFormat2                 | Defines the types of data in valueRecord2 —    |
            // |             |                              | for the second glyph in the pair (may be zero).|
            // +-------------+------------------------------+------------------------------------------------+
            // | Offset16    | classDef1Offset              | Offset to ClassDef table, from beginning of    |
            // |             |                              | PairPos subtable —                             |
            // |             |                              | for the first glyph of the pair.               |
            // +-------------+------------------------------+------------------------------------------------+
            // | Offset16    | classDef2Offset              | Offset to ClassDef table, from beginning of    |
            // |             |                              | PairPos subtable —                             |
            // |             |                              | for the second glyph of the pair. —            |
            // +-------------+------------------------------+------------------------------------------------+
            // | uint16      | class1Count                  | Number of classes in classDef1 table —         |
            // |             |                              | includes Class 0.                              |
            // +-------------+------------------------------+------------------------------------------------+
            // | uint16      | class2Count                  | Number of classes in classDef2 table —         |
            // |             |                              | includes Class 0.                              |
            // +-------------+------------------------------+------------------------------------------------+
            // | Class1Record| class1Records[class1Count]   | Array of Class1 records,                       |
            // |             |                              | ordered by classes in classDef1.               |
            // +-------------+------------------------------+------------------------------------------------+
            ushort coverageOffset = reader.ReadOffset16();
            ValueFormat valueFormat1 = reader.ReadUInt16<ValueFormat>();
            ValueFormat valueFormat2 = reader.ReadUInt16<ValueFormat>();
            ushort classDef1Offset = reader.ReadOffset16();
            ushort classDef2Offset = reader.ReadOffset16();
            ushort class1Count = reader.ReadUInt16();
            ushort class2Count = reader.ReadUInt16();

            Class1Record[] class1Records = new Class1Record[class1Count];
            for (int i = 0; i < class1Records.Length; i++)
            {
                class1Records[i] = Class1Record.Load(reader, class2Count, valueFormat1, valueFormat2, offset);
            }

            CoverageTable coverageTable = CoverageTable.Load(reader, offset + coverageOffset);
            ClassDefinitionTable classDefTable1 = ClassDefinitionTable.Load(reader, offset + classDef1Offset);
            ClassDefinitionTable classDefTable2 = ClassDefinitionTable.Load(reader, offset + classDef2Offset);

            return new LookupType2Format2SubTable(coverageTable, class1Records, classDefTable1, classDefTable2, valueFormat2, lookupFlags, markFilteringSet);
        }

        /// <inheritdoc/>
        public override void CollectDigest(ref GlyphSetDigest digest) => this.coverageTable.CollectDigest(ref digest);

        /// <inheritdoc/>
        public override bool TryUpdatePosition(
            FontMetrics fontMetrics,
            GPosTable table,
            ShapingBuffer buffer,
            Tag feature,
            int index,
            int count)
        {
            if (count <= 1)
            {
                return false;
            }

            ushort glyphId = buffer[index].GlyphId;
            if (glyphId == 0)
            {
                return false;
            }

            int coverage = this.coverageTable.CoverageIndexOf(glyphId);
            if (coverage > -1)
            {
                int classDef1 = this.classDefinitionTable1.ClassIndexOf(glyphId);
                SkippingGlyphIterator iterator = new(fontMetrics, buffer, index, this.LookupFlags, this.MarkFilteringSet);
                iterator.SetMatchContext(uint.MaxValue, false);

                // Class-pair matching observes the same lookup filtering as
                // individual-pair matching, including transparent intervening glyphs.
                int secondIndex = iterator.Next();
                if (secondIndex >= index + count)
                {
                    return false;
                }

                ushort glyphId2 = buffer[secondIndex].GlyphId;
                if (glyphId2 == 0)
                {
                    return false;
                }

                int classDef2 = this.classDefinitionTable2.ClassIndexOf(glyphId2);

                Class1Record class1Record = this.class1Records[classDef1];
                Class2Record class2Record = class1Record.Class2Records[classDef2];

                ValueRecord record1 = class2Record.ValueRecord1;
                AdvancedTypographicUtils.ApplyPosition(fontMetrics, buffer, index, record1, feature);

                ValueRecord record2 = class2Record.ValueRecord2;
                AdvancedTypographicUtils.ApplyPosition(fontMetrics, buffer, secondIndex, record2, feature);

                // With no second value record the second glyph is the next glyph
                // a lookup is performed for; with one, the pair is closed and the
                // walk resumes after it.
                buffer.MoveTo(this.valueFormat2 == 0 ? secondIndex : secondIndex + 1);
                return true;
            }

            return false;
        }
    }
}
