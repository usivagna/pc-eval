using PCEval.Models;

namespace PCEval.Services;

/// <summary>Reads the model name, memory, storage, graphics and AI chip. Windows only for now.</summary>
public class SystemInfoService : ISystemInfoService
{
    public Task<SystemInfo> GetSystemInfoAsync() => Task.Run(() =>
    {
        var info = new SystemInfo();
#if WINDOWS
        WindowsHardware.ReadSystem(info);
#endif
        return info;
    });
}
