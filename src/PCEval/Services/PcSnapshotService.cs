using PCEval.Models;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Services;

/// <summary>Everything we found out about this PC. The built-in screen, if any, comes first.</summary>
public record PcSnapshot(ProcessorInfo Processor, IReadOnlyList<DisplayInfo> Displays, SystemInfo System)
{
    /// <summary>The screen to score. People can pick another one on "Your PC".</summary>
    public DisplayInfo? Screen { get; set; } = Displays.FirstOrDefault();

    /// <summary>Inches from the eyes to the screen, or null for the usual distance for its size.</summary>
    public double? ViewingDistance { get; set; }

    /// <summary>The score for this PC. Every page uses this, so they always agree.</summary>
    public PcReport Score() => PcScoreLogic.BuildReport(Processor, Screen, System, ViewingDistance);
}

public interface IPcSnapshotService
{
    /// <summary>Checks the PC once and shares the result between pages. Pass true to check again.</summary>
    Task<PcSnapshot> GetAsync(bool checkAgain = false);
}

public class PcSnapshotService(
    IProcessorService processor, IDisplayService displays, ISystemInfoService system) : IPcSnapshotService
{
    private Task<PcSnapshot>? _current;

    public Task<PcSnapshot> GetAsync(bool checkAgain = false)
    {
        if (checkAgain || _current is null || _current.IsFaulted) _current = ReadAsync();
        return _current;
    }

    private async Task<PcSnapshot> ReadAsync()
    {
        var processorTask = processor.GetProcessorInfoAsync();
        var displaysTask  = displays.GetAllDisplaysInfoAsync();
        var systemTask    = system.GetSystemInfoAsync();
        return new PcSnapshot(await processorTask, await displaysTask, await systemTask);
    }
}
