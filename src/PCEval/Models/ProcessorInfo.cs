namespace PCEval.Models;

/// <summary>
/// Holds processor information collected from the OS.
/// </summary>
public class ProcessorInfo
{
    public string? Platform { get; set; }
    public string? CpuModel { get; set; }
    public int? TotalCores { get; set; }
    public int? TotalThreads { get; set; }
    public int? PerformanceCores { get; set; }
    public int? EfficiencyCores { get; set; }
    public double? MaxFreqMhz { get; set; }
    public double? CurrentFreqMhz { get; set; }
    public string? L3Cache { get; set; }
}

/// <summary>
/// How fast a processor is, as rounded Geekbench 6 averages for its family.
/// </summary>
/// <param name="Single">One-core speed: how quickly everyday things respond.</param>
/// <param name="Multi">All-core speed: how quickly big jobs finish.</param>
/// <param name="Year">Year the family went on sale, when known.</param>
/// <param name="NpuTops">Speed of the built-in AI chip in TOPS. 0 means none, or not known when this is an estimate.</param>
/// <param name="IsEstimate">True when the exact chip isn't in our list and this is a best guess.</param>
public record ProcessorSpeed(int Single, int Multi, int? Year, int NpuTops, bool IsEstimate = false);
