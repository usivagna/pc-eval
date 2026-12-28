using PCEval.Models;
using PCEval.Services;
using Xunit;

namespace PCEval.Tests;

/// <summary>Processor names here are written exactly as Windows reports them.</summary>
public class ProcessorLogicTests
{
    [Theory]
    [InlineData("11th Gen Intel(R) Core(TM) i7-1185G7 @ 3.00GHz",                2020, 0)]
    [InlineData("13th Gen Intel(R) Core(TM) i5-1335U",                           2023, 0)]
    [InlineData("Intel(R) Core(TM) i5-8250U CPU @ 1.60GHz",                      2017, 0)]
    [InlineData("Intel(R) Core(TM) m3-7Y30 CPU @ 1.00GHz",                       2016, 0)] // not an Apple M3
    [InlineData("Intel(R) Core(TM) Ultra 7 155H",                                2023, 11)]
    [InlineData("Intel(R) Core(TM) Ultra 7 258V",                                2024, 47)]
    [InlineData("Intel(R) Core(TM) Ultra X9 388H",                               2026, 50)]
    [InlineData("Intel(R) Core(TM) 5 320",                                       2026, 16)] // not a third-generation Core i5
    [InlineData("AMD Ryzen 7 449 w/ Radeon 860M",                                2026, 0)]  // no NPU, unlike the Ryzen AI 7 450
    [InlineData("AMD Ryzen AI 7 450 w/ Radeon 860M",                             2026, 50)]
    [InlineData("AMD Ryzen AI 5 H 435 w/ Radeon 840M",                           2026, 50)]
    [InlineData("NVIDIA RTX Spark N1X (5120-core GPU, 18-core CPU)",             2026, 52)]
    [InlineData("Snapdragon(R) C - C1-10-100 - Qualcomm(R) Kryo(TM) CPU",        2026, 12)] // far slower than a Snapdragon X
    [InlineData("Intel(R) Core(TM) Ultra 3 205U",                                2025, 12)]
    [InlineData("AMD Ryzen 5 7540U w/ Radeon 740M Graphics",                     2023, 0)]  // no NPU, unlike the 7640U
    [InlineData("AMD Ryzen 5 220 w/ Radeon 740M Graphics",                       2025, 0)]  // no NPU, unlike the 230
    [InlineData("AMD Ryzen 5 230 w/ Radeon 760M Graphics",                       2025, 16)]
    [InlineData("Intel(R) N100",                                                 2023, 0)]
    [InlineData("Intel(R) N150",                                                 2025, 0)]
    [InlineData("Intel(R) Pentium(R) Gold G7400",                                2022, 0)]
    [InlineData("AMD Ryzen Threadripper 1950X 16-Core Processor",                2017, 0)]
    [InlineData("AMD Ryzen 5 7520U with Radeon Graphics",                        2022, 0)]  // the third digit, not the first,
    [InlineData("AMD Ryzen 7 7840U w/ Radeon  780M Graphics",                    2023, 10)] // tells these two apart
    [InlineData("AMD Ryzen AI 9 HX 370 w/ Radeon 890M",                          2024, 50)]
    [InlineData("Snapdragon(R) X Elite - X1E80100 - Qualcomm(R) Oryon(TM) CPU",  2024, 45)]
    [InlineData("Apple M3 Pro",                                                  2023, 0)]
    public void Rate_FindsTheRightFamily(string name, int year, int npuTops)
    {
        var speed = ProcessorLogic.Rate(name);
        Assert.NotNull(speed);
        Assert.Equal((year, npuTops, false), (speed.Year, speed.NpuTops, speed.IsEstimate));
    }

    [Theory]
    [InlineData("13th Gen Intel(R) Core(TM) i5-1335U", "13th Gen Intel(R) Core(TM) i5-13600K")]
    [InlineData("Intel(R) Core(TM) i5-4300U CPU @ 1.90GHz", "Intel(R) Core(TM) i5-4590 CPU @ 3.30GHz")]
    [InlineData("Intel(R) Core(TM) i5-3320M CPU @ 2.60GHz", "Intel(R) Core(TM) i5-3570K CPU @ 3.40GHz")]
    public void Rate_LaptopChip_DoesNotGetTheDesktopScore(string laptop, string desktop) =>
        Assert.True(ProcessorLogic.Rate(laptop)!.Multi < ProcessorLogic.Rate(desktop)!.Multi * 0.75);

    [Theory]
    [InlineData("AMD Ryzen AI 7 445 w/ Radeon 840M", "AMD Ryzen AI 7 450 w/ Radeon 860M")]
    [InlineData("AMD RYZEN AI MAX PRO 480 w/ Radeon 8040S", "AMD RYZEN AI MAX PRO 385 w/ Radeon 8050S")]
    [InlineData("AMD Ryzen AI 5 H 430 w/ Radeon 840M", "AMD Ryzen AI 5 340 w/ Radeon 840M")]
    [InlineData("Intel(R) Core(TM) 3 304", "Intel(R) Core(TM) 5 320")]
    public void Rate_ChipWithFewerCoresThanItsNameSuggests_IsSlower(string fewer, string more) =>
        Assert.True(ProcessorLogic.Rate(fewer)!.Multi < ProcessorLogic.Rate(more)!.Multi * 0.85);

    [Theory]
    [InlineData("Intel(R) Celeron(R) CPU 1007U @ 1.50GHz")]
    [InlineData("AMD Athlon(tm) II X2 250 Processor")]
    public void Rate_NameUsedForManyYears_IsAnEstimate_WithoutAMadeUpDate(string name)
    {
        var speed = ProcessorLogic.Rate(name)!;
        Assert.Equal((true, null), (speed.IsEstimate, speed.Year));
    }

    [Fact]
    public void Rate_NewerAndHigherChips_AreFaster()
    {
        string[] slowestFirst =
        [
            "Intel(R) Celeron(R) N4020 CPU @ 1.10GHz",
            "Intel(R) Core(TM) i5-6200U CPU @ 2.30GHz",
            "Intel(R) Core(TM) i5-8250U CPU @ 1.60GHz",
            "11th Gen Intel(R) Core(TM) i5-1135G7 @ 2.40GHz",
            "13th Gen Intel(R) Core(TM) i5-1335U",
            "13th Gen Intel(R) Core(TM) i7-1355U",
            "Intel(R) Core(TM) Ultra 7 258V",
            "Intel(R) Core(TM) Ultra 9 285H",
        ];
        var singles = slowestFirst.Select(n => ProcessorLogic.Rate(n)!.Single).ToList();
        Assert.Equal(singles.Order(), singles);
    }

    [Fact]
    public void Rate_UnknownChip_IsEstimatedFromItsCores()
    {
        var small = ProcessorLogic.Rate("Mystery Chip 9000", cores: 4)!;
        var big   = ProcessorLogic.Rate("Mystery Chip 9000", cores: 12)!;
        Assert.True(small.IsEstimate && big.IsEstimate);
        Assert.True(big.Multi > small.Multi);
        Assert.Null(ProcessorLogic.Rate("Mystery Chip 9000"));
    }

    [Theory]
    [InlineData("11th Gen Intel(R) Core(TM) i7-1185G7 @ 3.00GHz", "Intel Core i7-1185G7")]
    [InlineData("Intel(R) Core(TM) i5-8250U CPU @ 1.60GHz",       "Intel Core i5-8250U")]
    [InlineData("AMD Ryzen 7 7840U w/ Radeon  780M Graphics",     "AMD Ryzen 7 7840U")]
    [InlineData("AMD Ryzen 9 9950X3D 16-Core Processor",          "AMD Ryzen 9 9950X3D")]
    [InlineData("Snapdragon(R) X Elite - X1E80100 - Qualcomm(R) Oryon(TM) CPU", "Snapdragon X Elite")]
    [InlineData("NVIDIA RTX Spark N1X (5120-core GPU, 18-core CPU)", "NVIDIA RTX Spark N1X")]
    public void CleanName_KeepsOnlyWhatPeopleRecognize(string reported, string shown) =>
        Assert.Equal(shown, ProcessorLogic.CleanName(reported));
}
