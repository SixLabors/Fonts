// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using BenchmarkDotNet.Attributes;
using HarfBuzzSharp;
using SixLabors.Fonts.Unicode;
using HBBuffer = HarfBuzzSharp.Buffer;
using HBFace = HarfBuzzSharp.Face;
using HBFont = HarfBuzzSharp.Font;
using HBScript = HarfBuzzSharp.Script;

namespace SixLabors.Fonts.Benchmarks;

/// <summary>
/// Defines the text shape used by <see cref="ShapeTextBenchmark"/>.
/// </summary>
public enum ShapeTextBenchmarkScenario
{
    /// <summary>
    /// Latin text with standard ligature opportunities, shaped with Open Sans.
    /// </summary>
    Latin,

    /// <summary>
    /// Arabic text exercising joining forms and mandatory ligatures, shaped with Dubai.
    /// </summary>
    Arabic,

    /// <summary>
    /// Hebrew text exercising presentation forms and mark positioning, shaped with
    /// Noto Sans Hebrew.
    /// </summary>
    Hebrew,

    /// <summary>
    /// Thai text exercising mark ordering and Sara Am decomposition, shaped with Sarabun.
    /// </summary>
    Thai,

    /// <summary>
    /// Hangul text exercising precomposed syllables and conjoining Jamo, shaped with
    /// Nanum Gothic Coding.
    /// </summary>
    Hangul,

    /// <summary>
    /// Devanagari text exercising conjuncts, matras, and reordering, shaped with
    /// Noto Sans Devanagari.
    /// </summary>
    Devanagari,

    /// <summary>
    /// Khmer text exercising split vowels, coeng sequences, and reordering, shaped
    /// with Noto Sans Khmer.
    /// </summary>
    Khmer,

    /// <summary>
    /// Myanmar text exercising medial forms and kinzi sequences, shaped with Noto
    /// Sans Myanmar.
    /// </summary>
    Myanmar,

    /// <summary>
    /// Zawgyi text exercising the explicit Qaag script override, shaped with the
    /// corpus Zawgyi font.
    /// </summary>
    MyanmarZawgyi,

    /// <summary>
    /// Balinese text exercising the universal shaping engine's syllable analysis
    /// and reordering, shaped with Noto Sans Balinese.
    /// </summary>
    Balinese
}

/// <summary>
/// Compares end to end single run text shaping between <see cref="TextShaper"/> and
/// HarfBuzz via HarfBuzzSharp. Both sides shape identical font file bytes and walk the
/// resulting glyph stream, summing the advances so the output is fully consumed.
/// </summary>
/// <remarks>
/// Both sides are handed one run whose direction is stated, so each does the same
/// work: neither divides the text, and the comparison is of shaping alone.
/// </remarks>
[Config(typeof(Config.Gate))]
public class ShapeTextBenchmark : IDisposable
{
    private const int FontSize = 16;

    private string text = string.Empty;
    private TextDirection direction;
    private Font? font;
    private readonly TextShapingBuffer shapingBuffer = new();
    private Blob? blob;
    private HBFace? face;
    private HBFont? hbFont;
    private HBBuffer buffer = null!;
    private HBScript? hbScriptOverride;

    /// <summary>
    /// Gets or sets the text scenario used by the benchmark.
    /// </summary>
    [ParamsAllValues]
    public ShapeTextBenchmarkScenario Scenario { get; set; }

    /// <summary>
    /// Initializes the input text, fonts, and HarfBuzz state for each scenario.
    /// </summary>
    [GlobalSetup]
    public void SetUp()
    {
        string fontPath;
        switch (this.Scenario)
        {
            case ShapeTextBenchmarkScenario.Latin:
                fontPath = GetRepositoryPath("tests/Fonts/OpenSans-Regular.ttf");
                this.text = "The quick brown fox jumps over the lazy dog; fifty fluffy waffles.";
                this.direction = TextDirection.LeftToRight;
                break;
            case ShapeTextBenchmarkScenario.Arabic:
                fontPath = GetRepositoryPath("tests/Fonts/Dubai-Regular.ttf");
                this.text = "سلام عليكم ورحمة الله وبركاته لا إله إلا الله";
                this.direction = TextDirection.RightToLeft;
                break;
            case ShapeTextBenchmarkScenario.Hebrew:
                fontPath = GetRepositoryPath("tests/Fonts/NotoSansHebrew-Regular.ttf");
                this.text = "שָׁלוֹם עוֹלָם; בְּרֵאשִׁית בָּרָא אֱלֹהִים";
                this.direction = TextDirection.RightToLeft;
                break;
            case ShapeTextBenchmarkScenario.Thai:
                fontPath = GetRepositoryPath("tests/Fonts/Sarabun-Regular.ttf");
                this.text = "ภาษาไทยเป็นภาษาที่มีวรรณยุกต์และสระกำกับ";
                this.direction = TextDirection.LeftToRight;
                break;
            case ShapeTextBenchmarkScenario.Hangul:
                fontPath = GetRepositoryPath("tests/Fonts/NanumGothicCoding-Regular.ttf");
                this.text = "한글을 사랑합니다 대한민국 한글";
                this.direction = TextDirection.LeftToRight;
                break;
            case ShapeTextBenchmarkScenario.Devanagari:
                fontPath = GetRepositoryPath("tests/Fonts/NotoSansDevanagari-Regular.ttf");
                this.text = "क्षत्रिय द्वारा प्रकृति की रक्षा कर्तव्य है";
                this.direction = TextDirection.LeftToRight;
                break;
            case ShapeTextBenchmarkScenario.Khmer:
                fontPath = GetRepositoryPath("tests/Fonts/NotoSansKhmer-Regular.ttf");
                this.text = "ភាសាខ្មែរមានស្រៈ និងជើងព្យញ្ជនៈច្រើន";
                this.direction = TextDirection.LeftToRight;
                break;
            case ShapeTextBenchmarkScenario.Myanmar:
                fontPath = GetRepositoryPath("tests/Fonts/NotoSansMyanmar-Regular.ttf");
                this.text = "မြန်မာစာ စမ်းသပ်မှု။ ဗျည်းပေါင်းစုံ က ခ ဂ ဃ င စ ဆ ည့် န့်";
                this.direction = TextDirection.LeftToRight;
                break;
            case ShapeTextBenchmarkScenario.MyanmarZawgyi:
                fontPath = GetRepositoryPath("tests/harfbuzz/test/shape/data/in-house/fonts/ab14b4eb9d7a67e293f51d30d719add06c9d6e06.ttf");
                this.text = "\u1000\u103A\u1004\u1037\u1039\u1041 \u1000\u103A\u1004\u1037\u1039\u1041 \u1000\u103A\u1004\u1037\u1039\u1041 \u1000\u103A\u1004\u1037\u1039\u1041";
                this.direction = TextDirection.LeftToRight;
                this.shapingBuffer.Script = ScriptClass.MyanmarZawgyi;
                this.hbScriptOverride = HBScript.Parse("Qaag");
                break;
            case ShapeTextBenchmarkScenario.Balinese:
                fontPath = GetRepositoryPath("tests/Fonts/NotoSansBalinese-Regular.ttf");
                this.text = "\u1B13\u1B44\u1B13\u1B3C \u1B1B\u1B44\u1B13\u1B38\u1B00 \u1B13\u1B44\u1B31\u1B3A \u1B13\u1B36\u1B3E";
                this.direction = TextDirection.LeftToRight;
                break;
            default:
                throw new InvalidOperationException($"Unknown shaping benchmark scenario '{this.Scenario}'.");
        }

        this.font = new FontCollection().Add(fontPath).CreateFont(FontSize);

        this.blob = Blob.FromFile(fontPath);
        this.face = new HBFace(this.blob, 0);
        this.hbFont = new HBFont(this.face);
        this.hbFont.SetFunctionsOpenType();
        this.hbFont.SetScale(FontSize, FontSize);
        this.buffer = new HBBuffer();
    }

    /// <summary>
    /// Shapes the text with <see cref="TextShaper"/>, reusing one buffer as production
    /// text stacks do, and sums the resulting advances.
    /// </summary>
    /// <returns>The advance sum, returned so the shaped stream is fully consumed.</returns>
    [Benchmark]
    public float ShapeSixLaborsFonts()
    {
        // The bang stands in for a guard clause on purpose. BenchmarkDotNet runs
        // [GlobalSetup] before any iteration, so the field is always assigned by the
        // time this is measured; the compiler cannot see that, and a guard here would
        // put a branch inside the measured region that the HarfBuzz side does not
        // pay, leaving the two sides doing different work.
        this.shapingBuffer.Add(this.text);
        this.shapingBuffer.TextDirection = this.direction;
        TextShaper.ShapeRun(this.font!, this.shapingBuffer);

        ReadOnlySpan<ShapedGlyph> glyphs = this.shapingBuffer.Glyphs;
        float advanceSum = 0;
        for (int i = 0; i < glyphs.Length; i++)
        {
            advanceSum += glyphs[i].AdvanceWidth;
        }

        return advanceSum;
    }

    /// <summary>
    /// Shapes the text with HarfBuzz, reusing one buffer as production text stacks do,
    /// and sums the resulting advances.
    /// </summary>
    /// <returns>The advance sum, returned so the shaped stream is fully consumed.</returns>
    [Benchmark(Baseline = true)]
    public float ShapeHarfBuzz()
    {
        this.buffer.Reset();
        this.buffer.AddUtf16(this.text);
        if (this.hbScriptOverride.HasValue)
        {
            // Zawgyi and ordinary Myanmar use the same Unicode characters, so the
            // explicit Qaag property is the only way to select the Zawgyi shaper.
            this.buffer.Script = this.hbScriptOverride.Value;
        }

        this.buffer.GuessSegmentProperties();
        this.hbFont!.Shape(this.buffer);

        ReadOnlySpan<GlyphPosition> positions = this.buffer.GetGlyphPositionSpan();

        float advanceSum = 0;
        for (int i = 0; i < positions.Length; i++)
        {
            advanceSum += positions[i].XAdvance;
        }

        return advanceSum;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this.buffer?.Dispose();
        this.hbFont?.Dispose();
        this.face?.Dispose();
        this.blob?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Resolves a repository-relative path by walking up from the benchmark output
    /// directory to the repository root.
    /// </summary>
    /// <param name="relativePath">The path relative to the repository root.</param>
    /// <returns>The full font path.</returns>
    private static string GetRepositoryPath(string relativePath)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "SixLabors.Fonts.slnx")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new IOException("Unable to locate the repository root.");
        }

        return Path.Combine(directory.FullName, relativePath);
    }
}

/* Results 05.12.2026
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10075)
AMD RYZEN AI MAX+ 395 w/ Radeon 8060S 3.00GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.100
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-VBECGM : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Runtime=.NET 10.0  Arguments=/p:DebugType=portable  IterationCount=15
LaunchCount=3  WarmupCount=5

| Method              | Scenario      | Mean        | Error     | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------- |-------------- |------------:|----------:|------------:|------------:|------:|--------:|----------:|------------:|
| ShapeSixLaborsFonts | Latin         |  2,849.1 ns |  13.34 ns |    24.39 ns |  2,850.2 ns |  1.19 |    0.12 |         - |          NA |
| ShapeHarfBuzz       | Latin         |  2,415.4 ns | 163.70 ns |   307.48 ns |  2,265.8 ns |  1.01 |    0.17 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Arabic        |  5,114.6 ns | 442.55 ns |   820.29 ns |  4,768.5 ns |  1.33 |    0.22 |         - |          NA |
| ShapeHarfBuzz       | Arabic        |  3,851.5 ns |  93.75 ns |   171.44 ns |  3,798.7 ns |  1.00 |    0.06 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Hebrew        |  4,553.9 ns | 139.22 ns |   258.05 ns |  4,440.0 ns |  0.94 |    0.07 |         - |          NA |
| ShapeHarfBuzz       | Hebrew        |  4,880.1 ns | 151.48 ns |   284.52 ns |  4,871.5 ns |  1.00 |    0.08 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Thai          |  4,332.7 ns | 115.34 ns |   219.44 ns |  4,312.4 ns |  1.05 |    0.11 |         - |          NA |
| ShapeHarfBuzz       | Thai          |  4,173.3 ns | 258.21 ns |   478.60 ns |  4,032.3 ns |  1.01 |    0.15 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Hangul        |  1,163.1 ns |  36.26 ns |    65.39 ns |  1,158.9 ns |  2.01 |    0.13 |         - |          NA |
| ShapeHarfBuzz       | Hangul        |    579.4 ns |   9.57 ns |    17.25 ns |    580.9 ns |  1.00 |    0.04 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Devanagari    |  8,107.5 ns | 182.50 ns |   338.28 ns |  8,124.0 ns |  0.85 |    0.05 |         - |          NA |
| ShapeHarfBuzz       | Devanagari    |  9,503.6 ns | 178.58 ns |   331.00 ns |  9,472.5 ns |  1.00 |    0.05 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Khmer         |  4,566.3 ns | 100.55 ns |   178.73 ns |  4,592.9 ns |  1.12 |    0.10 |         - |          NA |
| ShapeHarfBuzz       | Khmer         |  4,108.5 ns | 204.53 ns |   379.11 ns |  3,985.2 ns |  1.01 |    0.12 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Myanmar       | 25,318.7 ns | 565.34 ns | 1,004.89 ns | 25,448.5 ns |  1.09 |    0.05 |         - |          NA |
| ShapeHarfBuzz       | Myanmar       | 23,272.5 ns | 299.30 ns |   569.46 ns | 23,373.5 ns |  1.00 |    0.03 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | MyanmarZawgyi |    941.6 ns |  17.86 ns |    33.11 ns |    937.0 ns |  1.13 |    0.06 |         - |          NA |
| ShapeHarfBuzz       | MyanmarZawgyi |    834.4 ns |  21.77 ns |    40.35 ns |    814.0 ns |  1.00 |    0.07 |         - |          NA |
|                     |               |             |           |             |             |       |         |           |             |
| ShapeSixLaborsFonts | Balinese      |  2,816.8 ns | 134.16 ns |   251.98 ns |  2,732.4 ns |  0.94 |    0.09 |         - |          NA |
| ShapeHarfBuzz       | Balinese      |  3,017.3 ns |  65.99 ns |   125.56 ns |  2,963.9 ns |  1.00 |    0.06 |         - |          NA |
*/
