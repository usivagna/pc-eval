namespace PCEval.Models;

/// <summary>
/// The cheapest version of one Mac that Apple sells today. The display values are null for
/// Macs that come without a screen (Mac mini and Mac Studio).
/// </summary>
public class MacConfig
{
    /// <summary>The name people know it by, e.g. "MacBook Pro 14-inch (M5 Pro)".</summary>
    public string Label { get; set; } = "";

    /// <summary>Chip name with its core count where Apple sells more than one, e.g. "Apple M5 Pro 15-core".</summary>
    public string Chip { get; set; } = "";
    public string GraphicsLabel { get; set; } = "";
    /// <summary>Graphics speed on the same scale as <c>GraphicsLogic</c>.</summary>
    public int GraphicsSpeed { get; set; }

    public int PriceUsd { get; set; }
    public int MemoryGb { get; set; }
    public int StorageGb { get; set; }

    public double? DisplayInches { get; set; }
    public int? DisplayPpi { get; set; }
    public int? RefreshRateHz { get; set; }
    /// <summary>How much of the P3 color range the screen shows, in percent.</summary>
    public int? P3GamutPct { get; set; }
    public bool HdrSupported { get; set; }
    /// <summary>The brightest it gets, which on HDR screens is higher than everyday brightness.</summary>
    public int? PeakBrightnessNits { get; set; }

    public string Notes { get; set; } = "";
}