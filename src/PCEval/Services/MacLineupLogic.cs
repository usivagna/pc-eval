using PCEval.Models;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Services;

/// <summary>
/// The Macs Apple sells today and how each one compares with the user's PC.
/// Specs and US prices are from apple.com, last checked in December 2026.
/// </summary>
public static class MacLineupLogic
{
    // ── Lineup ────────────────────────────────────────────────────────────

    // Macs can't run Time Spy, the test behind GraphicsLogic. GraphicsSpeed is their 3DMark
    // Steel Nomad Light score times 1.05, which is how the two tests relate on chips that run both.
    /// <summary>Current Mac lineup, each in its cheapest version.</summary>
    public static readonly List<MacConfig> Lineup =
    [
        new() {
            Label = "MacBook Neo", PriceUsd = 699,
            Chip = "Apple A18 Pro", GraphicsLabel = "5-core graphics", GraphicsSpeed = 1900,
            MemoryGb = 8, StorageGb = 256,
            DisplayInches = 13.0, DisplayPpi = 219, RefreshRateHz = 60, P3GamutPct = 74, PeakBrightnessNits = 500,
            Notes = "Apple's cheapest laptop. It uses an iPhone chip, and its memory can't be increased.",
        },
        new() {
            Label = "MacBook Air 13-inch (M5)", PriceUsd = 1299,
            Chip = "Apple M5", GraphicsLabel = "8-core graphics", GraphicsSpeed = 4600,
            MemoryGb = 16, StorageGb = 512,
            DisplayInches = 13.6, DisplayPpi = 224, RefreshRateHz = 60, P3GamutPct = 99, PeakBrightnessNits = 500,
            Notes = "Light, silent and long-lasting. Its screen doesn't do HDR.",
        },
        new() {
            Label = "MacBook Air 15-inch (M5)", PriceUsd = 1499,
            Chip = "Apple M5", GraphicsLabel = "10-core graphics", GraphicsSpeed = 5300,
            MemoryGb = 16, StorageGb = 512,
            DisplayInches = 15.3, DisplayPpi = 224, RefreshRateHz = 60, P3GamutPct = 99, PeakBrightnessNits = 500,
            Notes = "The 13-inch Air with a bigger screen and slightly faster graphics.",
        },
        new() {
            Label = "MacBook Pro 14-inch (M6)", PriceUsd = 1999,
            Chip = "Apple M6", GraphicsLabel = "12-core graphics", GraphicsSpeed = 7300,
            MemoryGb = 16, StorageGb = 1024,
            DisplayInches = 14.2, DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true, PeakBrightnessNits = 1600,
            Notes = "Apple's newest chip, with a brighter, smoother screen than the Air.",
        },
        new() {
            Label = "MacBook Pro 14-inch (M5 Pro)", PriceUsd = 2499,
            Chip = "Apple M5 Pro 15-core", GraphicsLabel = "16-core graphics", GraphicsSpeed = 9000,
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 14.2, DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true, PeakBrightnessNits = 1600,
            Notes = "For demanding work. The M5 Pro has more cores than the newer M6.",
        },
        new() {
            Label = "MacBook Pro 14-inch OLED (M5 Pro)", PriceUsd = 2899,
            Chip = "Apple M5 Pro 15-core", GraphicsLabel = "16-core graphics", GraphicsSpeed = 9000,
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 14.2, DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true, PeakBrightnessNits = 2000,
            Notes = "Thinner and lighter, with Apple's first OLED touchscreen on a Mac.",
        },
        new() {
            Label = "MacBook Pro 14-inch (M5 Max)", PriceUsd = 4099,
            Chip = "Apple M5 Max", GraphicsLabel = "32-core graphics", GraphicsSpeed = 16000,
            MemoryGb = 36, StorageGb = 2048,
            DisplayInches = 14.2, DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true, PeakBrightnessNits = 1600,
            Notes = "The fastest 14-inch chip Apple makes, for 3D and heavy video work.",
        },
        new() {
            Label = "MacBook Pro 16-inch (M5 Pro)", PriceUsd = 2999,
            Chip = "Apple M5 Pro", GraphicsLabel = "20-core graphics", GraphicsSpeed = 10500,
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 16.2, DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true, PeakBrightnessNits = 1600,
            Notes = "A bigger screen for creative work.",
        },
        new() {
            Label = "MacBook Pro 16-inch OLED (M5 Pro)", PriceUsd = 3399,
            Chip = "Apple M5 Pro", GraphicsLabel = "20-core graphics", GraphicsSpeed = 10500,
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 16.3, DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true, PeakBrightnessNits = 2000,
            Notes = "The 16-inch with an OLED touchscreen, in a thinner and lighter body.",
        },
        new() {
            Label = "MacBook Pro 16-inch (M5 Max)", PriceUsd = 4399,
            Chip = "Apple M5 Max", GraphicsLabel = "32-core graphics", GraphicsSpeed = 16000,
            MemoryGb = 36, StorageGb = 2048,
            DisplayInches = 16.2, DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true, PeakBrightnessNits = 1600,
            Notes = "The biggest and fastest MacBook, for creative professionals.",
        },
        new() {
            Label = "iMac 24-inch (M6)", PriceUsd = 1499,
            Chip = "Apple M6 10-core", GraphicsLabel = "10-core graphics", GraphicsSpeed = 6100,
            MemoryGb = 16, StorageGb = 256,
            DisplayInches = 23.5, DisplayPpi = 218, RefreshRateHz = 60, P3GamutPct = 99, PeakBrightnessNits = 500,
            Notes = "A desktop built into its own sharp screen, made for the home.",
        },
        new() {
            Label = "Mac mini (M6)", PriceUsd = 899,
            Chip = "Apple M6", GraphicsLabel = "12-core graphics", GraphicsSpeed = 7300,
            MemoryGb = 16, StorageGb = 256,
            Notes = "A small desktop with the most speed for the money in this list. You add your own screen.",
        },
        new() {
            Label = "Mac mini (M5 Pro)", PriceUsd = 1699,
            Chip = "Apple M5 Pro 15-core", GraphicsLabel = "16-core graphics", GraphicsSpeed = 9000,
            MemoryGb = 24, StorageGb = 512,
            Notes = "The same small desktop with more cores and memory.",
        },
        new() {
            Label = "Mac Studio (M5 Max)", PriceUsd = 2499,
            Chip = "Apple M5 Max", GraphicsLabel = "32-core graphics", GraphicsSpeed = 16000,
            MemoryGb = 36, StorageGb = 512,
            Notes = "A compact desktop for professionals that stays fast during long jobs.",
        },
        new() {
            Label = "Mac Studio (M5 Ultra)", PriceUsd = 5499,
            Chip = "Apple M5 Ultra 30-core", GraphicsLabel = "64-core graphics", GraphicsSpeed = 21600,
            MemoryGb = 96, StorageGb = 1024,
            Notes = "The fastest Mac, for the heaviest creative and AI work.",
        },
    ];
    // ── Comparison ────────────────────────────────────────────────────────

    /// <summary>Compare the user's PC with every Mac in <see cref="Lineup"/>.</summary>
    public static List<MacComparisonResult> BuildLineupComparison(
        ProcessorInfo? processor, DisplayInfo? display, SystemInfo? system) =>
        Lineup.Select(mac => Compare(mac, processor, display, system)).ToList();

    private static MacComparisonResult Compare(
        MacConfig mac, ProcessorInfo? processor, DisplayInfo? display, SystemInfo? system)
    {
        var rows = new List<MacComparisonRow>();

        // Skips the row when either side is unknown. Differences under 10% are too small to notice.
        void Add(string metric, double? yours, double? theirs, string yourText, string macText)
        {
            if (yours is not > 0 || theirs is not > 0) return;
            double ratio = yours.Value / theirs.Value;
            rows.Add(new MacComparisonRow(metric, yourText, macText,
                ratio >= 1.1 ? Winner.You : ratio <= 0.9 ? Winner.Mac : Winner.Neither));
        }

        var you  = ProcessorLogic.Rate(processor?.CpuModel, processor?.TotalCores);
        var chip = ProcessorLogic.Rate(mac.Chip);
        Add("Everyday speed", you?.Single, chip?.Single, $"{you?.Single:N0} points", $"{chip?.Single:N0} points");
        Add("Heavy work",     you?.Multi,  chip?.Multi,  $"{you?.Multi:N0} points",  $"{chip?.Multi:N0} points");

        if (GraphicsLogic.Fastest(system?.Gpus ?? [], processor?.CpuModel) is { } gpu)
            Add("Graphics", GraphicsLogic.Rate(gpu, processor?.CpuModel), mac.GraphicsSpeed,
                GraphicsLogic.Clean(gpu.Name), mac.GraphicsLabel);

        Add("Memory",  system?.TotalRamGb, mac.MemoryGb, $"{system?.TotalRamGb:0.#} GB", $"{mac.MemoryGb} GB");
        Add("Storage", system?.PrimaryStorageGb, mac.StorageGb,
            PcScoreLogic.StorageSize(system?.PrimaryStorageGb ?? 0), PcScoreLogic.StorageSize(mac.StorageGb));

        if (mac.DisplayInches is not null && display is not null)
        {
            double? ppi = display is { DiagonalInches: > 0 and double inches }
                && (display.NativeWidth ?? display.ResolutionWidth) is int width
                && (display.NativeHeight ?? display.ResolutionHeight) is int height
                ? DisplayLogic.CalculatePpi(width, height, inches) : null;
            Add("Sharpness", VisibleSharpness(ppi, display.DiagonalInches), VisibleSharpness(mac.DisplayPpi, mac.DisplayInches),
                $"{ppi:0} dots per inch", $"{mac.DisplayPpi} dots per inch");

            double? hz = Math.Max(display.MaxRefreshHz ?? 0, display.RefreshRate ?? 0);
            Add("Smoothness", hz, mac.RefreshRateHz, $"{hz:0} Hz", $"{mac.RefreshRateHz:0} Hz");
            Add("Color", display.GamutP3Pct, mac.P3GamutPct,
                $"{display.GamutP3Pct:0}% of cinema colors", $"{mac.P3GamutPct:0}% of cinema colors");
            Add("Peak brightness", display.MaxLuminanceNits, mac.PeakBrightnessNits,
                $"{display.MaxLuminanceNits} nits", $"{mac.PeakBrightnessNits} nits");
            if (display.HdrSupported is bool hdr)
                Add("HDR", hdr ? 2 : 1, mac.HdrSupported ? 2 : 1, hdr ? "Yes" : "No", mac.HdrSupported ? "Yes" : "No");
        }

        string yourWins = JoinMetrics(rows, Winner.You), macWins = JoinMetrics(rows, Winner.Mac);
        int lead = rows.Count(r => r.Winner == Winner.You) - rows.Count(r => r.Winner == Winner.Mac);
        return new MacComparisonResult(mac, rows,
            Winner: lead >= 2 ? Winner.You : lead <= -2 ? Winner.Mac : Winner.Neither,
            Summary: (yourWins, macWins) switch
            {
                _ when rows.Count == 0 => "Your PC didn't report enough to compare.",
                ("", "") => "About the same on everything we can compare.",
                (_, "")  => $"Yours wins on {yourWins}.",
                ("", _)  => $"The Mac wins on {macWins}.",
                _        => $"The Mac wins on {macWins}. Yours wins on {yourWins}.",
            });
    }

    /// <summary>
    /// How close a screen gets to "you can't see single dots" from where people sit at that size.
    /// Stops at 1, because beyond that more dots don't look any better.
    /// </summary>
    private static double? VisibleSharpness(double? ppi, double? inches) => ppi is null ? null
        : Math.Min(1, ppi.Value / DisplayLogic.RetinaMinPpi(DisplayLogic.TypicalViewingDistance(inches)));

    private static string JoinMetrics(IEnumerable<MacComparisonRow> rows, Winner winner)
    {
        var names = rows.Where(r => r.Winner == winner)
            .Select(r => r.Metric == "HDR" ? r.Metric : r.Metric.ToLowerInvariant()).ToList();
        return names.Count <= 1 ? string.Concat(names) : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]}";
    }
}