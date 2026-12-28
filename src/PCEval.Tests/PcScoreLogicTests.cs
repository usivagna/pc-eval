using PCEval.Models;
using PCEval.Services;
using Xunit;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Tests;

public class PcScoreLogicTests
{
    // ── Sample PCs ────────────────────────────────────────────────────────

    private static PcReport Report(string cpu, string gpu, double ram, double disk, StorageKind kind, DisplayInfo? display, double? gpuMemory = null) =>
        PcScoreLogic.BuildReport(
            new ProcessorInfo { CpuModel = cpu, TotalCores = 4 },
            display,
            new SystemInfo
            {
                Manufacturer = "Microsoft Corporation", DeviceName = "Surface Laptop 4", IsPortable = true,
                TotalRamGb = ram, PrimaryStorageGb = disk, StorageKind = kind, Gpus = [new GpuInfo(gpu, gpuMemory)],
            });

    private static DisplayInfo Screen(double inches, int width, int height, double hz, double srgb, double p3, bool hdr = false) => new()
    {
        IsBuiltIn = true, DiagonalInches = inches, ResolutionWidth = width, ResolutionHeight = height,
        RefreshRate = hz, GamutSrgbPct = srgb, GamutP3Pct = p3, HdrSupported = hdr,
    };

    private static readonly DisplayInfo SharpButPlain = Screen(13.5, 2256, 1504, 60, srgb: 100, p3: 74);

    private static PcReport EverydayLaptop() =>
        Report("11th Gen Intel(R) Core(TM) i7-1185G7 @ 3.00GHz", "Intel(R) Iris(R) Xe Graphics", 32, 1024, StorageKind.NvmeSsd, SharpButPlain);

    // ── Whole PC ──────────────────────────────────────────────────────────

    [Fact]
    public void EverydayLaptop_IsGood_AndSaysWhatHoldsItBack()
    {
        var report = EverydayLaptop();
        Assert.Equal("Surface Laptop 4", report.DeviceName);
        Assert.Equal("This is a good laptop.", report.Headline);
        Assert.Equal("Strongest on memory and storage. Weakest on AI and graphics.", report.Summary);
    }

    [Fact]
    public void CheapAndPremiumLaptops_LandAtOppositeEnds()
    {
        var cheap = Report("Intel(R) Celeron(R) N4020 CPU @ 1.10GHz", "Intel(R) UHD Graphics 600", 4, 64, StorageKind.Emmc,
            Screen(15.6, 1366, 768, 60, srgb: 60, p3: 45));
        var premium = Report("Intel(R) Core(TM) Ultra 7 258V", "Intel(R) Arc(TM) 140V GPU (16GB)", 32, 1024, StorageKind.NvmeSsd,
            Screen(14, 2880, 1800, 120, srgb: 100, p3: 99, hdr: true));

        Assert.Equal(Rating.Poor, PcScoreLogic.RatingFor(cheap.Score));
        Assert.Equal(Rating.Excellent, PcScoreLogic.RatingFor(premium.Score));
    }

    [Fact]
    public void PartThatCouldNotBeChecked_IsLeftOut_NotCountedAsZero()
    {
        var withoutScreen = Report("11th Gen Intel(R) Core(TM) i7-1185G7 @ 3.00GHz", "Intel(R) Iris(R) Xe Graphics", 32, 1024, StorageKind.NvmeSsd, null);
        Assert.Null(withoutScreen[PartKind.Display].Score);
        Assert.Equal(EverydayLaptop().Score, withoutScreen.Score);
        Assert.DoesNotContain(withoutScreen.Uses, u => u.Name == "Movies and shows");
    }

    [Fact]
    public void AlmostNothingDetected_GivesNoScoreInsteadOfABadOne()
    {
        var report = PcScoreLogic.BuildReport(new ProcessorInfo(), new DisplayInfo { HdrSupported = false }, new SystemInfo { TotalRamGb = 16 });
        Assert.Null(report.Score);
        Assert.Contains("couldn't check enough", report.Headline);
    }

    [Theory]
    [InlineData("Dell Inc.", "XPS 13 9350", "Dell XPS 13 9350")]
    [InlineData("HP", "HP Spectre x360 14", "HP Spectre x360 14")]
    [InlineData("ASUSTeK COMPUTER INC.", "ROG Zephyrus G14", "ASUS ROG Zephyrus G14")]
    [InlineData("ASUS", "System Product Name", "This PC")]
    [InlineData("Gigabyte", "To Be Filled By O.E.M.", "This PC")]
    public void DeviceName_ReadsLikeTheNameOnTheBox(string maker, string model, string expected) =>
        Assert.Equal(expected, PcScoreLogic.BuildReport(null, null, new SystemInfo { Manufacturer = maker, DeviceName = model }).DeviceName);

    // ── Display ───────────────────────────────────────────────────────────

    [Fact]
    public void Display_WithoutHdrOr120Hz_CanStillBeGood() =>
        Assert.Equal(Rating.Good, PcScoreLogic.RatingFor(EverydayLaptop()[PartKind.Display].Score));

    [Fact]
    public void Display_SittingCloser_LowersSharpness()
    {
        var fullHd = Screen(15.6, 1920, 1080, 60, srgb: 100, p3: 74);
        int near = PcScoreLogic.BuildReport(null, fullHd, null, viewingDistance: 12)[PartKind.Display].Score!.Value;
        int far  = PcScoreLogic.BuildReport(null, fullHd, null, viewingDistance: 30)[PartKind.Display].Score!.Value;
        Assert.True(far > near);
    }

    [Fact]
    public void Display_SetBelowWhatItCanDo_IsJudgedOnThePanel_AndOffersTheFreeFix()
    {
        var screen = Screen(14, 1920, 1200, 60, srgb: 100, p3: 99);
        (screen.MaxRefreshHz, screen.NativeWidth, screen.NativeHeight) = (120, 2880, 1800);
        var part = PcScoreLogic.BuildReport(null, screen, null)[PartKind.Display];

        Assert.Equal(Rating.Excellent, PcScoreLogic.RatingFor(part.Score));
        Assert.Contains("set to 60 Hz but can do 120", part.Headline);
        Assert.Equal("Yes, for free", part.Facts.Single(f => f.Label == "Can I improve it?").Value);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)] // there's no cable to swap on a built-in screen
    public void Display_StuckAt30Hz_IsCalledChoppy_AndSuggestsACableOnlyForMonitors(bool isBuiltIn, bool suggestsCable)
    {
        var screen = Screen(27, 3840, 2160, 30, srgb: 100, p3: 74);
        screen.IsBuiltIn = isBuiltIn;
        string note = PcScoreLogic.BuildReport(null, screen, null)[PartKind.Display].Facts.Single(f => f.Label == "Smoothness").Meaning;
        Assert.Contains("choppy", note);
        Assert.Equal(suggestsCable, note.Contains("cable"));
    }

    // ── Games ─────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("NVIDIA GeForce RTX 4060 Laptop GPU", 16, "Yes")]
    [InlineData("NVIDIA GeForce GTX 1660 Ti", 16, "Yes")]                 // its headline says it plays most new games well
    [InlineData("NVIDIA GeForce RTX 3050 Laptop GPU", 8, "Yes, at low settings")]
    [InlineData("Intel(R) Iris(R) Xe Graphics", 32, "No, only older or simple games")]
    public void Games_AgreeWithTheGraphicsHeadline(string gpu, double ram, string expected)
    {
        var report = Report("Intel(R) Core(TM) i5-9300H CPU @ 2.40GHz", gpu, ram, 512, StorageKind.NvmeSsd, SharpButPlain);
        Assert.Equal(expected, report.Uses.Single(u => u.Name == "New 3D games").Answer);
    }

    // ── AI ────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("Intel(R) Core(TM) Ultra 7 258V", 16, "Yes")]
    [InlineData("Snapdragon(R) X - X126100 - Qualcomm(R) Oryon(TM) CPU", 16, "Yes")]
    [InlineData("Snapdragon(R) X - X126100 - Qualcomm(R) Oryon(TM) CPU", 8, "No")]  // fast chip, too little memory
    [InlineData("Intel(R) Core(TM) Ultra 7 155H", 32, "No")]                        // has an NPU, but a slow one
    [InlineData("11th Gen Intel(R) Core(TM) i7-1185G7 @ 3.00GHz", 32, "No")]
    public void WindowsAiFeatures_NeedAFastNpuAnd16Gb(string cpu, double ram, string expected)
    {
        var report = Report(cpu, "Intel(R) Iris(R) Xe Graphics", ram, 512, StorageKind.NvmeSsd, SharpButPlain);
        Assert.Equal(expected, report.Uses.Single(u => u.Name == "Windows AI features").Answer);
    }

    [Fact]
    public void Ai_GamingLaptopWithoutNpu_BeatsOneWithNeither_ButStillLacksWindowsAi()
    {
        var gaming = Report("13th Gen Intel(R) Core(TM) i7-13700H", "NVIDIA GeForce RTX 4060 Laptop GPU", 16, 1024, StorageKind.NvmeSsd, SharpButPlain, gpuMemory: 8);
        Assert.True(gaming[PartKind.Ai].Score > EverydayLaptop()[PartKind.Ai].Score);
        Assert.Equal("No", gaming.Uses.Single(u => u.Name == "Windows AI features").Answer);
    }

    [Theory]
    [InlineData("Future Chip 1")]
    [InlineData("Intel(R) Core(TM) Ultra 7 455H")] // a series newer than our list
    public void Ai_NpuWeHaveNoFiguresFor_IsNotGuessed(string cpu)
    {
        var report = PcScoreLogic.BuildReport(
            new ProcessorInfo { CpuModel = cpu, TotalCores = 8 }, null,
            new SystemInfo { TotalRamGb = 16, NpuName = "Future NPU" });
        Assert.Null(report[PartKind.Ai].Score);
        Assert.Contains("Has an AI chip", report[PartKind.Ai].Headline);
        Assert.DoesNotContain(report.Uses, u => u.Name == "Windows AI features");
    }

    // ── Memory and storage ────────────────────────────────────────────────

    [Theory]
    [InlineData(4, Rating.Poor)]
    [InlineData(8, Rating.Weak)]
    [InlineData(16, Rating.Good)]
    [InlineData(32, Rating.Excellent)]
    public void Memory_MatchesWhatWindowsNeedsToday(double gb, Rating expected) =>
        Assert.Equal(expected, PcScoreLogic.RatingFor(
            PcScoreLogic.BuildReport(null, null, new SystemInfo { TotalRamGb = gb })[PartKind.Memory].Score));

    [Fact]
    public void Storage_BigHardDrive_ScoresBelowSmallSsd()
    {
        int Score(double gb, StorageKind kind) => PcScoreLogic.BuildReport(null, null,
            new SystemInfo { PrimaryStorageGb = gb, StorageKind = kind })[PartKind.Storage].Score!.Value;
        Assert.True(Score(2000, StorageKind.HardDrive) < Score(256, StorageKind.Ssd));
    }

    [Fact]
    public void Storage_NearlyFull_IsMentionedUpFront()
    {
        var part = PcScoreLogic.BuildReport(null, null, new SystemInfo
        {
            PrimaryStorageGb = 256, StorageKind = StorageKind.NvmeSsd, StorageDriveGb = 237, StorageFreeGb = 9,
        })[PartKind.Storage];
        Assert.EndsWith("It's nearly full, with 9 GB left.", part.Headline);
    }

    [Theory]
    [InlineData(1024, "1 TB")]
    [InlineData(1000, "1 TB")]
    [InlineData(2000, "2 TB")]
    [InlineData(512, "512 GB")]
    [InlineData(62.5, "64 GB")]
    public void StorageSize_ReadsLikeTheBox(double gb, string expected) =>
        Assert.Equal(expected, PcScoreLogic.StorageSize(gb));
}
