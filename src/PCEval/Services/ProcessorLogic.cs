using System.Text.RegularExpressions;
using PCEval.Models;

namespace PCEval.Services;

/// <summary>
/// Works out how fast a processor is from the name Windows reports.
/// Chips are listed by family and generation rather than one by one, so nearly
/// every PC from the last ten years gets a real answer.
/// </summary>
public static class ProcessorLogic
{
    /// <summary>
    /// One processor family. Speeds are rounded Geekbench 6 averages for the mid-range chip
    /// (Core i5, Core Ultra 5, Ryzen 5). A "tier" group in the pattern scales them for 3, 7 and 9.
    /// Last fitted in December 2026 to the averages that Notebookcheck and EveryMac publish.
    /// </summary>
    private record Family(string Pattern, int Single, int Multi, int? Year, int NpuTops = 0, bool IsEstimate = false);

    private const string Ultra  = @"ultra x?(?<tier>[3579]) ";
    private const string Core   = @"i(?<tier>[3579])[- ]";
    private const string Ryzen  = @"ryzen (?<tier>[3579]) (?:pro )?";
    private const string RyzenAi = @"ryzen ai (?<tier>[3579]) (?:pro |hx |h )*p?";

    // Checked top to bottom; the first match wins, so specific patterns come before general ones.
    private static readonly Family[] Families =
    [
        // ── Intel Core Ultra (the first digit is the series) ──────────────
        new(Ultra + @"1\d\dh",    2280, 11100, 2023, 11),
        new(Ultra + @"1\d\du",    2130,  8700, 2023, 11),
        new(@"ultra 5 2\d\dv",    2590, 10100, 2024, 40),
        new(Ultra + @"2\d\dv",    2600,  9200, 2024, 47),
        new(Ultra + @"2\d\du",    2390,  9200, 2025, 12),
        new(Ultra + @"2\d\dhx",   2850, 14400, 2025, 13),
        new(Ultra + @"2\d\dh",    2720, 12900, 2025, 13),
        new(Ultra + @"2\d\d",     2990, 17300, 2024, 13),
        new(@"ultra 5 3[23]2",    2520,  8100, 2026, 46), // two cores fewer
        new(Ultra + @"3\d\dh",    2750, 13500, 2026, 50),
        new(Ultra + @"3\d\d",     2580,  9500, 2026, 48),
        new(Ultra + @"[4-9]\d\d", 2780, 12000, null, IsEstimate: true),
        new(@"arc g3",            2630, 13400, 2026, 46), // handhelds

        // ── Intel Core without "Ultra" (2024 on) and the low-power N chips ─
        new(@"core 3 304",                         2420,  6200, 2026, 16), // one fast core instead of two
        new(@"core [357] 3\d\d",                   2560,  7700, 2026, 16),
        new(@"core (?<tier>[3579]) [12]\d\dh",     2460,  9900, 2025),
        new(@"core (?<tier>[3579]) [12]\d\du",     2430,  7900, 2024),
        new(@"\bn30\d\b",                          1290,  4600, 2023),
        new(@"\bn35\d\b",                          1340,  4800, 2025),
        new(@"\bn(?:150|250)\b",                   1240,  2900, 2025),
        new(@"\bn(?:50|95|97|100|200)\b",          1200,  3000, 2023),
        new(@"\bu300\b",                           2040,  4400, 2023),

        // ── Intel Core i3 to i9 (the first one or two digits are the generation) ─
        new(Core + @"14\d{3}hx",       2620, 13200, 2024),
        new(Core + @"14\d{3}k",        2860, 16300, 2023),
        new(Core + @"14\d{3}",         2560, 11700, 2024),
        new(Core + @"13\d{3}hx",       2470, 12300, 2023),
        new(Core + @"13\d{3}h",        2420, 10200, 2023),
        new(Core + @"13\d\dp",         2400,  9300, 2023),
        new(Core + @"13\d\du",         2360,  7800, 2023),
        new(Core + @"13\d{3}k",        2790, 15800, 2022),
        new(Core + @"13\d{3}",         2520, 11700, 2023),
        new(Core + @"12\d{3}hx",       2340, 10400, 2022),
        new(Core + @"12\d{3}h",        2260,  9700, 2022),
        new(Core + @"12\d\dp",         2240,  8700, 2022),
        new(Core + @"12\d\du",         2120,  6900, 2022),
        new(Core + @"12\d{3}k",        2550, 13100, 2021),
        new(Core + @"12\d{3}",         2370, 10200, 2022),
        new(Core + @"(?:113\d\dh|11\d\dg\d)", 1870, 5500, 2020),
        new(Core + @"11\d{3}h",        2050,  7500, 2021),
        new(Core + @"11\d{3}",         2130,  8400, 2021),
        new(Core + @"10\d{3}h",        1580,  5600, 2020),
        new(Core + @"10\d\dn?g\d",     1440,  4200, 2019),
        new(Core + @"10\d{3}[uy]",     1400,  3800, 2019),
        new(Core + @"10\d{3}",         1630,  7000, 2020),
        new(Core + @"9\d{3}h",         1460,  5000, 2019),
        new(Core + @"9\d{3}",          1540,  5900, 2018),
        new(Core + @"8\d{3}h",         1410,  4700, 2018),
        new(Core + @"8\d{3}[uyg]",     1280,  3900, 2017),
        new(Core + @"8\d{3}",          1530,  5800, 2017),
        new(Core + @"7\d{3}h",         1230,  3500, 2017),
        new(Core + @"7(?:\d{3}[uy]|y)", 1040, 2000, 2016),
        new(Core + @"7\d{3}",          1350,  4000, 2017),
        new(Core + @"6\d{3}h",         1080,  3000, 2015),
        new(Core + @"6\d{3}[uy]",       960,  1850, 2015),
        new(Core + @"6\d{3}",          1150,  3500, 2015),
        new(Core + @"5\d{3}",           820,  1500, 2015),
        new(Core + @"4\d{3}[uymh]",      850,  1900, 2013),
        new(Core + @"4\d{3}",          1200,  3800, 2013),
        new(Core + @"[23]\d{3}[uymq]",   620,  1500, 2012),
        new(Core + @"[23]\d{3}",        950,  3000, 2012),

        // ── Intel budget and older chips ──────────────────────────────────
        new(@"\b[nj]45\d\d\b|\bn6211\b",           490,   850, 2021),
        new(@"\b[nj](?:5095a?|51\d\d|6\d{3})\b",   640,  1700, 2021),
        new(@"\b[nj][2-5]\d{3}\b|\batom\b",        400,   850, 2018),
        new(@"core m\b|\bm[357]-\d",               880,  1650, 2016),
        new(@"\bi[35]-l1\dg\d",                    680,  1100, 2020),
        new(@"pentium (?:gold )?85",              2000,  4700, 2022),
        new(@"pentium gold 75",                   1550,  3100, 2020),
        new(@"celeron 73",                         640,  1600, 2022),
        new(@"pentium gold g7|celeron g69",       1650,  3000, 2022),
        new(@"(?:pentium|celeron)(?: gold)? g\d", 1000,  2000, null, IsEstimate: true),
        new(@"pentium|celeron",                    550,  1000, null, IsEstimate: true),
        new(@"core ?2 (?:duo|quad)",               350,   700, 2008),

        // ── AMD Ryzen AI ──────────────────────────────────────────────────
        new(@"ryzen ai max\+? (?:pro )?(?:39[25]|49\d)", 2940, 17600, 2025, 50),
        new(@"ryzen ai max (?:pro )?[34]80", 2820, 11200, 2025, 50), // six cores
        new(@"ryzen ai max",         2880, 15300, 2025, 50),
        new(@"ryzen ai 5 (?:pro |h )*[34]30", 2530, 7800, 2025, 50), // two cores fewer
        new(@"ryzen ai [57] (?:pro |h )*p?4(?:35|40|45)\b", 2600, 10100, 2026, 50), // six cores
        new(RyzenAi + @"4\d\d",      2690, 11000, 2026, 50),
        new(RyzenAi + @"3\d\d",      2680, 11000, 2024, 50),
        new(RyzenAi + @"[5-9]\d\d",  2850, 12000, null, IsEstimate: true),
        new(@"ryzen ai z2",          2790, 12600, 2025, 50),

        // ── AMD Ryzen laptop and handheld chips ───────────────────────────
        new(Ryzen + @"4[34]9\b",             2710, 11500, 2026), // sold without the NPU
        new(@"ryzen (?:(?<tier>[3579]) h 2\d\d|(?<tier>[3579]) (?:pro )?2(?:0\d|1\d|2[0-5]|49|53))\b", 2440, 9000, 2025), // no NPU
        new(Ryzen + @"2\d\d\b",              2470,  9600, 2025, 16),
        new(Ryzen + @"1\d\d\b",              1960,  6900, 2025),
        new(@"ryzen [35] (?:pro )?[1-4]0\b", 1380,  4300, 2025),
        new(Ryzen + @"9\d{3}hx",             2950, 14400, 2025),
        new(Ryzen + @"8\d{3}hx",             2600, 11900, 2025),
        new(Ryzen + @"(?:8[45]40u|8745h)",   2400,  9000, 2024),
        new(Ryzen + @"8\d4\d[uh]",           2460,  9900, 2024, 16),
        new(Ryzen + @"7\d45hx",              2660, 12200, 2023),
        new(Ryzen + @"7[689]4\d[uhs]",       2460, 10000, 2023, 10),
        new(Ryzen + @"7\d4\d[uh]",           2380,  8400, 2023),
        new(Ryzen + @"7\d3\d[uh]",           1890,  7000, 2023),
        new(@"ryzen [35] (?:pro )?7\d2\d[uc]", 1340, 4200, 2022),
        new(Ryzen + @"6\d{3}[uhz]",          1940,  7900, 2022),
        new(Ryzen + @"5[357]00u",            1490,  4900, 2021),
        new(Ryzen + @"5\d{3}[uh]",           1830,  6900, 2021),
        new(Ryzen + @"4\d{3}[uh]",           1500,  5900, 2020),
        new(Ryzen + @"microsoft surface",    1480,  5600, 2021),
        new(Ryzen + @"3\d{3}[uh]",           1080,  3100, 2019),
        new(Ryzen + @"2\d{3}[uh]",           1000,  2700, 2018),
        new(@"ryzen z1 extreme",             2530, 11300, 2023),
        new(@"ryzen z1",                     2330,  8800, 2023),
        new(@"ryzen z2 extreme",             2780, 12100, 2025),
        new(@"ryzen z2 a\b",                 1330,  4000, 2025),
        new(@"ryzen z2 go",                  1640,  5700, 2025),
        new(@"ryzen z2",                     2450, 10800, 2025),

        // ── AMD desktop and older chips ───────────────────────────────────
        new(Ryzen + @"9\d{3}",       3220, 15200, 2024),
        new(Ryzen + @"8[67]00g",     2570, 10800, 2024, 16),
        new(Ryzen + @"8\d{3}",       2600,  9900, 2024),
        new(Ryzen + @"7\d{3}",       2780, 13200, 2022),
        new(Ryzen + @"5\d{3}",       2040,  8500, 2020),
        new(Ryzen + @"[23][24]00g",  1220,  3900, 2019),
        new(Ryzen + @"[34]\d{3}",    1690,  7800, 2019),
        new(Ryzen + @"2\d{3}",       1220,  5400, 2018),
        new(Ryzen + @"1\d{3}",       1140,  4900, 2017),
        new(@"threadripper (?:pro )?[12]\d{3}", 1250, 11000, 2017),
        new(@"threadripper (?:pro )?3\d{3}",    1700, 17000, 2020),
        new(@"threadripper (?:pro )?5\d{3}",    2100, 21000, 2022),
        new(@"threadripper",         2750, 26000, null, IsEstimate: true),
        new(@"athlon (?:pro )?(?:silver|gold)", 1090, 2050, 2020),
        new(@"athlon",                800,  1700, null, IsEstimate: true),
        new(@"\bamd 30[12]\d",        740,  1300, 2020),
        new(@"\ba(?:4|6|8|9|10|12)-\d", 490,  700, 2016),
        new(@"\bfx-\d",               600,  2200, 2012),

        // ── ARM chips: Qualcomm, Microsoft SQ and NVIDIA ──────────────────
        new(@"snapdragon.*(?:x2e\D?(?:8[89]|9\d)|x2 elite extreme)", 3930, 21400, 2026, 80), // 18 cores
        new(@"snapdragon.*(?:x2e|x2 elite)",      3700, 15900, 2026, 80),
        new(@"snapdragon.*x2p\D?4",               3230, 12000, 2026, 80),
        new(@"snapdragon.*(?:x2p|x2 plus)",       3070, 13600, 2026, 80),
        new(@"snapdragon.*x1e\D?8",               2820, 14400, 2024, 45),
        new(@"snapdragon.*(?:x1e|x elite)",       2550, 14200, 2024, 45),
        new(@"snapdragon.*x1p\D?4",               2400, 11400, 2024, 45),
        new(@"snapdragon.*(?:x1p|x plus)",        2440, 13200, 2024, 45),
        new(@"snapdragon x2\b",                   3100, 11500, 2026, 80),
        new(@"snapdragon x[3-9]",                 3900, 16000, null, IsEstimate: true),
        new(@"snapdragon x\b",                    2130, 10600, 2025, 45),
        new(@"snapdragon c\b|snapdragon.*\bc1-\d", 1010,  3040, 2026, 12),
        new(@"microsoft sq3|8cx gen 3",           1550,  6100, 2022, 15),
        new(@"microsoft sq[12]|8cx",               960,  3400, 2020),
        new(@"microsoft sq|snapdragon",            650,  1800, null, IsEstimate: true),
        new(@"rtx spark|nvidia n1",               3050, 19500, 2026, 52),

        // ── Apple, for the Mac comparison ─────────────────────────────────
        new(@"apple m6 10-core",       4560, 18700, 2026),
        new(@"apple m6\b",             4600, 20800, 2026),
        new(@"apple m5 ultra 30-core", 4290, 36400, 2026),
        new(@"apple m5 ultra",         4320, 38400, 2026),
        new(@"apple m5 max",           4300, 29200, 2026),
        new(@"apple m5 pro 15-core",   4220, 25800, 2026),
        new(@"apple m5 pro",           4230, 28400, 2026),
        new(@"apple m5\b",             4170, 16900, 2025),
        new(@"apple a18 pro",          3490,  8700, 2024),
        new(@"apple m4 max",   3990, 24700, 2024),
        new(@"apple m4 pro",   3880, 21500, 2024),
        new(@"apple m4\b",     3750, 14600, 2024),
        new(@"apple m3 ultra", 3200, 27800, 2025),
        new(@"apple m3 max",   3100, 19800, 2023),
        new(@"apple m3 pro",   3130, 15100, 2023),
        new(@"apple m3\b",     3080, 12000, 2023),
        new(@"apple m2 ultra", 2760, 21900, 2023),
        new(@"apple m2 max",   2740, 14800, 2023),
        new(@"apple m2 pro",   2650, 14000, 2023),
        new(@"apple m2\b",     2600, 10000, 2022),
        new(@"apple m1 ultra", 2420, 18800, 2022),
        new(@"apple m1 (?:max|pro)", 2390, 12500, 2021),
        new(@"apple m1\b",     2350,  8600, 2020),
    ];
    /// <summary>
    /// Speed of a processor, or null when there is no name and no core count to go on.
    /// Names we don't recognize get an estimate from their core count, never a blank.
    /// </summary>
    public static ProcessorSpeed? Rate(string? model, int? cores = null)
    {
        if (!string.IsNullOrWhiteSpace(model))
        {
            string name = Regex.Replace(RemoveMarks(model).ToLowerInvariant(), @"\s+", " ");
            foreach (var family in Families)
            {
                var match = Regex.Match(name, family.Pattern);
                if (!match.Success) continue;
                var (single, multi) = match.Groups["tier"].Value switch
                {
                    "3" => (0.95, 0.72),
                    "7" => (1.06, 1.20),
                    "9" => (1.09, 1.35),
                    _   => (1.0, 1.0),
                };
                return new ProcessorSpeed((int)(family.Single * single), (int)(family.Multi * multi),
                    family.Year, family.NpuTops, family.IsEstimate);
            }
        }

        if (cores is not > 0) return null;
        int guess = cores switch { <= 2 => 700, <= 4 => 1300, <= 6 => 1700, _ => 2300 };
        return new ProcessorSpeed(guess, (int)(guess * (1 + 0.55 * (Math.Min(cores.Value, 14) - 1))), null, 0, IsEstimate: true);
    }

    /// <summary>True for chips that run most Windows apps through translation.</summary>
    public static bool IsArm(string? model) =>
        model is not null && Regex.IsMatch(model, @"snapdragon|qualcomm|microsoft sq|nvidia", RegexOptions.IgnoreCase);

    public static bool IsApple(string? model) => model?.StartsWith("Apple", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>"11th Gen Intel(R) Core(TM) i7-1185G7 @ 3.00GHz" becomes "Intel Core i7-1185G7".</summary>
    public static string CleanName(string model)
    {
        string name = RemoveMarks(model);
        name = Regex.Replace(name, @"^\d+th Gen |\s+@.*$|\s+(?:w/|with|radeon) .*$|\s+- .*$|\s+\(\d.*$|\s+\d+-Cores?\b|\s+(?:CPU|Processor)\b", "",
            RegexOptions.IgnoreCase);
        return Regex.Replace(name, @"\s+", " ").Trim();
    }

    internal static string RemoveMarks(string name) =>
        Regex.Replace(name, @"\s?\((?:r|tm|c)\)|[®™]", "", RegexOptions.IgnoreCase).Trim();
}
