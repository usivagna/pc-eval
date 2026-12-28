using System.Text.RegularExpressions;
using PCEval.Models;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Services;

/// <summary>Scores a laptop from the catalog with exactly the same rules as the user's own PC.</summary>
public static class OemCatalogLogic
{
    public static PcReport Score(OemSystem laptop)
    {
        var processor = new ProcessorInfo { CpuModel = laptop.ChipModel, TotalCores = laptop.ChipCores };
        var system = new SystemInfo
        {
            Manufacturer     = laptop.Brand,
            DeviceName       = laptop.Model,
            IsPortable       = laptop.BatteryWh > 0,
            TotalRamGb       = laptop.MemoryGb,
            RamType          = laptop.MemoryType,
            PrimaryStorageGb = laptop.StorageGb,
            StorageKind      = StorageKind.NvmeSsd, // every laptop in the catalog has one
            Gpus             = [new GpuInfo(laptop.GpuModel, laptop.GpuVramGb > 0 ? laptop.GpuVramGb : null)],
        };
        return PcScoreLogic.BuildReport(processor, ReadDisplay(laptop), system);
    }

    /// <summary>Dots per inch, or null when the catalog entry has no resolution.</summary>
    public static double? Ppi(OemSystem laptop) =>
        ReadDisplay(laptop) is { ResolutionWidth: int width, ResolutionHeight: int height } && laptop.DisplaySizeInches > 0
            ? DisplayLogic.CalculatePpi(width, height, laptop.DisplaySizeInches) : null;

    private static DisplayInfo ReadDisplay(OemSystem laptop)
    {
        var pixels = Regex.Match(laptop.DisplayResolution, @"(\d+)\D+(\d+)");
        return new DisplayInfo
        {
            IsBuiltIn        = true,
            DiagonalInches   = laptop.DisplaySizeInches,
            ResolutionWidth  = pixels.Success ? int.Parse(pixels.Groups[1].Value) : null,
            ResolutionHeight = pixels.Success ? int.Parse(pixels.Groups[2].Value) : null,
            RefreshRate      = laptop.DisplayRefreshHz,
            GamutP3Pct       = ColorShare(laptop.DisplayColorGamut, "P3"),
            GamutSrgbPct     = ColorShare(laptop.DisplayColorGamut, "sRGB"),
            HdrSupported     = laptop.DisplayHdr,
        };
    }

    /// <summary>Reads "100% DCI-P3" as 100. A range that is named without a number counts as fully covered.</summary>
    private static double? ColorShare(string gamut, string range)
    {
        if (!gamut.Contains(range, StringComparison.OrdinalIgnoreCase)) return null;
        var share = Regex.Match(gamut, $@"(\d+)%\s*(?:DCI-)?{range}", RegexOptions.IgnoreCase);
        return share.Success ? double.Parse(share.Groups[1].Value) : 100;
    }
}
