using System.Text.RegularExpressions;
using PCEval.Models;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.Services;

/// <summary>
/// Turns raw hardware details into scores from 1 to 10 and plain-language explanations.
/// The yardstick is a laptop you could buy new in 2026.
/// </summary>
public static class PcScoreLogic
{
    /// <summary>How much each part counts, in percent. The parts people notice every day count most.</summary>
    public static readonly IReadOnlyDictionary<PartKind, int> Weights = new Dictionary<PartKind, int>
    {
        [PartKind.Processor] = 25,
        [PartKind.Memory]    = 20,
        [PartKind.Display]   = 20,
        [PartKind.Graphics]  = 15,
        [PartKind.Storage]   = 10,
        [PartKind.Ai]        = 10,
    };

    // A typical new mid-range laptop in 2026, in Geekbench 6 points.
    private const int TypicalSingle = 2600;
    private const int TypicalMulti  = 10500;

    /// <summary>TOPS an NPU needs before Windows turns on its on-device AI features (Copilot+ PC).</summary>
    private const int WindowsAiTops = 40;

    // ── Words ─────────────────────────────────────────────────────────────

    public static Rating RatingFor(int? score) => score switch
    {
        null => Rating.Unknown,
        >= 9 => Rating.Excellent,
        >= 7 => Rating.Good,
        >= 5 => Rating.Ok,
        >= 3 => Rating.Weak,
        _    => Rating.Poor,
    };

    public static string Word(Rating rating) => rating switch
    {
        Rating.Excellent => "Excellent",
        Rating.Good      => "Good",
        Rating.Ok        => "OK",
        Rating.Weak      => "Weak",
        Rating.Poor      => "Poor",
        _                => "Not checked",
    };

    /// <summary>The everyday name, and the abbreviation people see in reviews and on boxes.</summary>
    public static (string Name, string Abbreviation) NameOf(PartKind kind) => kind switch
    {
        PartKind.Processor => ("Processor", "CPU"),
        PartKind.Graphics  => ("Graphics", "GPU"),
        PartKind.Ai        => ("AI", "NPU"),
        PartKind.Display   => ("Display", ""),
        PartKind.Memory    => ("Memory", "RAM"),
        _                  => ("Storage", ""),
    };

    public static string Explain(PartKind kind) => kind switch
    {
        PartKind.Processor => "The brain of your PC. It decides how fast apps open and how well the PC copes when you do a lot at once.",
        PartKind.Graphics  => "Draws everything on the screen. It matters most for games, 3D and video editing.",
        PartKind.Ai        => "A special chip inside newer processors. It runs AI features on the PC itself, without the internet and without draining the battery.",
        PartKind.Display   => "How sharp, colorful and smooth the picture is.",
        PartKind.Memory    => "Your PC's desk space. The more it has, the more apps and browser tabs you can keep open before things slow down.",
        _                  => "Where Windows, your apps, photos and files are kept.",
    };

    // ── Whole PC ──────────────────────────────────────────────────────────

    /// <param name="viewingDistance">Inches from the screen, or null to assume the usual distance for its size.</param>
    public static PcReport BuildReport(
        ProcessorInfo? processor, DisplayInfo? display, SystemInfo? system, double? viewingDistance = null)
    {
        bool isLaptop = system?.IsPortable == true;
        var gpu = GraphicsLogic.Fastest(system?.Gpus ?? [], processor?.CpuModel);
        int? gpuSpeed = gpu is null ? null : GraphicsLogic.Rate(gpu, processor?.CpuModel);

        var (ai, runsWindowsAi) = ScoreAi(processor, system, gpuSpeed);
        List<PartScore> parts =
        [
            ScoreProcessor(processor, isLaptop),
            ScoreGraphics(gpu, gpuSpeed, isLaptop),
            ai,
            ScoreDisplay(display, viewingDistance),
            ScoreMemory(system),
            ScoreStorage(system),
        ];

        int? score = OverallScore(parts);
        return new PcReport(
            DeviceName(system),
            score,
            OverallHeadline(score, isLaptop ? "laptop" : "PC"),
            score is null ? "Too many parts didn't report their details." : Summarize(parts),
            parts,
            JudgeUses(parts, runsWindowsAi));
    }

    /// <summary>
    /// Weighted average of the parts we could check. Unknown parts are left out rather than
    /// counted as zero, and there is no score at all when less than half could be checked.
    /// </summary>
    private static int? OverallScore(IReadOnlyList<PartScore> parts)
    {
        var known = parts.Where(p => p.Score.HasValue).ToList();
        int weight = known.Sum(p => Weights[p.Kind]);
        if (weight < 50) return null;
        double average = known.Sum(p => p.Score!.Value * Weights[p.Kind]) / (double)weight;
        return (int)Math.Round(average, MidpointRounding.AwayFromZero);
    }

    private static string OverallHeadline(int? score, string device) => RatingFor(score) switch
    {
        Rating.Excellent => $"This is an excellent {device}.",
        Rating.Good      => $"This is a good {device}.",
        Rating.Ok        => $"This is an OK {device}.",
        Rating.Weak      => $"This is a weak {device}.",
        Rating.Poor      => $"This is a poor {device}.",
        _                => $"We couldn't check enough of this {device} to score it.",
    };

    private static string Summarize(IReadOnlyList<PartScore> parts)
    {
        var known = parts.Where(p => p.Score.HasValue).ToList();
        string best  = JoinNames(known.Where(p => p.Score >= 7).OrderByDescending(p => p.Score).Take(2));
        string worst = JoinNames(known.Where(p => p.Score <= 4).OrderBy(p => p.Score).Take(2));
        return (best, worst) switch
        {
            ("", "") => "Decent all round. Nothing stands out, good or bad.",
            (_, "")  => $"Strongest on {best}, with no weak spots.",
            ("", _)  => $"Weakest on {worst}.",
            _        => $"Strongest on {best}. Weakest on {worst}.",
        };
    }

    private static string JoinNames(IEnumerable<PartScore> parts) =>
        string.Join(" and ", parts.Select(p => p.Kind == PartKind.Ai ? "AI" : NameOf(p.Kind).Name.ToLowerInvariant()));

    private static string DeviceName(SystemInfo? system)
    {
        string name = system?.DeviceName ?? "";
        // PCs built from parts often still carry the motherboard maker's placeholder text.
        if (name.Length == 0 || Regex.IsMatch(name, @"o\.?e\.?m\.?|system product|default string|not applicable|undefined", RegexOptions.IgnoreCase))
            return "This PC";

        string maker = (system!.Manufacturer ?? "").Split(' ', ',')[0];
        maker = maker.ToLowerInvariant() switch
        {
            "microsoft"       => "",
            "asustek"         => "ASUS",
            "micro-star"      => "MSI",
            "hewlett-packard" => "HP",
            "lenovo"          => "Lenovo",
            _                 => maker,
        };
        return name.Contains(maker, StringComparison.OrdinalIgnoreCase) ? name : $"{maker} {name}";
    }

    private static PartScore NotChecked(PartKind kind, SpecFact upgrade) =>
        new(kind, null, "This PC didn't report enough to check it, so it isn't counted in the score.", [upgrade]);

    private static SpecFact CanImprove(string answer, string reason) => new("Can I improve it?", answer, reason);

    // ── Processor ─────────────────────────────────────────────────────────

    private static PartScore ScoreProcessor(ProcessorInfo? info, bool isLaptop)
    {
        var upgrade = isLaptop
            ? CanImprove("No", "The processor is built in, so a faster one means a new laptop.")
            : CanImprove("Sometimes", "Some desktops take a faster one. Check your PC maker's support page first.");

        if (ProcessorLogic.Rate(info?.CpuModel, info?.TotalCores) is not { } speed)
            return NotChecked(PartKind.Processor, upgrade);

        int score = ScoreSpeed(speed);
        string headline = RatingFor(score) switch
        {
            Rating.Excellent => "Very fast. Handles demanding work with ease.",
            Rating.Good      => "Fast. Comfortable with everyday work and most big jobs.",
            Rating.Ok        => "Fine for everyday work. Big jobs, like exporting video, take a while.",
            Rating.Weak      => "Slow by today's standards. Best for browsing, email and documents.",
            _                => "Very slow. Even simple tasks will keep you waiting.",
        };

        var facts = new List<SpecFact>
        {
            new("Your chip", info?.CpuModel is { Length: > 0 } model ? ProcessorLogic.CleanName(model) : "Unknown",
                speed.IsEstimate ? "We don't have figures for this exact chip, so this score is our best guess."
                                 : $"First sold around {speed.Year}."),
            new("Everyday speed", Versus(speed.Single, TypicalSingle), "How quickly apps open, pages load and the PC responds."),
            new("Heavy work", Versus(speed.Multi, TypicalMulti), "Exporting video, huge spreadsheets, or lots of apps at once."),
        };
        if (info?.TotalCores is int cores)
        {
            string value = info.PerformanceCores is int fast && info.EfficiencyCores is int light
                ? $"{cores} ({fast} fast, {light} power-saving)" : $"{cores}";
            facts.Add(new("Cores", value, "Cores are like workers: more of them finish big jobs sooner. New laptops usually have 8 or more."));
        }
        if (ProcessorLogic.IsArm(info?.CpuModel))
            facts.Add(new("App support", "Most apps",
                "This is an ARM chip, the kind phones use. Most Windows apps run on it, but some games, older printers and work tools don't."));

        facts.Add(upgrade);
        return new PartScore(PartKind.Processor, score, headline, facts);
    }

    /// <summary>One-core speed counts a little more, because it is what makes a PC feel quick.</summary>
    private static int ScoreSpeed(ProcessorSpeed speed)
    {
        double index = 0.6 * speed.Single / 3000 + 0.4 * speed.Multi / 15000;
        return index switch
        {
            >= 1.15 => 10,
            >= 0.95 => 9,
            >= 0.75 => 8,
            >= 0.60 => 7,
            >= 0.48 => 6,
            >= 0.38 => 5,
            >= 0.28 => 4,
            >= 0.20 => 3,
            >= 0.13 => 2,
            _       => 1,
        };
    }

    private static string Versus(int value, int typical)
    {
        double ratio = value / (double)typical;
        int percent = (int)Math.Round(Math.Abs(ratio - 1) * 20) * 5;
        return percent < 10 ? "About the same as a typical new laptop"
             : $"About {percent}% {(ratio < 1 ? "slower" : "faster")} than a typical new laptop";
    }

    // ── Graphics ──────────────────────────────────────────────────────────

    private static PartScore ScoreGraphics(GpuInfo? gpu, int? speed, bool isLaptop)
    {
        var upgrade = isLaptop
            ? CanImprove("Not usually", "On most laptops the graphics chip is built in.")
            : CanImprove("Usually", "Most desktops take a better graphics card.");
        if (gpu is null || speed is null) return NotChecked(PartKind.Graphics, upgrade);

        int score = speed switch
        {
            >= 17000 => 10,
            >= 11000 => 9,
            >= 8000  => 8,
            >= 5000  => 7,
            >= 3200  => 6,
            >= 2000  => 5,
            >= 1300  => 4,
            >= 700   => 3,
            >= 300   => 2,
            _        => 1,
        };
        string headline = RatingFor(score) switch
        {
            Rating.Excellent => "Plays new games at high settings.",
            Rating.Good      => "Plays most new games well.",
            Rating.Ok        => "Fine for popular and older games. New 3D games need low settings.",
            Rating.Weak      => "Fine for video and everyday use. Not made for new 3D games.",
            _                => "Fine for documents and video. Not for games.",
        };

        bool isCard = GraphicsLogic.IsSeparateCard(gpu.Name);
        var facts = new List<SpecFact>
        {
            new("Your chip", GraphicsLogic.Clean(gpu.Name), (isCard, score) switch
            {
                (true, >= 5)  => "A separate graphics chip, which is what games need.",
                (true, _)     => "A separate graphics chip, but a basic one.",
                (false, >= 7) => "Built into the processor, and unusually fast for that kind.",
                _             => "Built into the processor. It uses little power, but it's slower than most separate graphics chips.",
            }),
        };
        if (isCard && gpu.DedicatedMemoryGb is >= 1 and double gb)
            facts.Add(new("Graphics memory", $"{gb:0} GB", gb >= 8 ? "Plenty for new games."
                : gb >= 6 ? "Enough for most new games at medium settings."
                : "Tight for new games, fine for older ones."));

        facts.Add(upgrade);
        return new PartScore(PartKind.Graphics, score, headline, facts);
    }

    // ── AI ────────────────────────────────────────────────────────────────

    /// <returns>The score, and whether Windows' on-device AI features run. Null means we can't tell.</returns>
    private static (PartScore Part, bool? RunsWindowsAi) ScoreAi(ProcessorInfo? processor, SystemInfo? system, int? graphicsSpeed)
    {
        var upgrade = CanImprove("No", "The AI chip is part of the processor, so it can't be added later.");
        var speed = ProcessorLogic.Rate(processor?.CpuModel);
        bool npuFound = system?.NpuName is not null;
        if (processor?.CpuModel is null && !npuFound) return (NotChecked(PartKind.Ai, upgrade), null);
        if (ProcessorLogic.IsApple(processor?.CpuModel)) return (ScoreMacAi(system?.TotalRamGb, upgrade), null);

        // An AI chip in a processor we don't have figures for: say so rather than guess.
        if (npuFound && speed is null or { IsEstimate: true })
            return (new PartScore(PartKind.Ai, null, "Has an AI chip, but it's not in our list yet, so we can't score it.",
            [
                new("AI chip", "Yes", $"Windows calls it \"{ProcessorLogic.RemoveMarks(system!.NpuName!)}\"."),
                new("Windows AI features", "We can't tell", "If your PC was sold as a Copilot+ PC, it has them."),
                upgrade,
            ]), null);

        int tops = speed?.NpuTops ?? 0;
        bool isFast = tops >= WindowsAiTops;
        bool hasNpu = tops > 0 || npuFound;
        bool enoughMemory = system?.TotalRamGb is null or >= 15;
        bool strongGraphics = graphicsSpeed >= 5000;

        (int score, string headline) = (isFast, enoughMemory, hasNpu, strongGraphics) switch
        {
            (true, true, _, _)     => (tops >= 80 ? 10 : tops >= 50 ? 9 : 8, "Runs Windows' newest AI features on the PC itself."),
            (true, false, _, _)    => (5, "The AI chip is fast enough, but Windows' AI features also need 16 GB of memory."),
            (_, _, true, true)     => (6, "The graphics chip can run AI apps, but Windows' newest AI features need a faster AI chip."),
            (_, _, true, false)    => (4, "Has a small AI chip. Good for blurring video-call backgrounds, too slow for Windows' newest AI features."),
            (_, _, false, true)    => (5, "No AI chip, but the graphics chip can run AI apps. Windows' own AI features won't work."),
            (_, _, false, false)   => (2, "No AI chip, so Windows' newest AI features won't work. ChatGPT and Copilot still do."),
        };

        bool windowsAi = isFast && enoughMemory;
        List<SpecFact> facts =
        [
            new("AI chip", !hasNpu ? "None" : tops > 0 ? $"Yes, about {tops} TOPS" : "Yes", hasNpu
                ? "TOPS is how many trillion calculations it does each second. Windows' newest AI features need 40 or more."
                : "Many laptops made since 2024 have one."),
            new("Windows AI features", windowsAi ? "Available" : "Not available",
                "For example Recall (find anything you've seen on your PC), live translated captions, and image tools in Paint and Photos. PCs that have them are sold as Copilot+ PCs."),
            new("Online AI", "Works on any PC", "ChatGPT, Copilot and Gemini run on the internet, so they don't need an AI chip."),
            upgrade,
        ];
        return (new PartScore(PartKind.Ai, score, headline, facts), windowsAi);
    }

    /// <summary>
    /// Apple gives no speed for its newest AI chips, but every Mac it sells runs Apple's own AI
    /// features. What sets Macs apart is memory, which decides how big an AI app they can run.
    /// </summary>
    private static PartScore ScoreMacAi(double? memoryGb, SpecFact upgrade) =>
        new(PartKind.Ai, memoryGb switch { >= 23 => 10, >= 15 => 9, _ => 7 }, "Runs Apple's own AI features on the Mac itself.",
        [
            new("AI chip", "Yes", "Apple calls it the Neural Engine."),
            upgrade,
        ]);

    // ── Display ───────────────────────────────────────────────────────────

    private static PartScore ScoreDisplay(DisplayInfo? display, double? viewingDistance)
    {
        var (upgrade, freeFix) = DisplayUpgrade(display);
        if (display is null) return NotChecked(PartKind.Display, upgrade);

        // Judge the panel itself, even when Windows is set to a lower resolution or refresh rate.
        var (width, height) = SharpestResolution(display);
        double hz = Math.Max(display.MaxRefreshHz ?? 0, display.RefreshRate ?? 0);
        double distance = viewingDistance ?? DisplayLogic.TypicalViewingDistance(display.DiagonalInches);

        double? ppi = width > 0 && height > 0 && display.DiagonalInches is > 0 and double inches
            ? DisplayLogic.CalculatePpi(width, height, inches) : null;

        int? sharp  = ppi is null ? null : SharpnessScore(ppi.Value / DisplayLogic.RetinaMinPpi(distance));
        int? color  = ColorScore(display);
        int? smooth = hz <= 0 ? null : hz switch { >= 143 => 10, >= 119 => 9, >= 90 => 8, >= 74 => 7, >= 59 => 6, _ => 3 };
        // HDR is a bonus. Going without it is normal, so it only costs a little.
        bool? hasHdr = display.HdrSupported ?? (display.HdrTier is null ? null : true);
        int? hdr = hasHdr switch { true => 10, false => 5, _ => null };

        var measured = new (int? Score, double Weight)[] { (sharp, 0.4), (color, 0.3), (smooth, 0.2), (hdr, 0.1) }
            .Where(m => m.Score.HasValue).ToList();
        if (sharp is null && color is null) return NotChecked(PartKind.Display, upgrade);
        int score = (int)Math.Round(measured.Sum(m => m.Score!.Value * m.Weight) / measured.Sum(m => m.Weight), MidpointRounding.AwayFromZero);

        var facts = DisplayFacts(display, width, height, ppi, sharp, color, hz, hasHdr);
        facts.Add(upgrade);
        return new PartScore(PartKind.Display, score, DisplayHeadline(sharp, color, smooth) + freeFix, facts);
    }

    /// <summary>1.0 or more means the eye can't pick out single dots from this distance.</summary>
    private static int SharpnessScore(double ratio) => ratio switch
    {
        >= 1.0  => 10,
        >= 0.9  => 9,
        >= 0.8  => 8,
        >= 0.7  => 7,
        >= 0.62 => 6,
        >= 0.55 => 5,
        >= 0.5  => 3,
        _       => 2,
    };

    private static int? ColorScore(DisplayInfo display) => (display.GamutP3Pct, display.GamutSrgbPct) switch
    {
        ( >= 93, _)   => 10,
        ( >= 85, _)   => 9,
        (_, >= 93)    => 8,
        (_, >= 85)    => 7,
        (_, >= 70)    => 5,
        (_, >= 55)    => 4,
        (_, not null) => 3,
        _             => null,
    };

    private static string DisplayHeadline(int? sharp, int? color, int? smooth)
    {
        string first = sharp switch
        {
            null => "",
            >= 9 => "Very sharp",
            >= 7 => "Sharp",
            >= 5 => "Slightly soft",
            _    => "Blurry up close",
        };
        string? colorWords = color switch
        {
            null => null,
            >= 9 => "rich color",
            >= 7 => "natural color",
            >= 5 => "so-so color",
            _    => "washed-out color",
        };
        string? motionWords = smooth switch
        {
            null => null,
            >= 9 => "very smooth motion",
            >= 7 => "smooth motion",
            >= 6 => "standard motion",
            _    => "choppy motion",
        };
        string rest = string.Join(" and ", new[] { colorWords, motionWords }.Where(w => w is not null));
        if (first.Length == 0) return char.ToUpperInvariant(rest[0]) + rest[1..] + ".";
        return rest.Length == 0 ? $"{first}." : $"{first}, with {rest}.";
    }

    private static List<SpecFact> DisplayFacts(
        DisplayInfo display, int width, int height, double? ppi, int? sharp, int? color, double hz, bool? hasHdr)
    {
        string size = display.DiagonalInches is double inches ? $"{inches:0.#}-inch " : "";
        string which = display.IsBuiltIn == true ? "built-in screen" : display.MonitorName ?? "screen";
        var facts = new List<SpecFact>
        {
            new("Your screen", $"{size}{which}", width > 0 ? $"{width} × {height} pixels." : "Its resolution wasn't reported."),
            new("Sharpness", ppi is null ? "Not checked" : $"{ppi:0} dots per inch", sharp switch
            {
                null => "Enter your screen size below and we'll work it out.",
                10   => "So sharp you can't see single dots from where you sit. Apple calls this \"Retina\".",
                >= 8 => "Crisp. You'd have to lean in to see single dots.",
                >= 6 => "Fine, though small text can look a little soft.",
                _    => "Low. Text and photos look visibly blocky up close.",
            }),
        };

        if (color is null)
            facts.Add(new("Color", "Not reported", "Your screen didn't say how many colors it can show."));
        else if (color >= 9)
            facts.Add(new("Color", $"{display.GamutP3Pct:0}% of cinema colors",
                "Shows the extra-vivid range (called P3) used in movies and photo editing."));
        else
            facts.Add(new("Color", $"{display.GamutSrgbPct:0}% of standard colors", color >= 7
                ? "Natural color for the web, photos and video (this range is called sRGB). The best screens go further."
                : "Falls short of the standard range (called sRGB), so photos and video look a bit dull."));

        if (hz > 0)
            facts.Add(new("Smoothness", $"{hz:0} Hz", hz switch
            {
                >= 90 => $"The picture can refresh {hz:0} times a second, so scrolling and games look smoother than on a standard 60 Hz screen.",
                >= 59 => $"The picture can refresh {hz:0} times a second, which is standard. Scrolling looks smoother at 120 Hz.",
                _     => $"The picture only refreshes {hz:0} times a second, so movement looks choppy."
                         + (display.IsBuiltIn == true ? "" : " A different cable or port often fixes that."),
            }));

        if (hasHdr is bool hdr)
            facts.Add(new("HDR", hdr ? "Yes" : "No", "Brighter highlights and deeper shadows in movies and games that support it. Nice to have, not essential."));

        return facts;
    }

    /// <summary>
    /// When Windows is set below what the screen can do, people can fix that for free, so
    /// it is also mentioned in the headline where they'll see it without opening anything.
    /// </summary>
    private static (SpecFact Upgrade, string FreeFix) DisplayUpgrade(DisplayInfo? display)
    {
        if (display is { MaxRefreshHz: int max, RefreshRate: double now } && max - now > 5)
            return (CanImprove("Yes, for free", $"Your screen can run at {max} Hz but is set to {now:0} Hz. Change it in Settings > System > Display > Advanced display."),
                $" It's set to {now:0} Hz but can do {max}. Open this to fix it for free.");

        if (display is { NativeWidth: int nw, NativeHeight: int nh, ResolutionWidth: int w, ResolutionHeight: int h } &&
            w * (long)h < nw * (long)nh * 0.95)
            return (CanImprove("Yes, for free", $"Your screen is set below its sharpest picture. Choose {nw} × {nh} in Settings > System > Display."),
                " It's set below its sharpest picture. Open this to fix it for free.");

        return (display?.IsBuiltIn == true
            ? CanImprove("Not the built-in screen", "But you can plug in a better monitor at any time.")
            : CanImprove("Yes", "You can swap your monitor at any time."), "");
    }

    private static (int Width, int Height) SharpestResolution(DisplayInfo display)
    {
        var now  = (display.ResolutionWidth ?? 0, display.ResolutionHeight ?? 0);
        var full = (display.NativeWidth ?? 0, display.NativeHeight ?? 0);
        return full.Item1 * (long)full.Item2 > now.Item1 * (long)now.Item2 ? full : now;
    }

    // ── Memory ────────────────────────────────────────────────────────────

    private static PartScore ScoreMemory(SystemInfo? system)
    {
        // LPDDR memory is soldered to the board in practically every laptop that has it.
        bool isSoldered = system?.RamType?.StartsWith("LP", StringComparison.Ordinal) == true;
        var upgrade = isSoldered
            ? CanImprove("Almost certainly not", "This type of memory is soldered in place.")
            : CanImprove("Often", "Search for your model's name and \"memory upgrade\" to check.");
        if (system?.TotalRamGb is not double gb || gb <= 0) return NotChecked(PartKind.Memory, upgrade);

        int score = gb switch
        {
            >= 31 => 10,
            >= 23 => 9,
            >= 15 => 8,
            >= 11 => 6,
            >= 7  => 4,
            >= 5  => 3,
            >= 3  => 2,
            _     => 1,
        };
        string headline = RatingFor(score) switch
        {
            Rating.Excellent => "Plenty. Keep as many apps and tabs open as you like.",
            Rating.Good      => "Enough for nearly everyone.",
            Rating.Ok        => "Enough for everyday use. Heavy multitasking may slow it down.",
            Rating.Weak      => "Enough for light use. Lots of open tabs and apps will slow it down.",
            _                => "Too little for Windows 11 to run comfortably.",
        };

        var facts = new List<SpecFact>
        {
            new("Installed", $"{gb:0.#} GB", "Most new laptops come with 16 GB. 8 GB is now the bare minimum."),
        };
        if (system.RamInUsePct is int used)
            facts.Add(new("In use right now", $"{used}%", used >= 85
                ? "Nearly full. Closing some apps or browser tabs will speed things up."
                : "There's room to spare. It's only a problem when this stays above 85%."));
        if (system.RamType is string type)
            facts.Add(new("Type", type, "Newer types are a little faster, but how much you have matters far more."));

        facts.Add(upgrade);
        return new PartScore(PartKind.Memory, score, headline, facts);
    }

    // ── Storage ───────────────────────────────────────────────────────────

    private static PartScore ScoreStorage(SystemInfo? system)
    {
        var kind = system?.StorageKind ?? StorageKind.Unknown;
        var upgrade = kind == StorageKind.HardDrive
            ? CanImprove("Yes, and you should", "Swapping this drive for an SSD is the best upgrade you can make. The whole PC will feel faster.")
            : CanImprove("Often", "Many PCs let you fit a bigger SSD, and you can always plug in an external drive.");
        if (system?.PrimaryStorageGb is not double gb || gb <= 0) return NotChecked(PartKind.Storage, upgrade);

        int size = gb switch { >= 1800 => 10, >= 900 => 9, >= 450 => 8, >= 220 => 6, >= 110 => 4, _ => 2 };
        int limit = kind switch { StorageKind.HardDrive => 3, StorageKind.Emmc => 4, StorageKind.Ssd => 9, _ => 10 };
        int score = Math.Min(size, limit);

        string room = size switch
        {
            >= 9 => "with lots of room",
            8    => "with enough room for most people",
            6    => "but photos, videos and games will fill it up",
            _    => "but small, so you'll need to watch your free space",
        };
        string headline = kind switch
        {
            StorageKind.HardDrive => "An older, slow kind of drive. It makes the whole PC feel slow.",
            StorageKind.Emmc      => "Slow, budget storage, a bit like a memory card.",
            StorageKind.Unknown   => $"{StorageSize(gb)}, {room}.",
            _                     => $"Fast, {room}.",
        };

        var facts = new List<SpecFact>
        {
            new("Your drive", $"{StorageSize(gb)} {KindName(kind)}", kind switch
            {
                StorageKind.NvmeSsd   => "NVMe is the fastest common kind of drive.",
                StorageKind.Ssd       => "An SSD has no moving parts, so Windows and apps start quickly.",
                StorageKind.HardDrive => "A hard drive uses a spinning disk, which is many times slower than an SSD.",
                StorageKind.Emmc      => "Found in low-cost laptops. Much slower than an SSD.",
                _                     => "We couldn't tell what kind of drive this is.",
            }),
        };
        if (system.StorageFreeGb is double free && system.StorageDriveGb is > 0 and double drive)
        {
            double share = free / drive;
            if (share < 0.1) headline += $" It's nearly full, with {free:0} GB left.";
            facts.Add(new("Free space", $"{free:0} GB ({share * 100:0}%)", share < 0.1
                ? "Nearly full. Windows slows down and can't update when space runs out, so delete or move some files."
                : share < 0.2 ? "Getting full. It's a good time to clear out old files."
                : "Plenty of room left."));
        }

        facts.Add(upgrade);
        return new PartScore(PartKind.Storage, score, headline, facts);
    }

    private static string KindName(StorageKind kind) => kind switch
    {
        StorageKind.NvmeSsd   => "SSD (NVMe)",
        StorageKind.Ssd       => "SSD",
        StorageKind.HardDrive => "hard drive",
        StorageKind.Emmc      => "eMMC",
        _                     => "drive",
    };

    /// <summary>The size as printed on the box, e.g. "512 GB" or "1 TB".</summary>
    public static string StorageSize(double gb)
    {
        // Small budget drives report slightly under the size they are sold as.
        int sold = new[] { 32, 64, 128 }.FirstOrDefault(size => Math.Abs(gb - size) <= size * 0.05);
        return gb >= 900 ? $"{Math.Round(gb / 500) / 2:0.#} TB" : $"{(sold > 0 ? sold : gb):0} GB";
    }

    // ── What it can handle ────────────────────────────────────────────────

    private static List<UseCase> JudgeUses(IReadOnlyList<PartScore> parts, bool? runsWindowsAi)
    {
        int? Get(PartKind kind) => parts.First(p => p.Kind == kind).Score;
        int? cpu = Get(PartKind.Processor), gpu = Get(PartKind.Graphics),
             screen = Get(PartKind.Display), memory = Get(PartKind.Memory);

        var uses = new List<UseCase>();
        void Add(string name, bool? great, bool? fine, string greatWords, string fineWords, string poorWords)
        {
            // Null means a part this depends on wasn't checked, so we stay quiet instead of guessing.
            if (great is null || fine is null) return;
            uses.Add(great.Value ? new UseCase(name, greatWords, Rating.Good)
                   : fine.Value  ? new UseCase(name, fineWords, Rating.Ok)
                                 : new UseCase(name, poorWords, Rating.Weak));
        }

        bool? AtLeast(params (int? Score, int Minimum)[] needs) =>
            needs.Any(n => n.Score is null) ? null : needs.All(n => n.Score >= n.Minimum);

        Add("Web, email and documents", AtLeast((cpu, 5), (memory, 6)), AtLeast((cpu, 3), (memory, 4)),
            "Easily", "Yes, with some waiting", "Slowly");
        Add("Video calls with other apps open", AtLeast((cpu, 6), (memory, 8)), AtLeast((cpu, 4), (memory, 4)),
            "Easily", "Yes, with some waiting", "It will struggle");
        Add("Movies and shows", AtLeast((screen, 8)), AtLeast((screen, 5)),
            "Look great", "Look fine", "Look dull on this screen");
        Add("Editing photos", AtLeast((cpu, 7), (memory, 8), (screen, 7)), AtLeast((cpu, 5), (memory, 4), (screen, 5)),
            "Easily", "Yes, with some waiting", "Slowly");
        Add("Editing video", AtLeast((cpu, 8), (gpu, 6), (memory, 8)), AtLeast((cpu, 6), (gpu, 4), (memory, 8)),
            "Easily", "Short clips, slowly", "No, it's too slow");
        // Same cut-offs as the graphics headline, so the two never disagree.
        Add("New 3D games", AtLeast((gpu, 7), (cpu, 5), (memory, 8)), AtLeast((gpu, 5), (cpu, 4), (memory, 4)),
            "Yes", "Yes, at low settings", "No, only older or simple games");
        Add("Windows AI features", runsWindowsAi, runsWindowsAi, "Yes", "", "No");
        return uses;
    }
}
