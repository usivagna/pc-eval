namespace PCEval.Models;

public enum StorageKind { Unknown, HardDrive, Emmc, Ssd, NvmeSsd }

/// <summary>A graphics chip as Windows names it, with its own memory when it reports any.</summary>
public record GpuInfo(string Name, double? DedicatedMemoryGb);

/// <summary>
/// Everything about the PC that isn't the processor or the screen. A null value
/// means the PC didn't report it, and it is left out of the score.
/// </summary>
public class SystemInfo
{
    // ── Identity ──────────────────────────────────────────────────────────
    public string? Manufacturer { get; set; }
    /// <summary>Model name as sold (e.g. "Surface Laptop 4").</summary>
    public string? DeviceName { get; set; }
    /// <summary>True for laptops and tablets, which decides whether we say "laptop" or "PC".</summary>
    public bool? IsPortable { get; set; }

    // ── Memory (RAM) ──────────────────────────────────────────────────────
    public double? TotalRamGb { get; set; }
    /// <summary>"DDR4", "DDR5", "LPDDR5", etc. The LPDDR types are soldered in.</summary>
    public string? RamType { get; set; }
    public int? RamInUsePct { get; set; }

    // ── Storage ───────────────────────────────────────────────────────────
    /// <summary>Size of the disk Windows is installed on, in the units printed on the box.</summary>
    public double? PrimaryStorageGb { get; set; }
    public StorageKind StorageKind { get; set; }
    /// <summary>Size of the Windows drive (C:) as File Explorer shows it. Can be smaller than the disk.</summary>
    public double? StorageDriveGb { get; set; }
    public double? StorageFreeGb { get; set; }

    // ── Graphics and AI ───────────────────────────────────────────────────
    public List<GpuInfo> Gpus { get; set; } = [];
    /// <summary>Name of the AI chip (NPU) Windows lists, if any.</summary>
    public string? NpuName { get; set; }
}
