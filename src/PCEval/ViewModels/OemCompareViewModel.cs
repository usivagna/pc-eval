using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCEval.Models;
using PCEval.Services;
using PCEval.Views;

namespace PCEval.ViewModels;

/// <summary>A score, or the reason there isn't one.</summary>
public record ScoreCell(int? Score, string WhyNot);

/// <summary>One line of the comparison table: a part, scored for the user's PC and each chosen laptop.</summary>
public record ScoreRow(string Part, ScoreCell Yours, ScoreCell A, ScoreCell B, ScoreCell C);

/// <summary>One of the three laptops being compared. Works like a dropdown: selecting it opens the list.</summary>
public partial class LaptopSlot(string position, Func<LaptopSlot, Task> choose) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name), nameof(Price), nameof(ReadAloud))]
    private OemSystem? _laptop;

    /// <summary>With a hyphen that keeps "16-inch" on one line.</summary>
    public string Name => Laptop?.DisplayName.Replace("-inch", "\u2011inch") ?? "Choose a laptop";
    public string Price => Laptop is null ? "" : $"About ${Laptop.PriceUsd:N0}";
    public string ReadAloud => Laptop is null ? $"{position} laptop. Choose one" : $"{position} laptop: {Laptop.DisplayName}. {Price}. Choose another";

    [RelayCommand] private Task ChooseAsync() => choose(this);

    [RelayCommand]
    private Task OpenStoreAsync() =>
        Laptop is { ShopUrl: { Length: > 0 } url } ? Launcher.OpenAsync(url) : Task.CompletedTask;
}

/// <summary>ViewModel for the "Compare laptops" page.</summary>
public partial class OemCompareViewModel : ObservableObject
{
    private readonly IOemCatalogService _catalog;
    private readonly IPcSnapshotService _pc;
    private IReadOnlyList<OemSystem> _laptops = [];
    private PcReport? _yours;
    private bool _isChoosing;

    [ObservableProperty] private bool isLoading = true;
    [ObservableProperty] private string intro = "";
    [ObservableProperty] private string yourName = "Your PC";
    [ObservableProperty] private IReadOnlyList<ScoreRow> scoreRows = [];
    [ObservableProperty] private IReadOnlyList<SpecGroup> specGroups = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpecsChevron), nameof(SpecsReadAloud))]
    private bool isSpecsOpen;

    public LaptopSlot Slot1 { get; }
    public LaptopSlot Slot2 { get; }
    public LaptopSlot Slot3 { get; }
    private OemSystem?[] Chosen => [Slot1.Laptop, Slot2.Laptop, Slot3.Laptop];

    public string SpecsChevron => IsSpecsOpen ? "\uE70E" : "\uE70D";
    public string SpecsReadAloud => $"All the specs side by side. {(IsSpecsOpen ? "Hide" : "Show")} details";

    public OemCompareViewModel(IOemCatalogService catalog, IPcSnapshotService pc)
    {
        _catalog = catalog;
        _pc = pc;
        Slot1 = new LaptopSlot("First", ChooseAsync);
        Slot2 = new LaptopSlot("Second", ChooseAsync);
        Slot3 = new LaptopSlot("Third", ChooseAsync);
    }

    /// <summary>Runs each time the page is shown, so changes made on "Your PC" carry over.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            _yours = (await _pc.GetAsync()).Score();
            YourName = _yours.DeviceName;
        }
        catch
        {
            _yours = null; // the laptops can still be compared with each other
        }

        if (_laptops.Count == 0)
        {
            var windows = await _catalog.LoadAsync();
            _laptops = [.. windows, .. MacLineupLogic.AsCatalog];
            Intro = $"Choose from {windows.Count} new Windows laptops and {MacLineupLogic.AsCatalog.Count} Macs. Each one is scored from 1 to 10, the same way as your PC.";

            // Start with the best Windows laptop in three price ranges, so people see what their money buys.
            var picks = await Task.Run(() => new (decimal Min, decimal Max)[] { (0, 800), (800, 1500), (1500, 2500) }
                .Select(p => OemCatalogLogic.Find(windows, new LaptopSearch(MinPrice: p.Min, MaxPrice: p.Max)).FirstOrDefault()).ToList());
            (Slot1.Laptop, Slot2.Laptop, Slot3.Laptop) = (picks[0], picks[1], picks[2]);
        }
        Rebuild();
        IsLoading = false;
    }

    private async Task ChooseAsync(LaptopSlot slot)
    {
        // Pressing Enter twice can reach the next field before the list is up. Two lists at once would get stuck.
        if (_laptops.Count == 0 || _isChoosing) return;
        _isChoosing = true;
        try
        {
            if (await new LaptopPickerPage(_laptops, slot.Laptop).ChooseAsync(Shell.Current.Navigation) is not { } laptop) return;
            slot.Laptop = laptop;
            Rebuild();
        }
        finally
        {
            _isChoosing = false;
        }
    }

    partial void OnIsSpecsOpenChanged(bool value) => RebuildSpecGroups();

    private void Rebuild()
    {
        RebuildScores();
        RebuildSpecGroups();
    }

    private void RebuildScores()
    {
        var reports = Chosen.Select(s => s is null ? null : OemCatalogLogic.Score(s)).ToArray();

        ScoreRow Row(string part, Func<PcReport, int?> pick, Func<OemSystem, string> whyNot)
        {
            ScoreCell Cell(int i) => new(reports[i] is { } report ? pick(report) : null, Chosen[i] is { } laptop ? whyNot(laptop) : "");
            return new ScoreRow(part, new ScoreCell(_yours is null ? null : pick(_yours), "Not checked"), Cell(0), Cell(1), Cell(2));
        }

        ScoreRows =
        [
            Row("Overall", r => r.Score, _ => ""),
            .. Enum.GetValues<PartKind>().Select(kind =>
                Row(PcScoreLogic.NameOf(kind).Name, r => r[kind].Score, s => kind == PartKind.Display && !s.HasScreen ? "No screen" : "")),
        ];
    }

    /// <summary>
    /// How a numeric spec ranks: higher value is better (e.g. RAM, benchmarks)
    /// or lower value is better (e.g. weight). <see cref="None"/> disables winner highlighting.
    /// </summary>
    private enum Ranking { None, HigherBetter, LowerBetter }

    private const string NotStated = "Not stated", DoesNotApply = "–";

    private void RebuildSpecGroups()
    {
        // A long table, so it's only built once someone asks for it.
        var slots = Chosen;
        if (!IsSpecsOpen || slots.All(s => s is null))
        {
            SpecGroups = [];
            return;
        }

        SpecRow Row(string label, Func<OemSystem, string> text)
        {
            var v = slots.Select(s => s is null ? DoesNotApply : text(s) is { Length: > 0 } known ? known : NotStated).ToArray();
            return new SpecRow(label, v[0], v[1], v[2], -1);
        }

        // Zero means missing or unknown, and shows the text for that instead.
        SpecRow Num(string label, Func<OemSystem, double> value, Func<double, string> format, Ranking rank, Func<OemSystem, string>? ifZero = null)
        {
            var row = Row(label, s => value(s) is > 0 and double n ? format(n) : ifZero?.Invoke(s) ?? NotStated);
            // We can't name the best one when a value we don't know could beat it.
            bool anyUnknown = new[] { row.ValueA, row.ValueB, row.ValueC }.Any(v => v.EndsWith(NotStated, StringComparison.OrdinalIgnoreCase));
            if (rank == Ranking.None || anyUnknown) return row;

            var ranked = slots.Select((s, i) => (Value: s is null ? 0 : value(s), Index: i)).Where(t => t.Value > 0)
                .OrderBy(t => rank == Ranking.LowerBetter ? t.Value : -t.Value).ToArray();
            // Values that look the same once rounded count as a tie.
            return ranked.Length >= 2 && format(ranked[0].Value) != format(ranked[1].Value) ? row with { WinnerIndex = ranked[0].Index } : row;
        }

        SpecRow Screen(string label, Func<OemSystem, string> text) => Row(label, s => s.HasScreen ? text(s) : DoesNotApply);
        SpecRow ScreenNum(string label, Func<OemSystem, double> value, Func<double, string> format, Ranking rank) =>
            Num(label, value, format, rank, s => s.HasScreen ? NotStated : DoesNotApply);

        // Speeds come from the tables behind the scores, so the two can't disagree.
        static ProcessorSpeed? Chip(OemSystem s) => ProcessorLogic.Rate(s.ChipModel);
        static string Points(double n) => $"{n:N0} points";
        static string YesNo(bool? value) => value switch { true => "Yes", false => "No", _ => NotStated };

        SpecGroups =
        [
            new("Processor",
            [
                Row("Model",                     s => ProcessorLogic.CleanName(s.ChipModel)),
                Num("Everyday speed",            s => Chip(s)?.Single ?? 0,  Points,               Ranking.HigherBetter),
                Num("Heavy work",                s => Chip(s)?.Multi ?? 0,   Points,               Ranking.HigherBetter),
                Num("AI chip",                   s => Chip(s)?.NpuTops ?? 0, n => $"{n:0} TOPS",   Ranking.HigherBetter, s => s.IsMac ? "Yes, speed not stated" : "None"),
                Num("Cores",                     s => s.ChipCores,           n => $"{n:0}",        Ranking.None),
                Num("Top speed",                 s => s.ChipBoostGhz,        n => $"{n:0.0} GHz",  Ranking.None),
                Row("What it runs",              s => s.IsMac ? "Mac apps"
                    : s.OperatingSystem.EndsWith("S mode") ? "Only Microsoft Store apps, until you switch off S mode"
                    : ProcessorLogic.IsArm(s.ChipModel) ? "Most Windows apps" : "All Windows apps"),
            ]),
            new("Graphics",
            [
                Row("Model",                     s => GraphicsLogic.Clean(s.GpuModel)),
                Num("Speed",                     s => GraphicsLogic.Rate(new GpuInfo(s.GpuModel, null), s.ChipModel) ?? 0, Points, Ranking.HigherBetter),
                Num("Own memory",                s => s.GpuVramGb,           n => $"{n:0} GB",     Ranking.HigherBetter, _ => "Shared"),
            ]),
            new("Memory and storage",
            [
                Num("Memory",                    s => s.MemoryGb,            n => $"{n:0} GB",     Ranking.HigherBetter),
                Row("Memory type",               s => s.MemoryType),
                Row("Can you add more memory?",  s => YesNo(s.MemoryUpgradable)),
                Num("Storage",                   s => s.StorageGb,           n => PcScoreLogic.StorageSize(n), Ranking.HigherBetter),
            ]),
            new("Display",
            [
                Num("Size",                      s => s.DisplaySizeInches,   n => $"{n:0.0} in",   Ranking.None, _ => "No screen"),
                Screen("Resolution",             s => s.DisplayResolution),
                ScreenNum("Sharpness",           s => OemCatalogLogic.Ppi(s) ?? 0, n => $"{n:0} dots per inch", Ranking.HigherBetter),
                ScreenNum("Smoothness",          s => s.DisplayRefreshHz,    n => $"{n:0} Hz",     Ranking.HigherBetter),
                ScreenNum("Everyday brightness", s => s.DisplayBrightnessNits, n => $"{n:N0} nits", Ranking.HigherBetter),
                Screen("Color range",            s => s.DisplayColorGamut),
                Screen("HDR",                    s => YesNo(s.DisplayHdr)),
                Screen("Kind of screen",         s => s.DisplayPanel),
                Screen("Touchscreen",            s => YesNo(s.Touchscreen)),
            ]),
            new("Battery",
            [
                Num("Battery size",              s => s.BatteryWh,           n => $"{n:0} Wh",     Ranking.HigherBetter, s => s.IsDesktop ? "None, stays plugged in" : NotStated),
                Num("Battery life (maker's claim)", s => s.BatteryClaimedHours, n => $"Up to {n:0} hours", Ranking.HigherBetter, s => s.IsDesktop ? DoesNotApply : NotStated),
            ]),
            new("Everything else",
            [
                Row("Ports",                     s => s.Ports),
                Row("Webcam",                    s => s.Webcam),
                Row("Sign in with your face",    s => YesNo(s.FaceSignIn)),
                Num("Weight",                    s => s.WeightKg,            n => $"{n:0.00} kg ({n * 2.205:0.0} lb)", Ranking.LowerBetter),
                Row("Dimensions",                s => s.Dimensions),
                Row("Kind",                      s => s.Kind),
                Row("Operating system",          s => s.OperatingSystem),
            ]),
        ];
    }

    [RelayCommand] private void ToggleSpecs() => IsSpecsOpen = !IsSpecsOpen;
}
