using System.Text.RegularExpressions;
using PCEval.Models;

namespace PCEval.Services;

/// <summary>Works out how fast a graphics chip is from the name Windows reports.</summary>
public static class GraphicsLogic
{
    /// <summary>
    /// Speeds are rounded 3DMark Time Spy graphics scores, last fitted in December 2026 to the
    /// averages Notebookcheck publishes. Checked top to bottom; the first match wins.
    /// </summary>
    private static readonly (string Pattern, int Speed)[] Chips =
    [
        // ── NVIDIA GeForce. From the 30 series on, laptop chips say so in their name ─
        (@"rtx spark|nvidia n1", 12700),
        (@"rtx 5090 laptop", 24500), (@"rtx 5080 laptop", 21500), (@"rtx 5070 ti laptop", 17000), (@"rtx 5070 laptop", 13600),
        (@"rtx 5060 laptop", 12100), (@"rtx 5050 laptop", 8900),
        (@"rtx 4090 laptop", 21300), (@"rtx 4080 laptop", 18400), (@"rtx 4070 laptop", 12000), (@"rtx 4060 laptop", 10300), (@"rtx 4050 laptop", 8100),
        (@"rtx 3080 ti laptop", 12300), (@"rtx 3080 laptop", 10800), (@"rtx 3070 ti laptop", 10500), (@"rtx 3070 laptop", 9600), (@"rtx 3060 laptop", 8200),
        (@"rtx 3050 ti laptop", 5200), (@"rtx 3050 (?:\dgb )?laptop", 4600),
        (@"geforce rtx [6-9]0\d0", 18000), // newer than this list
        (@"rtx [345]0[89]0", 25000), (@"rtx [45]070", 21000), (@"rtx 3070|rtx [45]060 ti", 13800),
        (@"rtx 5060", 13700), (@"rtx 5050", 9500), (@"rtx 4060", 10400), (@"rtx 3060 ti", 11700), (@"rtx 3060", 8600), (@"rtx 3050", 5700),
        (@"rtx 2080 ti", 14000), (@"rtx 2080", 10000), (@"rtx 2070 super", 8800), (@"rtx 2070", 7700), (@"rtx 2060", 6200), (@"rtx 2050", 3200),
        (@"gtx 1660", 5700), (@"gtx 1650 super", 4600), (@"gtx 16[35]0", 3400),
        (@"gtx 1080 ti", 9400), (@"gtx 1080", 6900), (@"gtx 1070", 5500), (@"gtx 1060", 3600), (@"gtx 1050 ti", 2300), (@"gtx 1050", 1650),
        (@"gtx 980 ti", 5000), (@"gtx 9[78]0", 3300), (@"gtx (?:9[56]|[678]\d)\d", 1200), (@"gt 1030", 1100), (@"\bgt \d{3}", 250),
        (@"mx5[57]0", 2600), (@"mx450", 1900), (@"mx350", 1350), (@"mx(?:[12]50|330)", 1080), (@"mx[12][13]0", 600), (@"geforce \d{3}m", 560),

        // ── NVIDIA workstation ────────────────────────────────────────────
        (@"rtx pro [56]\d{3}", 23000), (@"rtx pro [34]\d{3}", 15500), (@"rtx pro [12]\d{3}", 9300), (@"rtx pro \d{3}", 6100),
        (@"rtx [456]\d{3} ada", 15500), (@"rtx 3500 ada", 12800), (@"rtx [23]000 ada", 8200), (@"rtx \d{3,4} ada", 5700),
        (@"rtx a[456]\d{3}", 10300), (@"rtx a3\d{3}", 7300), (@"rtx a2\d{3}", 5100), (@"rtx a1\d{3}", 4300), (@"rtx a\d{3}", 3000),
        (@"quadro rtx [568]", 9500), (@"quadro rtx", 6300), (@"\bt(?:1[02]00|2000)", 3400), (@"\bt600", 2600), (@"\bt[45]\d0", 1850),
        (@"quadro p[345]\d{3}", 4000), (@"quadro p2\d{3}", 2050), (@"quadro p1\d{3}", 1500), (@"quadro", 900),

        // ── AMD Radeon cards ("M" and "S" are laptop versions) ────────────
        (@"rx 90[78]0", 27000), (@"rx 90\d0", 16000),
        (@"rx 79\d0", 22000), (@"rx 78\d0", 18500), (@"rx 7700s", 10200), (@"rx 77\d0", 16500), (@"rx 7\d{3}", 9400),
        (@"rx 68\d0m", 11400), (@"rx 6800s", 9000), (@"rx 6[89]\d0", 17500), (@"rx 6700[ms]", 8800), (@"rx 67\d0", 12600),
        (@"rx 66\d0 xt", 9700), (@"rx 66\d0", 7900), (@"rx 6\d{3}", 4500),
        (@"rx 57\d0", 8400), (@"rx 5600m", 5900), (@"rx 5600", 7700), (@"rx 5[35]00", 4200),
        (@"rx ?[45][789]0", 3900), (@"rx ?[45]60", 1750), (@"rx ?(?:550|640)", 1150), (@"rx ?540", 790),
        (@"radeon vii$", 8800), (@"rx vega(?: (?:56|64))?$", 6800), (@"rx vega m", 2500),
        (@"radeon pro w[67]\d{3}", 12000), (@"radeon pro vega (?:56|64)", 5500), (@"radeon pro vega", 2400), (@"radeon pro 5[356]00m", 3300), (@"radeon pro", 1150),
        (@"radeon r9 (?:29|39|fury|nano)", 4200), (@"radeon r9 m", 1100), (@"radeon r9", 2200), (@"radeon r7 [23]\d\d", 1450),
        (@"radeon (?:540x?|6[23]\d)", 790), (@"radeon 5[0-3]\d", 430),

        // ── AMD graphics built into the processor ─────────────────────────
        (@"806[05]s", 11100), (@"8050s", 9500), (@"8040s", 4000), (@"890m", 3400), (@"880m", 3300), (@"860m", 2550), (@"840m", 1400), (@"820m", 800),
        (@"780m", 2800), (@"760m", 2280), (@"740m", 1530), (@"680m", 2300), (@"660m", 1530), (@"610m", 650),
        (@"vega (?:9|1[01])", 800), (@"vega 3", 390), (@"vega", 690), (@"radeon r7", 400), (@"radeon r\d", 260),

        // ── Intel ─────────────────────────────────────────────────────────
        (@"b390", 6600), (@"arc b3\d0", 6000), (@"arc (?:pro )?b\d", 13500),
        (@"arc (?:pro )?a7\d0m", 9700), (@"arc (?:pro )?a7\d0", 13000), (@"arc (?:pro )?a5\d0m", 5800), (@"arc (?:pro )?a5\d0", 10900),
        (@"arc (?:pro )?a(?:370|3[18]0)", 3800), (@"arc (?:pro )?a\d", 3100),
        (@"140v", 4050), (@"130v", 3400), (@"140t", 3850), (@"130t", 2400), (@"arc", 3200),
        (@"iris xe max", 1750), (@"iris xe", 1450), (@"iris plus graphics 6", 520), (@"iris plus", 740), (@"iris", 500),
        (@"uhd graphics 6[01]\d", 180), (@"uhd graphics 6\d\d", 400), (@"uhd", 750), (@"hd graphics 6[23]0", 340), (@"hd graphics", 230),
        (@"intel graphics", 1900),

        // ── Qualcomm ──────────────────────────────────────────────────────
        (@"x2-9\d", 3700), (@"x2-8\d|x2e", 2650), (@"x2-\d\d|x2p", 1380), (@"x1-45|x1p\D?4|x126", 930), (@"adreno x1|x1e|x1p", 1850), (@"adreno 6[0-4]\d", 300), (@"adreno", 650),

        // ── Apple. Macs can't run Time Spy, so this is their Steel Nomad Light score times 1.05,
        // which is how the two tests relate on chips that run both ─────────
        (@"apple a18 pro", 1900), (@"apple m5 8-core", 4600), (@"apple m5 10-core", 5300), (@"apple m6 10-core", 6100), (@"apple m6 12-core", 7300),
        (@"apple m5 pro 16-core", 9000), (@"apple m5 pro 20-core", 10500), (@"apple m5 max 32-core", 16000), (@"apple m5 ultra 64-core", 21600),
    ];

    // Some names say nothing about speed, so the processor has to tell these apart.
    private static readonly (string Graphics, string Processor, int Speed)[] SharedNames =
    [
        (@"radeon graphics$", @"ryzen (?:ai )?z(?:1 extreme|2(?! (?:go|a)\b))", 2800),
        (@"radeon graphics$", @"ryzen z2 go|ryzen [79] .*(?:6\d{3}|7\d35)", 2300),
        (@"radeon graphics$", @"ryzen z[12]|ryzen [35] .*(?:6\d{3}|7\d35)", 1530),
        (@"radeon graphics$", @"ryzen \d .*(?:7\d2\d|[79]\d{3}x)", 700),
        (@"radeon graphics$", @"", 1080),
        (@"^intel (?:uhd )?graphics$", @"\b[nj]\d{4}\b", 180),                      // Celeron and Pentium N
        (@"^intel (?:uhd )?graphics$", @"\bn\d{2,3}\b", 390),                       // N100 and its relatives
        (@"^intel graphics$", @"core 3 304", 750),
        (@"^intel graphics$", @"core [357] 3\d\d|ultra 5 3[23]2", 1400),            // two graphics cores
        (@"^intel graphics$", @"ultra \d 3\d\d", 2900),                             // four, one generation newer
    ];

    /// <summary>Speed of a graphics chip, or null when nothing useful is known about it.</summary>
    /// <param name="processor">Processor name. Some built-in graphics are only named "AMD Radeon Graphics" or "Intel Graphics".</param>
    public static int? Rate(GpuInfo gpu, string? processor = null)
    {
        string name = Clean(gpu.Name).ToLowerInvariant();
        if (IsVirtual(name)) return null;

        string cpu = ProcessorLogic.RemoveMarks(processor ?? "").ToLowerInvariant();
        foreach (var (graphics, chip, speed) in SharedNames)
            if (Regex.IsMatch(name, graphics) && Regex.IsMatch(cpu, chip)) return speed;

        // "Max-Q" is NVIDIA's name for a slower version made for thin laptops.
        foreach (var (pattern, speed) in Chips)
            if (Regex.IsMatch(name, pattern)) return name.Contains("max-q") ? (int)(speed * 0.85) : speed;

        // Unknown card: its own memory is the best clue left.
        return gpu.DedicatedMemoryGb switch { >= 12 => 14000, >= 8 => 9000, >= 4 => 4500, _ => null };
    }
    /// <summary>The fastest graphics chip in the PC, which is the one games and editing apps use.</summary>
    public static GpuInfo? Fastest(IEnumerable<GpuInfo> gpus, string? processor = null) =>
        gpus.Where(g => !IsVirtual(g.Name.ToLowerInvariant()))
            .OrderByDescending(g => Rate(g, processor) ?? 0)
            .FirstOrDefault();

    /// <summary>True for a separate graphics card, false for graphics built into the processor.</summary>
    public static bool IsSeparateCard(string name) =>
        Regex.IsMatch(Clean(name), @"nvidia(?! (?:rtx spark|n1))|geforce|\brx ?\d{3}|rx vega(?: (?:56|64))?$|radeon pro|radeon (?:r[579] )?m?\d{3}x?\b|arc (?:pro )?(?:a\d|b[5-9])",
            RegexOptions.IgnoreCase);

    public static string Clean(string name) => Regex.Replace(ProcessorLogic.RemoveMarks(name), @"\s+", " ").Trim();

    // Remote desktop, screen-sharing and fallback drivers aren't real graphics chips.
    private static bool IsVirtual(string lowerName) =>
        Regex.IsMatch(lowerName, @"microsoft (?:basic|remote|indirect)|virtual|displaylink|parsec|citrix|vmware|hyper-v|mirror");
}
