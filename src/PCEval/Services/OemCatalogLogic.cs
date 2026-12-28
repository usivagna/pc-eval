using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using PCEval.Models;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Services;

public enum LaptopOrder { BestScore, LowestPrice, Name }

/// <summary>What people are looking for in the laptop list. Null means they don't mind.</summary>
public record LaptopSearch(
    string Words = "", string? Brand = null, string? Kind = null,
    decimal MinPrice = 0, decimal MaxPrice = decimal.MaxValue, LaptopOrder Order = LaptopOrder.BestScore);

/// <summary>Scores and finds the laptops in the catalog. The scores use the same rules as the user's own PC.</summary>
public static class OemCatalogLogic
{
    /// <summary>Every kind in the catalog, in the order people see them.</summary>
    public static readonly string[] Kinds = ["Laptop", "2-in-1", "Gaming laptop", "Laptop for creators", "Business laptop", "Desktop"];

    // Makers advertise a fast or colorful screen, so one they say nothing about is scored as a basic one.
    private const int BasicRefreshHz = 60;
    private const double BasicSrgbPct = 62;

    private static readonly ConcurrentDictionary<OemSystem, PcReport> Reports = new();

    // The speed tables hold a few hundred patterns, but .NET only remembers 15 unless told
    // otherwise. Without this, scoring the whole catalog takes seconds instead of a blink.
    static OemCatalogLogic() => Regex.CacheSize = Math.Max(Regex.CacheSize, 500);

    public static PcReport Score(OemSystem laptop) => Reports.GetOrAdd(laptop, BuildReport);

    // ── Finding a laptop ──────────────────────────────────────────────────

    public static IReadOnlyList<OemSystem> Find(IEnumerable<OemSystem> laptops, LaptopSearch search)
    {
        string phrase = Simplify(search.Words);
        string[] words = phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var found = laptops
            .Where(l => (search.Brand is null || l.Brand == search.Brand) &&
                        (search.Kind is null || l.Kind == search.Kind) &&
                        l.PriceUsd >= search.MinPrice && l.PriceUsd < search.MaxPrice)
            .Select(l => (Laptop: l, Text: $" {Simplify(Describe(l))} "))
            .Where(l => words.All(word => HasWord(l.Text, word)));

        // Someone who types "mac mini" wants the Mac mini, not a MacBook with a Mini-LED screen.
        var closest = found.OrderByDescending(l => l.Text.Contains($" {phrase}"));
        return (search.Order switch
        {
            LaptopOrder.BestScore   => closest.ThenBy(l => l.Laptop.IsDesktop).ThenByDescending(l => ExactScore(l.Laptop)).ThenBy(l => l.Laptop.PriceUsd),
            LaptopOrder.LowestPrice => closest.ThenBy(l => l.Laptop.PriceUsd).ThenByDescending(l => ExactScore(l.Laptop)),
            _                       => closest.ThenBy(l => l.Laptop.DisplayName, StringComparer.OrdinalIgnoreCase),
        }).Select(l => l.Laptop).ToList();
    }

    /// <summary>
    /// Words match from their start, so a half-typed one already finds something. Short numbers must
    /// match whole, or "core 5" would find every laptop with 512 GB. The "5" in "15.3-inch" isn't one either, but "15" is.
    /// </summary>
    private static bool HasWord(string text, string word) => word.Length <= 2 && word.All(char.IsAsciiDigit)
        ? text.Contains($" {word} ") || text.Contains($" {word}.")
        : text.Contains($" {word}");

    /// <summary>One line that tells similar laptops apart, e.g. "14-inch, Intel Core Ultra 5 325, 16 GB memory, 512 GB storage".</summary>
    public static string Summarize(OemSystem laptop) => string.Join(", ", new[]
    {
        laptop.HasScreen ? $"{laptop.DisplaySizeInches:0.#}-inch" : "No screen",
        ProcessorLogic.CleanName(laptop.ChipModel),
        laptop.GpuVramGb > 0 ? Regex.Replace(laptop.GpuModel, "NVIDIA GeForce | Blackwell Generation| Laptop GPU", "") : "",
        $"{laptop.MemoryGb} GB memory",
        $"{PcScoreLogic.StorageSize(laptop.StorageGb)} storage",
    }.Where(part => part.Length > 0));

    /// <summary>Everything people might type to find it.</summary>
    private static string Describe(OemSystem l) =>
        $"{(l.Brand == "Alienware" ? "Dell " : "")}{l.DisplayName} {l.Kind} {Summarize(l)} {l.MemoryGb}GB RAM {l.GpuModel} {l.DisplayPanel} {l.OperatingSystem} " +
        l.ChipModel.Replace("Ultra X", "Ultra "); // "Ultra 7" should find the Ultra X7 too

    private static string Simplify(string text) =>
        Regex.Replace(Regex.Replace(text.ToLowerInvariant(), @"\b2.?in.?1\b", "2in1"), @"[^\w.+]+", " ").Trim();

    /// <summary>The overall score before rounding, so the many laptops that round to the same number still have an order.</summary>
    private static double ExactScore(OemSystem laptop)
    {
        var known = Score(laptop).Parts.Where(p => p.Score.HasValue).ToList();
        return known.Sum(p => p.Score!.Value * PcScoreLogic.Weights[p.Kind]) / (double)known.Sum(p => PcScoreLogic.Weights[p.Kind]);
    }

    // ── Scoring ───────────────────────────────────────────────────────────

    private static PcReport BuildReport(OemSystem laptop)
    {
        var processor = new ProcessorInfo { CpuModel = laptop.ChipModel, TotalCores = laptop.ChipCores };
        var system = new SystemInfo
        {
            Manufacturer     = laptop.Brand,
            DeviceName       = laptop.Model,
            IsPortable       = !laptop.IsDesktop,
            TotalRamGb       = laptop.MemoryGb,
            RamType          = laptop.MemoryType,
            PrimaryStorageGb = laptop.StorageGb,
            StorageKind      = laptop.StorageType == "UFS" ? StorageKind.Ssd : StorageKind.NvmeSsd,
            Gpus             = [new GpuInfo(laptop.GpuModel, laptop.GpuVramGb > 0 ? laptop.GpuVramGb : null)],
        };
        return PcScoreLogic.BuildReport(processor, ReadDisplay(laptop), system);
    }

    /// <summary>Dots per inch, or null when it has no screen.</summary>
    public static double? Ppi(OemSystem laptop) =>
        ReadDisplay(laptop) is { ResolutionWidth: int width, ResolutionHeight: int height }
            ? DisplayLogic.CalculatePpi(width, height, laptop.DisplaySizeInches) : null;

    private static DisplayInfo? ReadDisplay(OemSystem laptop)
    {
        if (!laptop.HasScreen) return null;
        var pixels = Regex.Match(laptop.DisplayResolution, @"(\d+)\D+(\d+)");
        return new DisplayInfo
        {
            IsBuiltIn        = true,
            DiagonalInches   = laptop.DisplaySizeInches,
            ResolutionWidth  = pixels.Success ? int.Parse(pixels.Groups[1].Value) : null,
            ResolutionHeight = pixels.Success ? int.Parse(pixels.Groups[2].Value) : null,
            RefreshRate      = laptop.DisplayRefreshHz > 0 ? laptop.DisplayRefreshHz : BasicRefreshHz,
            GamutP3Pct       = ColorShare(laptop.DisplayColorGamut, "P3"),
            GamutSrgbPct     = laptop.DisplayColorGamut.Length > 0 ? ColorShare(laptop.DisplayColorGamut, "sRGB") : BasicSrgbPct,
            HdrSupported     = laptop.DisplayHdr ?? false,
        };
    }

    /// <summary>Reads "100% DCI-P3" as 100.</summary>
    private static double? ColorShare(string gamut, string range)
    {
        var share = Regex.Match(gamut, $@"(\d+)% (?:DCI-)?{range}");
        return share.Success ? double.Parse(share.Groups[1].Value) : null;
    }
}
