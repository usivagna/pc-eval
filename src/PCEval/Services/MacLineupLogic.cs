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

    private const string Store = "https://www.apple.com/shop/buy-mac/";

    /// <summary>Current Mac lineup, each in its cheapest version.</summary>
    public static readonly List<MacConfig> Lineup =
    [
        new() {
            Label = "MacBook Neo", ShopUrl = Store + "macbook-neo", PriceUsd = 699,
            Chip = "Apple A18 Pro", Cores = 6, GraphicsLabel = "5-core graphics",
            MemoryGb = 8, StorageGb = 256,
            DisplayInches = 13.0, DisplayPanel = "LCD", DisplayResolution = "2408×1506", DisplayPpi = 219, RefreshRateHz = 60, P3GamutPct = 74,
            EverydayBrightnessNits = 500, PeakBrightnessNits = 500,
            BatteryWh = 36.5, BatteryHours = 16, Webcam = "1080p", WeightKg = 1.23, Dimensions = "298 × 206 × 13 mm",
            Ports = "2 USB-C",
            Notes = "Apple's cheapest laptop. It uses an iPhone chip, and its memory can't be increased.",
        },
        new() {
            Label = "MacBook Air 13-inch (M5)", ShopUrl = Store + "macbook-air", PriceUsd = 1299,
            Chip = "Apple M5", Cores = 10, GraphicsLabel = "8-core graphics",
            MemoryGb = 16, StorageGb = 512,
            DisplayInches = 13.6, DisplayPanel = "LCD", DisplayResolution = "2560×1664", DisplayPpi = 224, RefreshRateHz = 60, P3GamutPct = 99,
            EverydayBrightnessNits = 500, PeakBrightnessNits = 500,
            BatteryWh = 53.8, BatteryHours = 18, Webcam = "12 megapixels", WeightKg = 1.23, Dimensions = "304 × 215 × 11 mm",
            Ports = "2 USB-C (Thunderbolt 4)",
            Notes = "Light, silent and long-lasting. Its screen doesn't do HDR.",
        },
        new() {
            Label = "MacBook Air 15-inch (M5)", ShopUrl = Store + "macbook-air", PriceUsd = 1499,
            Chip = "Apple M5", Cores = 10, GraphicsLabel = "10-core graphics",
            MemoryGb = 16, StorageGb = 512,
            DisplayInches = 15.3, DisplayPanel = "LCD", DisplayResolution = "2880×1864", DisplayPpi = 224, RefreshRateHz = 60, P3GamutPct = 99,
            EverydayBrightnessNits = 500, PeakBrightnessNits = 500,
            BatteryWh = 66.5, BatteryHours = 18, Webcam = "12 megapixels", WeightKg = 1.51, Dimensions = "340 × 238 × 12 mm",
            Ports = "2 USB-C (Thunderbolt 4)",
            Notes = "The 13-inch Air with a bigger screen and slightly faster graphics.",
        },
        new() {
            Label = "MacBook Pro 14-inch (M6)", ShopUrl = Store + "macbook-pro", PriceUsd = 1999,
            Chip = "Apple M6", Cores = 12, GraphicsLabel = "12-core graphics",
            MemoryGb = 16, StorageGb = 1024,
            DisplayInches = 14.2, DisplayPanel = "Mini-LED", DisplayResolution = "3024×1964", DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true,
            EverydayBrightnessNits = 1000, PeakBrightnessNits = 1600,
            BatteryWh = 72.4, BatteryHours = 24, Webcam = "12 megapixels", WeightKg = 1.55, Dimensions = "313 × 221 × 16 mm",
            Ports = "3 USB-C (Thunderbolt 4), HDMI, SD card",
            Notes = "Apple's newest chip, with a brighter, smoother screen than the Air.",
        },
        new() {
            Label = "MacBook Pro 14-inch (M5 Pro)", ShopUrl = Store + "macbook-pro", PriceUsd = 2499,
            Chip = "Apple M5 Pro 15-core", Cores = 15, GraphicsLabel = "16-core graphics",
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 14.2, DisplayPanel = "Mini-LED", DisplayResolution = "3024×1964", DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true,
            EverydayBrightnessNits = 1000, PeakBrightnessNits = 1600,
            BatteryWh = 72.4, BatteryHours = 22, Webcam = "12 megapixels", WeightKg = 1.60, Dimensions = "313 × 221 × 16 mm",
            Ports = "3 USB-C (Thunderbolt 5), HDMI, SD card",
            Notes = "For demanding work. The M5 Pro has more cores than the newer M6.",
        },
        new() {
            Label = "MacBook Pro 14-inch OLED (M5 Pro)", ShopUrl = Store + "macbook-pro", PriceUsd = 2899,
            Chip = "Apple M5 Pro 15-core", Cores = 15, GraphicsLabel = "16-core graphics",
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 14.2, DisplayPanel = "OLED", DisplayResolution = "3024×1986", DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true,
            Touchscreen = true, EverydayBrightnessNits = 1000, PeakBrightnessNits = 2000,
            BatteryWh = 72.6, BatteryHours = 22, Webcam = "12 megapixels", WeightKg = 1.38, Dimensions = "311 × 216 × 15 mm",
            Ports = "3 USB-C (Thunderbolt 5), HDMI, SD card",
            Notes = "Thinner and lighter, with Apple's first OLED touchscreen on a Mac.",
        },
        new() {
            Label = "MacBook Pro 14-inch (M5 Max)", ShopUrl = Store + "macbook-pro", PriceUsd = 4099,
            Chip = "Apple M5 Max", Cores = 18, GraphicsLabel = "32-core graphics",
            MemoryGb = 36, StorageGb = 2048,
            DisplayInches = 14.2, DisplayPanel = "Mini-LED", DisplayResolution = "3024×1964", DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true,
            EverydayBrightnessNits = 1000, PeakBrightnessNits = 1600,
            BatteryWh = 72.4, BatteryHours = 20, Webcam = "12 megapixels", WeightKg = 1.62, Dimensions = "313 × 221 × 16 mm",
            Ports = "3 USB-C (Thunderbolt 5), HDMI, SD card",
            Notes = "The fastest 14-inch chip Apple makes, for 3D and heavy video work.",
        },
        new() {
            Label = "MacBook Pro 16-inch (M5 Pro)", ShopUrl = Store + "macbook-pro", PriceUsd = 2999,
            Chip = "Apple M5 Pro", Cores = 18, GraphicsLabel = "20-core graphics",
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 16.2, DisplayPanel = "Mini-LED", DisplayResolution = "3456×2234", DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true,
            EverydayBrightnessNits = 1000, PeakBrightnessNits = 1600,
            BatteryWh = 100, BatteryHours = 24, Webcam = "12 megapixels", WeightKg = 2.14, Dimensions = "356 × 248 × 17 mm",
            Ports = "3 USB-C (Thunderbolt 5), HDMI, SD card",
            Notes = "A bigger screen for creative work.",
        },
        new() {
            Label = "MacBook Pro 16-inch OLED (M5 Pro)", ShopUrl = Store + "macbook-pro", PriceUsd = 3399,
            Chip = "Apple M5 Pro", Cores = 18, GraphicsLabel = "20-core graphics",
            MemoryGb = 24, StorageGb = 1024,
            DisplayInches = 16.3, DisplayPanel = "OLED", DisplayResolution = "3472×2266", DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true,
            Touchscreen = true, EverydayBrightnessNits = 1000, PeakBrightnessNits = 2000,
            BatteryWh = 100, BatteryHours = 24, Webcam = "12 megapixels", WeightKg = 1.82, Dimensions = "356 × 244 × 16 mm",
            Ports = "3 USB-C (Thunderbolt 5), HDMI, SD card",
            Notes = "The 16-inch with an OLED touchscreen, in a thinner and lighter body.",
        },
        new() {
            Label = "MacBook Pro 16-inch (M5 Max)", ShopUrl = Store + "macbook-pro", PriceUsd = 4399,
            Chip = "Apple M5 Max", Cores = 18, GraphicsLabel = "32-core graphics",
            MemoryGb = 36, StorageGb = 2048,
            DisplayInches = 16.2, DisplayPanel = "Mini-LED", DisplayResolution = "3456×2234", DisplayPpi = 254, RefreshRateHz = 120, P3GamutPct = 99, HdrSupported = true,
            EverydayBrightnessNits = 1000, PeakBrightnessNits = 1600,
            BatteryWh = 100, BatteryHours = 22, Webcam = "12 megapixels", WeightKg = 2.15, Dimensions = "356 × 248 × 17 mm",
            Ports = "3 USB-C (Thunderbolt 5), HDMI, SD card",
            Notes = "The biggest and fastest MacBook, for creative professionals.",
        },
        new() {
            Label = "iMac 24-inch (M6)", ShopUrl = Store + "imac", PriceUsd = 1499,
            Chip = "Apple M6 10-core", Cores = 10, GraphicsLabel = "10-core graphics",
            MemoryGb = 16, StorageGb = 256,
            DisplayInches = 23.5, DisplayPanel = "LCD", DisplayResolution = "4480×2520", DisplayPpi = 218, RefreshRateHz = 60, P3GamutPct = 99,
            EverydayBrightnessNits = 500, PeakBrightnessNits = 500,
            Webcam = "12 megapixels", WeightKg = 4.42, Dimensions = "547 × 147 × 461 mm",
            Ports = "2 USB-C (Thunderbolt 4)",
            Notes = "A desktop built into its own sharp screen, made for the home.",
        },
        new() {
            Label = "Mac mini (M6)", ShopUrl = Store + "mac-mini", PriceUsd = 899,
            Chip = "Apple M6", Cores = 12, GraphicsLabel = "12-core graphics",
            MemoryGb = 16, StorageGb = 256,
            Webcam = "None", WeightKg = 0.67, Dimensions = "127 × 127 × 50 mm",
            Ports = "5 USB-C (3 with Thunderbolt 4), HDMI, Ethernet",
            Notes = "A small desktop with the most speed for the money in this list. You add your own screen.",
        },
        new() {
            Label = "Mac mini (M5 Pro)", ShopUrl = Store + "mac-mini", PriceUsd = 1699,
            Chip = "Apple M5 Pro 15-core", Cores = 15, GraphicsLabel = "16-core graphics",
            MemoryGb = 24, StorageGb = 512,
            Webcam = "None", WeightKg = 0.73, Dimensions = "127 × 127 × 50 mm",
            Ports = "5 USB-C (3 with Thunderbolt 5), HDMI, Ethernet",
            Notes = "The same small desktop with more cores and memory.",
        },
        new() {
            Label = "Mac Studio (M5 Max)", ShopUrl = Store + "mac-studio", PriceUsd = 2499,
            Chip = "Apple M5 Max", Cores = 18, GraphicsLabel = "32-core graphics",
            MemoryGb = 36, StorageGb = 512,
            Webcam = "None", WeightKg = 2.70, Dimensions = "197 × 197 × 95 mm",
            Ports = "6 USB-C (4 with Thunderbolt 5), 2 USB-A, HDMI, SD card, Ethernet",
            Notes = "A compact desktop for professionals that stays fast during long jobs.",
        },
        new() {
            Label = "Mac Studio (M5 Ultra)", ShopUrl = Store + "mac-studio", PriceUsd = 5499,
            Chip = "Apple M5 Ultra 30-core", Cores = 30, GraphicsLabel = "64-core graphics",
            MemoryGb = 96, StorageGb = 1024,
            Webcam = "None", WeightKg = 3.60, Dimensions = "197 × 197 × 95 mm",
            Ports = "6 USB-C (Thunderbolt 5), 2 USB-A, HDMI, SD card, Ethernet",
            Notes = "The fastest Mac, for the heaviest creative and AI work.",
        },
    ];

    /// <summary>The same Macs in the shape of the laptop catalog, so people can pick one there too.</summary>
    public static IReadOnlyList<OemSystem> AsCatalog { get; } = Lineup.Select(mac => new OemSystem
    {
        Brand = "Apple", Model = mac.Label, Kind = mac.BatteryWh > 0 ? "Laptop" : "Desktop",
        PriceUsd = mac.PriceUsd, ShopUrl = mac.ShopUrl, OperatingSystem = "macOS",
        ChipModel = mac.Chip, ChipCores = mac.Cores, GpuModel = mac.GraphicsModel,
        MemoryGb = mac.MemoryGb, MemoryType = "Unified memory", MemoryUpgradable = false, StorageGb = mac.StorageGb,
        DisplaySizeInches = mac.DisplayInches ?? 0, DisplayResolution = mac.DisplayResolution, DisplayPanel = mac.DisplayPanel,
        DisplayRefreshHz = mac.RefreshRateHz ?? 0, DisplayBrightnessNits = mac.EverydayBrightnessNits,
        DisplayColorGamut = mac.P3GamutPct is int p3 ? $"{p3}% DCI-P3" : "", DisplayHdr = mac.HdrSupported, Touchscreen = mac.Touchscreen,
        BatteryWh = mac.BatteryWh, BatteryClaimedHours = mac.BatteryHours,
        Ports = mac.Ports, Webcam = mac.Webcam, FaceSignIn = false, WeightKg = mac.WeightKg, Dimensions = mac.Dimensions,
    }).ToList();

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
            Add("Graphics", GraphicsLogic.Rate(gpu, processor?.CpuModel), GraphicsLogic.Rate(new GpuInfo(mac.GraphicsModel, null)),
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