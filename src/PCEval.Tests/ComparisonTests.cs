using System.Text.Json;
using PCEval.Models;
using PCEval.Services;
using Xunit;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Tests;

/// <summary>Tests for the two comparison pages.</summary>
public class ComparisonTests
{
    private static MacComparisonResult CompareWithAir(ProcessorInfo? processor, DisplayInfo? display, SystemInfo? system) =>
        MacLineupLogic.BuildLineupComparison(processor, display, system).Single(r => r.Mac.Label.StartsWith("MacBook Air 13"));

    [Fact]
    public void Mac_BuiltInGraphics_AreComparedBySpeed_NotByBorrowedMemory()
    {
        // Windows reports 1 GB of memory for this chip. Holding that against a Mac's 16 GB says nothing about speed.
        var system = new SystemInfo { Gpus = [new GpuInfo("Intel(R) Iris(R) Xe Graphics", 1)] };
        var air = CompareWithAir(null, null, system);
        var row = air.Rows.Single(r => r.Metric == "Graphics");
        Assert.Equal(("Intel Iris Xe Graphics", Winner.Mac), (row.YourValue, row.Winner));

        var gaming = new SystemInfo { Gpus = [new GpuInfo("NVIDIA GeForce RTX 4060 Laptop GPU", 8)] };
        var gamingRow = CompareWithAir(null, null, gaming).Rows.Single(r => r.Metric == "Graphics");
        Assert.Equal(Winner.You, gamingRow.Winner);
    }

    [Fact]
    public void Mac_SummaryNamesWhatEachSideWinsOn()
    {
        var air = CompareWithAir(
            new ProcessorInfo { CpuModel = "Intel(R) Core(TM) i5-8250U CPU @ 1.60GHz" },
            new DisplayInfo(),
            new SystemInfo { TotalRamGb = 32, PrimaryStorageGb = 512 });
        Assert.Equal(Winner.Neither, air.Winner);
        Assert.Equal("The Mac wins on everyday speed and heavy work. Yours wins on memory.", air.Summary);
    }

    [Theory]
    [InlineData(2256, 1504, 13.5, Winner.Neither)] // 201 dots per inch against 224: both sharper than the eye can see
    [InlineData(1920, 1080, 15.6, Winner.Mac)]     // 141 dots per inch: a visible difference
    [InlineData(3840, 2160, 27.0, Winner.Neither)] // 163, but you sit further from a monitor
    [InlineData(1920, 1080, 27.0, Winner.Mac)]     // 82: visible even from there
    public void Mac_SharpnessOnlyCountsWhenYouCanSeeIt(int width, int height, double inches, Winner expected)
    {
        var screen = new DisplayInfo { ResolutionWidth = width, ResolutionHeight = height, DiagonalInches = inches };
        var air = CompareWithAir(null, screen, null);
        Assert.Equal(expected, air.Rows.Single(r => r.Metric == "Sharpness").Winner);
    }

    [Fact]
    public void Mac_NothingDetected_SaysSoInsteadOfPickingAWinner()
    {
        var result = CompareWithAir(new ProcessorInfo(), null, new SystemInfo());
        Assert.Empty(result.Rows);
        Assert.Equal(Winner.Neither, result.Winner);
        Assert.Contains("didn't report enough", result.Summary);
    }

    [Fact]
    public void Catalog_EveryLaptopGetsAScoreForEveryPart()
    {
        var laptops = JsonSerializer.Deserialize<List<OemSystem>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oem-catalog.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        Assert.NotEmpty(laptops);
        Assert.All(laptops, laptop =>
        {
            var report = OemCatalogLogic.Score(laptop);
            Assert.All(report.Parts, p => Assert.True(p.Score.HasValue, $"{laptop.Model}: {p.Kind} has no score"));
            Assert.False(ProcessorLogic.Rate(laptop.ChipModel)!.IsEstimate, $"{laptop.Model}: we have no figures for {laptop.ChipModel}");
        });
    }

    [Fact]
    public void Macs_WithMoreCores_AreRatedFaster()
    {
        int Multi(string mac) => ProcessorLogic.Rate(MacLineupLogic.Lineup.Single(m => m.Label == mac).Chip)!.Multi;
        string[] slowestFirst = ["MacBook Neo", "MacBook Air 13-inch (M5)", "iMac 24-inch (M6)", "Mac mini (M6)", "Mac mini (M5 Pro)",
            "MacBook Pro 16-inch (M5 Pro)", "Mac Studio (M5 Max)", "Mac Studio (M5 Ultra)"];
        var speeds = slowestFirst.Select(Multi).ToList();
        Assert.Equal(speeds.Distinct().Order(), speeds);
    }
}
