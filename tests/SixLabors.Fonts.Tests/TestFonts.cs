// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Collections.Concurrent;

namespace SixLabors.Fonts.Tests;

public static class TestFonts
{
    private static readonly ConcurrentDictionary<string, byte[]> FontDataCache = new();

    public static string TwemojiMozillaFile => GetFullPath("Twemoji Mozilla.ttf");

    public static string SegoeuiEmojiFile => GetFullPath("seguiemj-win11.ttf");

    public static string SegoeuiEmoji170File => GetFullPath("seguiemj-win11-1.70.ttf");

    public static string CarterOneFile => GetFullPath("Carter_One/CarterOne.ttf");

    // Subset of Noto Sans SC pinned to the TextBaselineTests browser comparison strings,
    // retaining the BASE table on both axes plus the vertical metrics and layout features.
    public static string NotoSansSCBaselineSubsetFile => GetFullPath("Noto_Sans_SC/NotoSansSC-BaselineSubset.ttf");

    // Language system selection fixture from the HarfBuzz test suite (MIT licensed,
    // test/shape/data/in-house/fonts/6991b13ce889466be6de3f66e891de2bc0f117ee.ttf,
    // exercised by language-tags.tests): 'J' shapes to a different glyph per selected
    // KOR/ZHS/ZHT/ZHH language system, and the font declares no default language system.
    public static string LanguageTagsFile => GetFullPath("HarfBuzz-LanguageTags.ttf");

    public static string WendyOneFile => GetFullPath("Wendy_One/WendyOne-Regular.ttf");

    // Font from: https://google-webfonts-helper.herokuapp.com/fonts/open-sans?subsets=cyrillic,cyrillic-ext,greek,greek-ext,hebrew,latin,latin-ext,vietnamese
    public static string OpenSansFile => GetFullPath("OpenSans-Regular.ttf");

    public static string OpenSansFileWoff1 => GetFullPath("OpenSans-Regular.woff");

    public static string OpenSansFileWoff2 => GetFullPath("OpenSans-Regular.woff2");

    public static string SimpleFontFile => GetFullPath("SixLaborsSampleAB.ttf");

    public static string SimpleFontFileWoff => GetFullPath("SixLaborsSampleAB.woff");

    public static string Woff1OversizedTableLength => GetFullPath("Issues/Woff1OversizedTableLength.woff");

    public static string Woff2OversizedCompressedSize => GetFullPath("Issues/Woff2OversizedCompressedSize.woff2");

    public static string Woff2DecompressionBomb => GetFullPath("Issues/Woff2DecompressionBomb.woff2");

    public static string Woff2OversizedContourCount => GetFullPath("Issues/Woff2OversizedContourCount.woff2");

    public static string ArabicFontFile => GetFullPath("Dubai-Regular.ttf");

    public static string Anchor2FontFile => GetFullPath("DejaVuSans.ttf");

    public static string SegeouiFontFile => GetFullPath("Segoeui.ttf");

    public static string TimesNewRomanFile => GetFullPath("TimesNewRoman.ttf");

    // FdSelect format 0: https://github.com/adobe-fonts/fdarray-test/
    public static string FDArrayTest257File => GetFullPath("FDArrayTest257.otf");

    /// <summary>
    /// Gets a gsub test font file which has the following substitution for unit tests:
    /// - Single Substitution: A -> B
    /// - Multiple Substitution: C -> D
    /// - Alternate Substitution: E -> F
    /// </summary>
    public static string GSubTestFontFile1 => GetFullPath("GsubTestFont1.ttf");

    /// <summary>
    /// Gets a gsub test font file which has the following substitution for unit tests:
    /// - Chained Context Substitution, Format 3: x=y -> x>y
    /// - Reverse Chaining Contextual Single Substitution: X889 -> XY89
    /// </summary>
    public static string GSubTestFontFile2 => GetFullPath("GsubTestFont2.ttf");

    /// <summary>
    /// Gets a gsub test font file (from harfbuzz tests) which has the following substitution for unit tests:
    /// - Chained Context Substitution, Format 2:
    /// "\u1361\u136B\u1361" -> The character in the middle should be replaced with the final form.
    /// </summary>
    public static string GSubTestFontFile3 => GetFullPath("TestShapeEthi.ttf");

    /// <summary>
    /// Gets a gsub test file specifically crafted to intiate a billion laughs attack.
    /// </summary>
    public static string GSubLookupType2BillionLaughs => GetFullPath("TestGSUBThree.ttf");

    /// <summary>
    /// Gets a gsub test font file (from harfbuzz tests) which has the following substitution for unit tests:
    /// - Context Substitution Format 1:
    /// "6566" ("\u0041\u0042") -> "6576"
    /// </summary>
    public static string GSubLookupType5Format1 => GetFullPath("GsubLookupType5Format1.ttf");

    /// <summary>
    /// Gets a gsub test font file (from harfbuzz tests) which has the following substitution for unit tests:
    /// - Context Substitution Format 3:
    /// "65666768" ("\u0041\u0042\u0043\u0044") -> "657678"
    /// </summary>
    public static string GSubLookupType5Format3 => GetFullPath("GsubLookupType5Format3.ttf");

    /// <summary>
    /// Gets a gsub test font file (from harfbuzz tests) which has the following substitution for unit tests:
    /// - Context Substitution Format 2:
    /// "6566" ("\u0041\u0042") -> "6576"
    /// </summary>
    public static string GSubLookupType5Format2 => GetFullPath("GsubLookupType5Format2.ttf");

    /// <summary>
    /// Gets a gsub test font file (from harfbuzz tests) which has the following substitution for unit tests:
    /// - Chained Contexts Substitution Subtable Format 1:
    /// "20212223" ("\u0014\u0015\u0016\u0017") -> "20636423"
    /// </summary>
    public static string GSubLookupType6Format1 => GetFullPath("GsubLookupType6Format1.ttf");

    /// <summary>
    /// Gets a gsub test font file (from harfbuzz tests) which has the following substitution for unit tests:
    /// - Chained Contexts Substitution Subtable Format 2:
    /// "20212223" ("\u0014\u0015\u0016\u0017") -> "20216423"
    /// </summary>
    public static string GSubLookupType6Format2 => GetFullPath("GsubLookupType6Format2.ttf");

    /// <summary>
    /// Gets a gsub test font file which has the following substitution for unit tests:
    /// - Chained Context Substitution, Format 3: [bovw] -> [a-z]
    /// Script from FontForge example: https://fontforge.org/docs/ui/dialogs/contextchain.html
    /// </summary>
    public static string FormalScript => GetFullPath("FormalScript.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Single Adjustment Positioning, Format 1: "\u0012" and "\u0014" XPlacement minus 200.
    /// </summary>
    public static string GposLookupType1Format1 => GetFullPath("GposLookupType1Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Single Adjustment Positioning, Format 2: "\u0012" XPlacement minus 200 and "\u0014" XPlacement minus 300.
    /// </summary>
    public static string GposLookupType1Format2 => GetFullPath("GposLookupType1Format2.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Pair Adjustment Positioning, Format 1: "\u0012\u0014" first XPlacement minus 300 and second YPlacement minus 400.
    /// </summary>
    public static string GposLookupType2Format1 => GetFullPath("GposLookupType2Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Cursive Attachment Positioning, Format 1: "\u0012\u0012" characters should overlap.
    /// </summary>
    public static string GposLookupType3Format1 => GetFullPath("GposLookupType3Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Mark-to-Base Attachment Positioning, Format 1: "\u0012\u0013" Base 100, 150; Mark 200, 230
    /// </summary>
    public static string GposLookupType4Format1 => GetFullPath("GposLookupType4Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Mark-to-Ligature Attachment Positioning, Format 1: "\u0012\u0013" Ligature 100, 150; Mark 200, 230
    /// </summary>
    public static string GposLookupType5Format1 => GetFullPath("GposLookupType5Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Mark-to-Mark Attachment Positioning, Format 1: "\u0012\u0013" FirstMark 100, 150; SecondMark 200, 230
    /// </summary>
    public static string GposLookupType6Format1 => GetFullPath("GposLookupType6Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Contextual Positioning Subtables, Format 1: "\u0014\u0015\u0016" XPlacement plus 20.
    /// </summary>
    public static string GposLookupType7Format1 => GetFullPath("GposLookupType7Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Contextual Positioning Subtables, Format 2: "\u0014\u0015\u0016" XPlacement plus 20.
    /// </summary>
    public static string GposLookupType7Format2 => GetFullPath("GposLookupType7Format2.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Contextual Positioning Subtables, Format 3: "\u0014\u0015\u0016" XPlacement plus 20.
    /// </summary>
    public static string GposLookupType7Format3 => GetFullPath("GposLookupType7Format3.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Chained Contexts Positioning, Format 1:
    /// "\u0014\u0015\u0016\u0017" backtrack:\u0014, input:\u0015\u0016, lookahead:u0017 -> XPlacement plus 200.
    /// </summary>
    public static string GposLookupType8Format1 => GetFullPath("GposLookupType8Format1.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Chained Contexts Positioning, Format 2:
    /// "\u0014\u0015\u0016\u0017" backtrack:\u0014, input:\u0015\u0016, lookahead:u0017 -> XPlacement plus 200.
    /// </summary>
    public static string GposLookupType8Format2 => GetFullPath("GposLookupType8Format2.ttf");

    /// <summary>
    /// Gets a gpos test font file which has the following substitution for unit tests:
    /// - Chained Contexts Positioning, Format 3:
    /// "\u0014\u0015\u0016\u0017" backtrack:\u0014, input:\u0015\u0016, lookahead:u0017 -> XPlacement plus 200.
    /// </summary>
    public static string GposLookupType8Format3 => GetFullPath("GposLookupType8Format3.ttf");

    /// <summary>
    /// Gets the eb-garamond font, which can be used to test old style figures feature.
    /// </summary>
    public static string EbGaramond => GetFullPath("EBGaramond-Regular.ttf");

    public static string RobotoRegular => GetFullPath("Roboto-Regular.ttf");

    /// <summary>
    /// Gets the RobotoFlex variable font with CFF2 outlines and multiple variation axes
    /// including weight, width, slant, and optical size.
    /// </summary>
    public static string RobotoFlex => GetFullPath("RobotoFlex.ttf");

    /// <summary>
    /// Gets the Adobe Variable Font Prototype with TrueType/gvar outlines and weight/contrast variations.
    /// From <see href="https://github.com/adobe-fonts/adobe-variable-font-prototype"/>.
    /// </summary>
    public static string AdobeVFPrototype => GetFullPath("AdobeVFPrototype.ttf");

    /// <summary>
    /// Gets a subset of AdobeVFPrototype with CFF2 variations and GSUB feature variations.
    /// From fontkit test data.
    /// </summary>
    public static string AdobeVFPrototypeSubset => GetFullPath("AdobeVFPrototype-Subset.otf");

    /// <summary>
    /// Gets a gvar test font using shared all-points deltas. From fontkit test data.
    /// </summary>
    public static string TestGVAROne => GetFullPath("TestGVAROne.ttf");

    /// <summary>
    /// Gets a gvar test font using shared enumerated-points deltas. From fontkit test data.
    /// </summary>
    public static string TestGVARTwo => GetFullPath("TestGVARTwo.ttf");

    /// <summary>
    /// Gets a gvar test font using no shared points. From fontkit test data.
    /// </summary>
    public static string TestGVARThree => GetFullPath("TestGVARThree.ttf");

    /// <summary>
    /// Gets a gvar test font with two axes (cntr and wght) and an HVAR table. From fontkit test data.
    /// </summary>
    public static string TestGVARFour => GetFullPath("TestGVARFour.ttf");

    /// <summary>
    /// Gets a test font with HVAR fallback (DeltaSetIndexMap) behavior. From fontkit test data.
    /// </summary>
    public static string TestHVARTwo => GetFullPath("TestHVARTwo.ttf");

    /// <summary>
    /// Gets the Mada variable font (Arabic) with GPOS mark anchor variations. From fontkit test data.
    /// </summary>
    public static string MadaVF => GetFullPath("Mada-VF.ttf");

    /// <summary>
    /// Gets the Noto Emoji variable font with a weight axis (300–700) using gvar/HVAR.
    /// </summary>
    public static string NotoEmojiVariableFont => GetFullPath("NotoEmoji-VariableFont_wght.ttf");

    /// <summary>
    /// Gets VotoSerif variable font with cvar table using shared points.
    /// From fonttools test data. Axes: wght (28–194), wdth (70–100), opsz (12–72).
    /// Contains 5 glyphs: .notdef, space (U+0020), 'h' (U+0068), 'n' (U+006E), 'o' (U+006F).
    /// </summary>
    public static string VotoSerifCvar => GetFullPath("VotoSerifGX-IUP-gvar-cvar.ttf");

    /// <summary>
    /// Gets VotoSerif variable font with cvar table without shared points.
    /// From fonttools test data. Axes: wght (28–194), wdth (70–100), opsz (12–72).
    /// Contains 5 glyphs: .notdef, space (U+0020), 'h' (U+0068), 'n' (U+006E), 'o' (U+006F).
    /// </summary>
    public static string VotoSerifCvarNoShared => GetFullPath("VotoSerifGX-IUP-gvar-cvar_noshared.ttf");

    public static string SimpleTrueTypeCollection => GetFullPath("Sample.ttc");

    public static string WhitneyBookFile => GetFullPath("whitney-book.ttf");

    public static string Version1Font => GetFullPath("Font-Version1.ttf");

    public static string NotoSansSCThinBad => GetFullPath("NotoSansSC-Thin-Bad.ttf");

    public static string NotoSansKRRegular => GetFullPath("NotoSansKR-Regular.otf");

    public static string NotoSansBalineseRegular => GetFullPath("NotoSansBalinese-Regular.ttf");

    public static string NotoSansBengaliRegular => GetFullPath("NotoSansBengali-Regular.ttf");

    public static string NotoSansDevanagariRegular => GetFullPath("NotoSansDevanagari-Regular.ttf");

    public static string NotoSerifKannadaRegular => GetFullPath("NotoSerifKannada-Regular.ttf");

    public static string NotoSansTeluguRegular => GetFullPath("NotoSansTelugu-Regular.ttf");

    public static string NotoSansTamilRegular => GetFullPath("NotoSansTamil-Regular.ttf");

    public static string NotoSansKannadaRegular => GetFullPath("NotoSansKannada-Regular.ttf");

    public static string NotoSansGurmukhiRegular => GetFullPath("NotoSansGurmukhi-Regular.ttf");

    public static string NotoSansGujaratiRegular => GetFullPath("NotoSansGujarati-Regular.ttf");

    public static string NotoSansMalayalamRegular => GetFullPath("NotoSansMalayalam-Regular.ttf");

    public static string NotoSansOriyaRegular => GetFullPath("NotoSansOriya-Regular.ttf");

    public static string NotoSansKhmerRegular => GetFullPath("NotoSansKhmer-Regular.ttf");

    public static string HelveticaTTCFile => GetFullPath("Helvetica.ttc");

    public static string MeQuranFile => GetFullPath("me_quran_volt_newmet.ttf");

    public static string PMINGLIUFile => GetFullPath("PMINGLIU.ttf");

    public static string AliceFrancesHMKRegularFile => GetFullPath("AliceFrancesHMK-Regular.ttf");

    public static string SumanaRegularFile => GetFullPath("Sumana-Regular.ttf");

    public static string DFKaiSBFile => GetFullPath("kaiu.ttf");

    public static string THSarabunFile => GetFullPath("THSarabun.ttf");

    public static string BNazaninFile => GetFullPath("BNazanin.ttf");

    public static string PlantinStdRegularFile => GetFullPath("PlantinStdRegular.otf");

    public static string PermanentMarkerRegularFile => GetFullPath("PermanentMarker-Regular.ttf");

    public static string PermanentMarkerRegularWoff2File => GetFullPath("PermanentMarker-Regular.woff2");

    public static string CourierPrimeFile => GetFullPath("courier-prime.woff2");

    public static string KellySlabFile => GetFullPath("KellySlab-Regular.ttf");

    public static string NotoSansRegular => GetFullPath("NotoSans-Regular.ttf");

    public static string CharisSILRegular => GetFullPath("CharisSIL-Regular.ttf");

    public static string VeryBerryProRegular => GetFullPath("VeryBerryProRegular.ttf");

    public static string NotoColorEmojiRegular => GetFullPath("NotoColorEmoji-Regular.ttf");

    /// <summary>
    /// Gets a variable font (from harfbuzz tests) that has the Apple 'true' sfnt version.
    /// </summary>
    public static string ZyconFile => GetFullPath("Zycon.ttf");

    public static string Arial => GetFullPath("arial.ttf");

    public static string Tahoma => GetFullPath("tahoma.ttf");

    public static string CousineRegular => GetFullPath("Cousine-Regular.ttf");

    public static string HindRegular => GetFullPath("Hind-Regular.ttf");

    public static string NanumGothicCodingRegular => GetFullPath("NanumGothicCoding-Regular.ttf");

    public static string InconsolataRegular => GetFullPath("Inconsolata-Regular.ttf");

    public static string NotoNaskhArabicRegular => GetFullPath("NotoNaskhArabic-Regular.ttf");

    public static string NotoSansHKVariableFontWght => GetFullPath("NotoSansHK-VariableFont_wght.ttf");

    public static string NotoSansJPRegular => GetFullPath("NotoSansJP-Regular.ttf");

    public static string NotoSansSCThin => GetFullPath("NotoSansSC-Thin.ttf");

    public static string NotoSansSCRegular => GetFullPath("NotoSansSC-Regular.ttf");

    public static string SarabunRegular => GetFullPath("Sarabun-Regular.ttf");

    public static string NotoSansArabicRegular => GetFullPath("NotoSansArabic-Regular.ttf");

    public static string Consola => GetFullPath("consola.ttf");

    public static string SofiaSansCondensedLight => GetFullPath("SofiaSansCondensed-ExtraLight-Regular.ttf");

    public static string ServiceNowWoff2 => GetFullPath("ServiceNow-Sans-Text-Bold-unmastered-1.1.woff");

    public static string SinhalaSansRegular => GetFullPath("NotoSansSinhala-Regular.ttf");

    public static string BengaliSansRegular => GetFullPath("NotoSansBengali-Regular.ttf");

    public static string TibetanSerifRegular => GetFullPath("NotoSerifTibetan-Regular.ttf");

    public static string MyanmarSansRegular => GetFullPath("NotoSansMyanmar-Regular.ttf");

    public static string LaoSerifRegular => GetFullPath("NotoSerifLao-Regular.ttf");

    public static string NotoSansOghamRegular => GetFullPath("NotoSansOgham-Regular.ttf");

    public static string NotoSansRunicRegular => GetFullPath("NotoSansRunic-Regular.ttf");

    public static string NotoSansHebrewRegular => GetFullPath("NotoSansHebrew-Regular.ttf");

    public static string MgOpenCanonicRegular => GetFullPath("mgopencanonicaregular.ttf");

    public static Stream TwemojiMozillaData() => OpenStream(TwemojiMozillaFile);

    public static Stream SegoeuiEmojiData() => OpenStream(SegoeuiEmojiFile);

    public static Stream WendyOneFileData() => OpenStream(WendyOneFile);

    public static Stream CarterOneFileData() => OpenStream(CarterOneFile);

    public static Stream SimpleFontFileData() => OpenStream(SimpleFontFile);

    public static Stream ArabicFontFileData() => OpenStream(ArabicFontFile);

    public static Stream OpenSansTtfData() => OpenStream(OpenSansFile);

    public static Stream OpensSansWoff1Data() => OpenStream(OpenSansFileWoff1);

    public static Stream OpensSansWoff2Data() => OpenStream(OpenSansFileWoff2);

    public static Stream SimpleFontFileWoffData() => OpenStream(SimpleFontFileWoff);

    public static Stream SSimpleTrueTypeCollectionData() => OpenStream(SimpleTrueTypeCollection);

    public static class Issues
    {
        public static string Issue96 => GetFullPath("Issues/Issue96.ttf");

        public static string Issue97 => GetFullPath("Issues/Issue97.ttf");

        public static string Issue298 => GetFullPath("Issues/StyleScript.ttf");

        public static string Issue512 => GetFullPath("Issues/Issue512.otf");

        public static string Issue514 => GetFullPath("Issues/Issue514.ttf");

        public static string Issue534 => GetFullPath("Issues/Issue534.ttf");

        public static string Issue537 => GetFullPath("Issues/Issue537.ttf");

        public static string Issue537Cff => GetFullPath("Issues/Issue537Cff.otf");

        public static string Issue560 => GetFullPath("Issues/Issue560.ttf");

        public static string Issue579 => GetFullPath("Issues/Issue579.ttf");

        public static string Issue587 => GetFullPath("Issues/Issue587.woff2");
    }

    /// <summary>
    /// Gets a font with the given name and size.
    /// </summary>
    /// <param name="name">The name of the font.</param>
    /// <param name="size">The font size.</param>
    /// <returns>The <see cref="Font"/></returns>
    public static Font GetFont(string name, float size)
        => GetFontFamily(name).CreateFont(size);

    /// <summary>
    /// Gets a font family with the given name.
    /// </summary>
    /// <param name="name">The name of the font.</param>
    /// <returns>The <see cref="Font"/></returns>
    public static FontFamily GetFontFamily(string name)
        => GetFontFamily(new FontCollection(), name);

    /// <summary>
    /// Gets a font with the given name and size.
    /// </summary>
    /// <param name="collection">The collection to add the font to</param>
    /// <param name="name">The name of the font.</param>
    /// <param name="size">The font size.</param>
    /// <returns>The <see cref="Font"/></returns>
    public static Font GetFont(FontCollection collection, string name, float size)
        => GetFontFamily(collection, name).CreateFont(size);

    /// <summary>
    /// Gets a font family with the given name
    /// </summary>
    /// <param name="collection">The collection to add the font to</param>
    /// <param name="name">The name of the font.</param>
    /// <returns>The <see cref="Font"/></returns>
    public static FontFamily GetFontFamily(FontCollection collection, string name)
        => collection.Add(name);

    // Each caller gets its own read-only stream over the shared bytes, so parallel test
    // classes never share a stream position.
    private static MemoryStream OpenStream(string path)
        => new(FontDataCache.GetOrAdd(path, File.ReadAllBytes), false);

    private static string GetFullPath(string file) => Path.Combine(TestEnvironment.FontTestDataFullPath, file);
}
