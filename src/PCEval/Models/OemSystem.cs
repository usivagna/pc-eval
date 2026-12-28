namespace PCEval.Models;

/// <summary>
/// A computer people can buy new. Every value describes one exact version of it and comes from
/// the maker or the store. Zero, empty or null means they don't say.
/// </summary>
public class OemSystem
{
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    /// <summary>One of <c>OemCatalogLogic.Kinds</c>.</summary>
    public string Kind { get; set; } = "Laptop";
    /// <summary>US price of this exact version when the catalog was last checked.</summary>
    public decimal PriceUsd { get; set; }
    public string ShopUrl { get; set; } = "";

    // Processor and graphics names are ones ProcessorLogic and GraphicsLogic recognize
    public string ChipModel { get; set; } = "";
    public int ChipCores { get; set; }
    public double ChipBoostGhz { get; set; }

    // Memory and storage
    public int MemoryGb { get; set; }
    public string MemoryType { get; set; } = "";
    public bool? MemoryUpgradable { get; set; }
    public int StorageGb { get; set; }
    /// <summary>Empty for the usual NVMe SSD, "UFS" for the phone-style storage in some light laptops.</summary>
    public string StorageType { get; set; } = "";

    // Graphics
    public string GpuModel { get; set; } = "";
    /// <summary>The graphics chip's own memory. Zero when it borrows the PC's memory.</summary>
    public int GpuVramGb { get; set; }

    // Display. All zero or empty when it comes without a screen.
    public double DisplaySizeInches { get; set; }
    public string DisplayResolution { get; set; } = "";
    public string DisplayPanel { get; set; } = "";
    public int DisplayRefreshHz { get; set; }
    /// <summary>Everyday brightness, not the short peaks some screens reach in HDR movies.</summary>
    public int DisplayBrightnessNits { get; set; }
    public string DisplayColorGamut { get; set; } = "";
    public bool? DisplayHdr { get; set; }
    public bool? Touchscreen { get; set; }

    // Battery
    public double BatteryWh { get; set; }
    public int BatteryClaimedHours { get; set; }

    // Everything else
    public string Ports { get; set; } = "";
    public string Webcam { get; set; } = "";
    public bool? FaceSignIn { get; set; }
    public double WeightKg { get; set; }
    public string Dimensions { get; set; } = "";
    public string OperatingSystem { get; set; } = "";

    public string DisplayName => $"{Brand} {Model}";
    public bool HasScreen => DisplaySizeInches > 0;
    public bool IsDesktop => Kind == "Desktop";
    public bool IsMac => Brand == "Apple";
}

/// <summary>
/// One row of the full spec table. <paramref name="WinnerIndex"/> is the column with the
/// best value, or -1 when there is no clear best. The best value gets a check mark, so it
/// never relies on color alone.
/// </summary>
public record SpecRow(string Label, string ValueA, string ValueB, string ValueC, int WinnerIndex)
{
    public string TextA => Mark(ValueA, 0);
    public string TextB => Mark(ValueB, 1);
    public string TextC => Mark(ValueC, 2);

    private string Mark(string value, int index) => WinnerIndex == index ? $"✓ {value}" : value;
}

/// <summary>A group of related spec rows (e.g. "Processor", "Memory").</summary>
public record SpecGroup(string Title, IReadOnlyList<SpecRow> Rows);