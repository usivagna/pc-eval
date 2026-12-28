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

    private static readonly List<OemSystem> Catalog =
    [
        .. JsonSerializer.Deserialize<List<OemSystem>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oem-catalog.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!,
        .. MacLineupLogic.AsCatalog,
    ];

    [Fact]
    public void Catalog_EveryEntryIsScoredFromRealFigures()
    {
        Assert.All(Catalog, laptop =>
        {
            var missing = OemCatalogLogic.Score(laptop).Parts.Where(p => p.Score is null).Select(p => p.Kind);
            Assert.Equal(laptop.HasScreen ? [] : [PartKind.Display], missing);
            Assert.False(ProcessorLogic.Rate(laptop.ChipModel)!.IsEstimate, $"{laptop.DisplayName}: we have no figures for {laptop.ChipModel}");
        });
    }

    [Fact]
    public void Catalog_EveryEntryCanBeToldApartAndBought()
    {
        Assert.Equal(Catalog.Count, Catalog.Select(l => l.DisplayName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(Catalog, laptop =>
        {
            Assert.Contains(laptop.Kind, OemCatalogLogic.Kinds);
            Assert.True(laptop.PriceUsd > 0, laptop.DisplayName);
            Assert.StartsWith("https://", laptop.ShopUrl);
        });
    }

    [Fact]
    public void Catalog_IncludesEveryMac_WithApplesOwnAiFeatures()
    {
        var macs = OemCatalogLogic.Find(Catalog, new LaptopSearch(Brand: "Apple"));
        Assert.Equal(MacLineupLogic.Lineup.Count, macs.Count);
        // Apple publishes no AI speed. That must not read as "no AI chip".
        Assert.All(macs, mac => Assert.True(OemCatalogLogic.Score(mac)[PartKind.Ai].Score >= 7, mac.DisplayName));
    }

    [Theory]
    [InlineData("macbook air", "MacBook Air")]
    [InlineData("14 dell", "Dell")]           // words in any order
    [InlineData("RTX 5070 msi", "MSI")]       // by graphics chip
    [InlineData("2-in-1 surface", "Surface Pro")]
    [InlineData("dell alienware", "Alienware")] // Dell sells them under their own name
    public void Find_MatchesEveryWord(string words, string everyNameContains)
    {
        var found = OemCatalogLogic.Find(Catalog, new LaptopSearch(words));
        Assert.NotEmpty(found);
        Assert.All(found, l => Assert.Contains(everyNameContains, l.DisplayName));
    }

    [Theory]
    [InlineData("core 3", "Core 3 ")]     // not a MacBook with "32-core graphics" and 36 GB
    [InlineData("core 5", "Core 5 ")]     // not 512 GB
    [InlineData("ryzen 7", "Ryzen 7 ")]
    [InlineData("ultra 7", "Ultra 7 ")]
    [InlineData("mac mini", "Apple M")]   // not a MacBook with a Mini-LED screen
    public void Find_PutsWhatPeopleTypedFirst(string words, string chip)
    {
        var top = OemCatalogLogic.Find(Catalog, new LaptopSearch(words)).Take(2).ToList();
        Assert.Equal(2, top.Count);
        Assert.All(top, l => Assert.Contains(chip, l.ChipModel));
        if (words == "mac mini") Assert.All(top, l => Assert.StartsWith("Mac mini", l.Model));
    }

    [Theory]
    [InlineData("gaming")]
    [InlineData("oled")]
    public void Find_KeepsTheChosenOrderWhileSearching(string word)
    {
        var prices = OemCatalogLogic.Find(Catalog, new LaptopSearch(word, Order: LaptopOrder.LowestPrice)).Select(l => l.PriceUsd).ToList();
        Assert.NotEmpty(prices);
        Assert.Equal(prices.Order(), prices);
    }

    [Theory]
    [InlineData("15 inch", 15.0, 15.99)] // finds 15.3 and 15.6-inch screens
    [InlineData("13.8", 13.8, 13.8)]
    public void Find_BySize(string words, double from, double to)
    {
        var found = OemCatalogLogic.Find(Catalog, new LaptopSearch(words));
        Assert.NotEmpty(found);
        Assert.InRange(found[0].DisplaySizeInches, from, to);
    }

    [Fact]
    public void Find_CombinesFilters_AndPutsTheBestFirst()
    {
        var found = OemCatalogLogic.Find(Catalog, new LaptopSearch(Brand: "HP", Kind: "2-in-1", MinPrice: 500, MaxPrice: 1500));
        Assert.NotEmpty(found);
        Assert.All(found, l => Assert.True(l is { Brand: "HP", Kind: "2-in-1", PriceUsd: >= 500 and < 1500 }, l.DisplayName));
        var scores = found.Select(l => OemCatalogLogic.Score(l).Score).ToList();
        Assert.Equal(scores.OrderDescending(), scores);

        // A Mac Studio outscores nearly everything, but people came here for a laptop.
        Assert.False(OemCatalogLogic.Find(Catalog, new LaptopSearch())[0].IsDesktop);
        Assert.Equal(Catalog.Min(l => l.PriceUsd), OemCatalogLogic.Find(Catalog, new LaptopSearch(Order: LaptopOrder.LowestPrice))[0].PriceUsd);
        Assert.Empty(OemCatalogLogic.Find(Catalog, new LaptopSearch("no such laptop")));
    }

    [Fact]
    public void Score_ScreenDetailsTheMakerLeavesOut_CountAsBasic()
    {
        OemSystem Laptop(string gamut, int hz) => new()
        {
            Brand = "Test", Model = "Laptop", ChipModel = "Intel Core Ultra 5 325", GpuModel = "Intel Graphics", MemoryGb = 16, StorageGb = 512,
            DisplaySizeInches = 14, DisplayResolution = "1920×1200", DisplayColorGamut = gamut, DisplayRefreshHz = hz,
        };
        int? Display(string gamut, int hz) => OemCatalogLogic.Score(Laptop(gamut, hz))[PartKind.Display].Score;
        Assert.Equal(Display("62% sRGB", 60), Display("", 0));
        Assert.True(Display("", 0) < Display("100% DCI-P3", 120));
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
