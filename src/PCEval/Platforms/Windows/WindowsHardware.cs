using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using PCEval.Models;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Services;

/// <summary>
/// Reads hardware details straight from Windows (registry and Win32 calls).
/// Everything here works without admin rights and finishes in well under a second.
/// Each reader fills in what it can and leaves the rest null, so one failed
/// lookup never hides the others.
/// </summary>
internal static class WindowsHardware
{
    private const string DisplayAdapterClass = "{4d36e968-e325-11ce-bfc1-08002be10318}";
    private const string ComputeAcceleratorClass = "{f01a9d53-3ff6-48d2-9f97-c8a7004be10c}"; // NPUs

    // ── Processor ──────────────────────────────────────────────────────────

    public static void ReadProcessor(ProcessorInfo info)
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        info.CpuModel = (key?.GetValue("ProcessorNameString") as string)?.Trim();
        info.TotalThreads = Environment.ProcessorCount;
        ReadCores(info);
    }

    private static void ReadCores(ProcessorInfo info)
    {
        const int RelationProcessorCore = 0;
        uint size = 0;
        GetLogicalProcessorInformationEx(RelationProcessorCore, null, ref size);
        if (size == 0) return;
        var data = new byte[size];
        if (!GetLogicalProcessorInformationEx(RelationProcessorCore, data, ref size)) return;

        // One variable-length record per physical core; byte 9 is its efficiency class.
        var coresByClass = new SortedDictionary<byte, int>();
        for (int at = 0; at + 10 <= size;)
        {
            int length = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at + 4));
            if (length <= 0) break;
            byte efficiencyClass = data[at + 9];
            coresByClass[efficiencyClass] = coresByClass.GetValueOrDefault(efficiencyClass) + 1;
            at += length;
        }

        if (coresByClass.Count == 0) return;
        info.TotalCores = coresByClass.Values.Sum();
        if (coresByClass.Count > 1)
        {
            info.PerformanceCores = coresByClass.Last().Value;
            info.EfficiencyCores  = info.TotalCores - info.PerformanceCores;
        }
    }

    // ── Memory, storage, graphics, NPU, model name ─────────────────────────

    public static void ReadSystem(SystemInfo info)
    {
        Try(() => ReadIdentity(info));
        Try(() => ReadMemory(info));
        Try(() => ReadStorage(info));
        Try(() => info.Gpus = PresentDevices(DisplayAdapterClass)
            .Select(d => new GpuInfo(d.Name, DedicatedMemoryGb(d.DriverKey))).ToList());
        Try(() => info.NpuName = PresentDevices(ComputeAcceleratorClass).Select(d => d.Name).FirstOrDefault());
    }

    private static void ReadIdentity(SystemInfo info)
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
        string? maker = key?.GetValue("SystemManufacturer") as string;
        // Lenovo puts a part number in the product name and the real name in the version.
        bool isLenovo = maker?.Contains("lenovo", StringComparison.OrdinalIgnoreCase) == true;
        info.Manufacturer = maker?.Trim();
        info.DeviceName = (key?.GetValue(isLenovo ? "SystemVersion" : "SystemProductName") as string)?.Trim();

        // Not "does it have a battery": Windows counts a desktop's backup power unit as one.
        const int Mobile = 2, Slate = 8;
        info.IsPortable = PowerDeterminePlatformRoleEx(2) is Mobile or Slate;
    }

    private static void ReadMemory(SystemInfo info)
    {
        if (GetPhysicallyInstalledSystemMemory(out ulong kilobytes) && kilobytes > 0)
            info.TotalRamGb = Math.Round(kilobytes / (1024.0 * 1024), 1);

        var status = new MEMORYSTATUSEX { Length = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (GlobalMemoryStatusEx(ref status))
        {
            info.TotalRamGb   ??= Math.Round(status.TotalPhys / (1024.0 * 1024 * 1024));
            info.RamInUsePct = (int)status.MemoryLoad;
        }

        info.RamType = ReadRamType();
    }

    /// <summary>Find the first populated memory slot (type 17) in the firmware's SMBIOS table.</summary>
    private static string? ReadRamType()
    {
        const uint Rsmb = 0x52534D42;
        uint size = GetSystemFirmwareTable(Rsmb, 0, null, 0);
        if (size < 8) return null;
        var data = new byte[size];
        if (GetSystemFirmwareTable(Rsmb, 0, data, size) == 0) return null;

        int at = 8;
        while (at + 4 <= data.Length)
        {
            byte type = data[at], length = data[at + 1];
            if (length < 4) break;
            if (type == 17 && length > 0x12 && at + length <= data.Length &&
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(at + 0x0C)) > 0)
            {
                string? name = data[at + 0x12] switch
                {
                    24 => "DDR3",
                    26 => "DDR4",
                    29 => "LPDDR3",
                    30 => "LPDDR4",
                    34 => "DDR5",
                    35 => "LPDDR5",
                    _  => null,
                };
                if (name is not null) return name;
            }
            // Skip the fixed part, then its strings, which end with two zero bytes.
            at += length;
            while (at + 1 < data.Length && (data[at] != 0 || data[at + 1] != 0)) at++;
            at += 2;
        }
        return null;
    }

    private static void ReadStorage(SystemInfo info)
    {
        string root = Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\";
        var drive = new DriveInfo(root);
        // Free space uses the same units as File Explorer; disk size uses the units on the box.
        const double ExplorerGb = 1024.0 * 1024 * 1024, BoxGb = 1e9;
        info.StorageFreeGb    = Math.Round(drive.AvailableFreeSpace / ExplorerGb);
        info.StorageDriveGb   = Math.Round(drive.TotalSize / ExplorerGb);
        info.PrimaryStorageGb = Math.Round(drive.TotalSize / BoxGb);

        // Asking for zero access lets a normal user query the drive's properties.
        using var volume = OpenDevice($@"\\.\{root[0]}:");
        if (volume.IsInvalid) return;

        // Report the whole disk, not only the Windows partition.
        if (Query(volume, IoctlGetDeviceNumber, [], 12) is { } number)
        {
            using var disk = OpenDevice($@"\\.\PhysicalDrive{BitConverter.ToInt32(number, 4)}");
            if (!disk.IsInvalid && Query(disk, IoctlGetGeometry, [], 40) is { } geometry)
                info.PrimaryStorageGb = Math.Round(BitConverter.ToInt64(geometry, 24) / BoxGb);
        }

        int? bus = QueryProperty(volume, 0, 40) is { } device ? BitConverter.ToInt32(device, 28) : null;
        bool? spins = QueryProperty(volume, 7, 12) is { } seek ? seek[8] != 0 : null;
        info.StorageKind = (bus, spins) switch
        {
            (17, _)       => StorageKind.NvmeSsd,
            (12 or 13, _) => StorageKind.Emmc,
            (_, true)     => StorageKind.HardDrive,
            (_, false)    => StorageKind.Ssd,
            _             => StorageKind.Unknown,
        };
    }

    private static double? DedicatedMemoryGb(string? driverKey)
    {
        if (driverKey is null) return null;
        using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Class\{driverKey}");
        return key?.GetValue("HardwareInformation.qwMemorySize") is long bytes && bytes > 0
            ? Math.Round(bytes / (1024.0 * 1024 * 1024), 1)
            : null;
    }

    /// <summary>Names of the devices of one class that are plugged in and present right now.</summary>
    private static List<(string Name, string? DriverKey)> PresentDevices(string classGuid)
    {
        const uint ByClass = 0x200, PresentOnly = 0x100;
        var found = new List<(string, string?)>();
        if (CM_Get_Device_ID_List_Size(out uint length, classGuid, ByClass | PresentOnly) != 0 || length < 2)
            return found;
        var buffer = new char[length];
        if (CM_Get_Device_ID_List(classGuid, buffer, length, ByClass | PresentOnly) != 0) return found;

        foreach (string id in new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Enum\{id}");
            string? name = (key?.GetValue("FriendlyName") ?? key?.GetValue("DeviceDesc")) as string;
            // Driver-supplied names look like "@oem12.inf,%key%;Real name".
            name = name?[(name.LastIndexOf(';') + 1)..].Trim();
            if (!string.IsNullOrEmpty(name)) found.Add((name, key?.GetValue("Driver") as string));
        }
        return found;
    }

    // ── Displays ───────────────────────────────────────────────────────────

    /// <summary>
    /// Every active screen, with the built-in one first. Each screen's size, color
    /// and refresh rate are matched by device path, so data never lands on the wrong one.
    /// </summary>
    public static List<DisplayInfo> ReadDisplays()
    {
        const uint ActiveOnly = 0x2, DynamicRefreshAware = 0x40;
        // Windows 10 doesn't know the second flag, so fall back to asking without it.
        var paths = QueryPaths(ActiveOnly | DynamicRefreshAware) ?? QueryPaths(ActiveOnly) ?? [];

        var displays = new List<DisplayInfo>();
        foreach (var path in paths)
            Try(() => { if (ReadDisplay(path) is { } display) displays.Add(display); });
        return displays.OrderByDescending(d => d.IsBuiltIn == true).ToList();
    }

    private static DISPLAYCONFIG_PATH_INFO[]? QueryPaths(uint flags)
    {
        if (GetDisplayConfigBufferSizes(flags, out uint pathCount, out uint modeCount) != 0) return null;
        var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
        return QueryDisplayConfig(flags, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) == 0
            ? paths[..(int)pathCount] : null;
    }

    private static DisplayInfo? ReadDisplay(DISPLAYCONFIG_PATH_INFO path)
    {
        var target = new DISPLAYCONFIG_TARGET_DEVICE_NAME
            { Header = Header<DISPLAYCONFIG_TARGET_DEVICE_NAME>(2, path.Target.AdapterId, path.Target.Id) };
        if (DisplayConfigGetDeviceInfo(ref target) != 0) return null;

        var info = ReadEdid(target.DevicePath) is { } edid ? DisplayLogic.ParseEdid(edid) : new DisplayInfo();
        info.IsBuiltIn = target.OutputTechnology is 0x80000000 or 6 or 11 or 13; // internal, LVDS, embedded DisplayPort / UDI
        if (!string.IsNullOrWhiteSpace(target.FriendlyName)) info.MonitorName = target.FriendlyName.Trim();
        // The refresh range in the EDID is a signal limit, not what Windows offers.
        info.MinRefreshHz = info.MaxRefreshHz = null;

        var source = new DISPLAYCONFIG_SOURCE_DEVICE_NAME
            { Header = Header<DISPLAYCONFIG_SOURCE_DEVICE_NAME>(1, path.Source.AdapterId, path.Source.Id) };
        if (DisplayConfigGetDeviceInfo(ref source) == 0) ReadModes(info, source.GdiName);

        // With "Dynamic" refresh on, Windows reports the lower rate but speeds up by itself when needed.
        const uint DynamicRefresh = 0x10;
        if ((path.Flags & DynamicRefresh) != 0 && info.MaxRefreshHz is int most) info.RefreshRate = most;

        var color = new DISPLAYCONFIG_ADVANCED_COLOR_INFO
            { Header = Header<DISPLAYCONFIG_ADVANCED_COLOR_INFO>(9, path.Target.AdapterId, path.Target.Id) };
        if (DisplayConfigGetDeviceInfo(ref color) == 0)
        {
            bool supported = (color.Flags & 1) != 0, wideColorOnly = (color.Flags & 4) != 0;
            info.HdrSupported = info.HdrSupported == true || (supported && !wideColorOnly);
        }

        return info;
    }

    private static void ReadModes(DisplayInfo info, string gdiName)
    {
        const int CurrentMode = -1;
        var mode = new DEVMODE { Size = (ushort)Marshal.SizeOf<DEVMODE>() };
        if (!EnumDisplaySettings(gdiName, CurrentMode, ref mode)) return;
        // Portrait screens report swapped sides; pixel density does not care which is which.
        info.ResolutionWidth  = (int)mode.Width;
        info.ResolutionHeight = (int)mode.Height;
        if (mode.Frequency > 1) info.RefreshRate = mode.Frequency;

        uint best = mode.Frequency, width = mode.Width, height = mode.Height;
        for (int i = 0; EnumDisplaySettings(gdiName, i, ref mode); i++)
            if (mode.Width == width && mode.Height == height) best = Math.Max(best, mode.Frequency);
        if (best > 1) info.MaxRefreshHz = (int)best;
    }

    private static byte[]? ReadEdid(string devicePath)
    {
        // \\?\DISPLAY#SHP14B3#4&2d731249&0&UID8388688#{guid}  →  DISPLAY\SHP14B3\4&2d731249&0&UID8388688
        string[] parts = devicePath.Split('#');
        if (parts.Length < 3) return null;
        using var key = Registry.LocalMachine.OpenSubKey(
            $@"SYSTEM\CurrentControlSet\Enum\DISPLAY\{parts[1]}\{parts[2]}\Device Parameters");
        return key?.GetValue("EDID") as byte[];
    }

    private static DISPLAYCONFIG_HEADER Header<T>(uint type, LUID adapter, uint id) where T : struct =>
        new() { Type = type, Size = (uint)Marshal.SizeOf<T>(), AdapterId = adapter, Id = id };

    // ── Win32 plumbing ─────────────────────────────────────────────────────

    private const uint IoctlQueryProperty   = 0x2D1400;
    private const uint IoctlGetDeviceNumber = 0x2D1080;
    private const uint IoctlGetGeometry     = 0x0700A0;

    private static void Try(Action read)
    {
        try { read(); } catch { /* leave this value unknown */ }
    }

    private static SafeFileHandle OpenDevice(string path)
    {
        const uint ShareReadWrite = 3, OpenExisting = 3;
        return CreateFile(path, 0, ShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
    }

    private static byte[]? QueryProperty(SafeFileHandle device, int propertyId, int minimumBytes)
    {
        var query = new byte[12];
        BinaryPrimitives.WriteInt32LittleEndian(query, propertyId);
        return Query(device, IoctlQueryProperty, query, minimumBytes);
    }

    private static byte[]? Query(SafeFileHandle device, uint code, byte[] input, int minimumBytes)
    {
        var output = new byte[1024];
        return DeviceIoControl(device, code, input, (uint)input.Length, output, (uint)output.Length, out uint got, IntPtr.Zero)
            && got >= minimumBytes ? output : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint Length, MemoryLoad;
        public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public ushort SpecVersion, DriverVersion, Size, DriverExtra;
        public uint Fields;
        public int PositionX, PositionY;
        public uint DisplayOrientation, DisplayFixedOutput;
        public short Color, Duplex, YResolution, TTOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
        public ushort LogPixels;
        public uint BitsPerPel, Width, Height, DisplayFlags, Frequency;
        public uint IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID { public uint Low; public int High; }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_SOURCE { public LUID AdapterId; public uint Id, ModeIndex, StatusFlags; }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_TARGET
    {
        public LUID AdapterId;
        public uint Id, ModeIndex, OutputTechnology, Rotation, Scaling, RefreshNumerator, RefreshDenominator, ScanLineOrdering;
        public int Available;
        public uint StatusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_PATH_INFO { public DISPLAYCONFIG_SOURCE Source; public DISPLAYCONFIG_TARGET Target; public uint Flags; }

    [StructLayout(LayoutKind.Sequential, Size = 64)]
    private struct DISPLAYCONFIG_MODE_INFO { public uint InfoType; }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_HEADER { public uint Type, Size; public LUID AdapterId; public uint Id; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
    {
        public DISPLAYCONFIG_HEADER Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string GdiName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
    {
        public DISPLAYCONFIG_HEADER Header;
        public uint Flags, OutputTechnology;
        public ushort ManufacturerId, ProductId;
        public uint ConnectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string FriendlyName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DevicePath;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_ADVANCED_COLOR_INFO
    {
        public DISPLAYCONFIG_HEADER Header;
        public uint Flags, ColorEncoding, BitsPerChannel;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetLogicalProcessorInformationEx(int relationship, byte[]? buffer, ref uint length);

    [DllImport("powrprof.dll")]
    private static extern int PowerDeterminePlatformRoleEx(uint version);

    [DllImport("kernel32.dll")]
    private static extern bool GetPhysicallyInstalledSystemMemory(out ulong kilobytes);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX status);

    [DllImport("kernel32.dll")]
    private static extern uint GetSystemFirmwareTable(uint provider, uint table, byte[]? buffer, uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, uint inputSize, byte[] output, uint outputSize, out uint returned, IntPtr overlapped);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_ID_List_SizeW")]
    private static extern int CM_Get_Device_ID_List_Size(out uint length, string filter, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_ID_ListW")]
    private static extern int CM_Get_Device_ID_List(string filter, char[] buffer, uint length, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplaySettingsW")]
    private static extern bool EnumDisplaySettings(string device, int mode, ref DEVMODE devMode);

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);

    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] DISPLAYCONFIG_PATH_INFO[] paths, ref uint modeCount, [Out] DISPLAYCONFIG_MODE_INFO[] modes, IntPtr topology);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME request);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME request);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_ADVANCED_COLOR_INFO request);
}
