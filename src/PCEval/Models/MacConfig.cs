using System.Text.RegularExpressions;

namespace PCEval.Models;

/// <summary>
/// The cheapest version of one Mac that Apple sells today. The display values are null for
/// Macs that come without a screen (Mac mini and Mac Studio), and the battery is zero for desktops.
/// </summary>
public class MacConfig
{
    /// <summary>The name people know it by, e.g. "MacBook Pro 14-inch (M5 Pro)".</summary>
    public string Label { get; set; } = "";
    public string ShopUrl { get; set; } = "";
    public int PriceUsd { get; set; }

    /// <summary>Chip name with its core count where Apple sells more than one, e.g. "Apple M5 Pro 15-core".</summary>
    public string Chip { get; set; } = "";
    public int Cores { get; set; }
    public string GraphicsLabel { get; set; } = "";
    /// <summary>The full name <c>GraphicsLogic</c> recognizes, e.g. "Apple M5 Pro 16-core graphics".</summary>
    public string GraphicsModel => $"{Regex.Replace(Chip, @" \d+-core$", "")} {GraphicsLabel}";

    public int MemoryGb { get; set; }
    public int StorageGb { get; set; }

    public double? DisplayInches { get; set; }
    public string DisplayResolution { get; set; } = "";
    public string DisplayPanel { get; set; } = "";
    public int? DisplayPpi { get; set; }
    public int? RefreshRateHz { get; set; }
    /// <summary>How much of the P3 color range the screen shows, in percent.</summary>
    public int? P3GamutPct { get; set; }
    public bool HdrSupported { get; set; }
    public bool Touchscreen { get; set; }
    public int EverydayBrightnessNits { get; set; }
    /// <summary>The brightest it gets, which on HDR screens is higher than everyday brightness.</summary>
    public int? PeakBrightnessNits { get; set; }

    public double BatteryWh { get; set; }
    public int BatteryHours { get; set; }
    public string Ports { get; set; } = "";
    public string Webcam { get; set; } = "";
    public double WeightKg { get; set; }
    public string Dimensions { get; set; } = "";

    public string Notes { get; set; } = "";
}
