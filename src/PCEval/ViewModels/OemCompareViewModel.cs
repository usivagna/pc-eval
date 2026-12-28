using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCEval.Models;
using PCEval.Services;

namespace PCEval.ViewModels;

/// <summary>One line of the comparison table: a part, scored for the user's PC and each chosen laptop.</summary>
public record ScoreRow(string Part, int? Yours, int? A, int? B, int? C);

/// <summary>ViewModel for the "Compare laptops" page.</summary>
public partial class OemCompareViewModel : ObservableObject
{
    private readonly IOemCatalogService _catalog;
    private readonly IPcSnapshotService _pc;
    private PcReport? _yours;

    [ObservableProperty] private ObservableCollection<OemSystem> allSystems = new();
    [ObservableProperty] private OemSystem? slot1;
    [ObservableProperty] private OemSystem? slot2;
    [ObservableProperty] private OemSystem? slot3;
    [ObservableProperty] private bool isLoading = true;
    [ObservableProperty] private string yourName = "Your PC";
    [ObservableProperty] private IReadOnlyList<ScoreRow> scoreRows = [];
    [ObservableProperty] private IReadOnlyList<SpecGroup> specGroups = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpecsChevron), nameof(SpecsReadAloud))]
    private bool isSpecsOpen;

    public string SpecsChevron => IsSpecsOpen ? "\uE70E" : "\uE70D";
    public string SpecsReadAloud => $"All the specs side by side. {(IsSpecsOpen ? "Hide" : "Show")} details";

    public OemCompareViewModel(IOemCatalogService catalog, IPcSnapshotService pc)
    {
        _catalog = catalog;
        _pc = pc;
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

        if (AllSystems.Count == 0)
        {
            var list = (await _catalog.LoadAsync()).OrderBy(s => s.PriceUsd).ToList();
            foreach (var s in list) AllSystems.Add(s);
            // Start with a cheap, a mid-priced and an expensive one, so people see the whole range.
            Slot1 = list.FirstOrDefault();
            Slot2 = list.ElementAtOrDefault(list.Count / 2);
            Slot3 = list.LastOrDefault();
        }
        Rebuild();
        IsLoading = false;
    }

    partial void OnSlot1Changed(OemSystem? value) => Rebuild();
    partial void OnSlot2Changed(OemSystem? value) => Rebuild();
    partial void OnSlot3Changed(OemSystem? value) => Rebuild();
    partial void OnIsSpecsOpenChanged(bool value) => RebuildSpecGroups();

    private void Rebuild()
    {
        RebuildScores();
        RebuildSpecGroups();
    }

    private void RebuildScores()
    {
        PcReport?[] reports = [_yours, .. new[] { Slot1, Slot2, Slot3 }.Select(s => s is null ? null : OemCatalogLogic.Score(s))];

        ScoreRow Row(string part, Func<PcReport, int?> pick)
        {
            var scores = reports.Select(r => r is null ? null : pick(r)).ToArray();
            return new ScoreRow(part, scores[0], scores[1], scores[2], scores[3]);
        }

        ScoreRows =
        [
            Row("Overall", r => r.Score),
            .. Enum.GetValues<PartKind>().Select(kind => Row(PcScoreLogic.NameOf(kind).Name, r => r[kind].Score)),
        ];
    }

    /// <summary>
    /// How a numeric spec ranks: higher value is better (e.g. RAM, benchmarks)
    /// or lower value is better (e.g. weight, price). <see cref="None"/>
    /// disables winner highlighting.
    /// </summary>
    private enum Ranking { None, HigherBetter, LowerBetter }

    private const string NotStated = "Not stated";

    private void RebuildSpecGroups()
    {
        // A long table, so it's only built once someone asks for it.
        var slots = new[] { Slot1, Slot2, Slot3 };
        if (!IsSpecsOpen || slots.All(s => s is null))
        {
            SpecGroups = [];
            return;
        }

        SpecRow Row(string label, Func<OemSystem, string> f)
        {
            var v = slots.Select(s => s is null ? "—" : f(s)).ToArray();
            return new SpecRow(label, v[0], v[1], v[2], -1);
        }

        SpecRow Num(string label, Func<OemSystem, double> extract, Func<double, string> format, Ranking rank)
        {
            var raw = slots.Select(s => s is null ? (double?)null : extract(s)).ToArray();
            var disp = slots.Select((s, i) => s is null ? "—" : format(raw[i]!.Value)).ToArray();

            int winner = -1;
            if (rank != Ranking.None)
            {
                // Treat zero/missing as absent so we don't crown a slot whose
                // benchmark just isn't populated.
                var present = raw
                    .Select((v, i) => (v, i))
                    .Where(t => t.v.HasValue && t.v.Value > 0)
                    .ToArray();

                if (present.Length >= 2)
                {
                    var sorted = rank == Ranking.HigherBetter
                        ? present.OrderByDescending(t => t.v!.Value).ToArray()
                        : present.OrderBy(t => t.v!.Value).ToArray();

                    if (sorted[0].v!.Value != sorted[1].v!.Value)
                        winner = sorted[0].i;
                }
            }

            return new SpecRow(label, disp[0], disp[1], disp[2], winner);
        }

        // Speeds come from the tables behind the scores, so the two can't disagree.
        static ProcessorSpeed? Chip(OemSystem s) => ProcessorLogic.Rate(s.ChipModel);
        static string Points(double n) => n > 0 ? $"{n:N0} points" : NotStated;

        SpecGroups =
        [
            new("Processor",
            [
                Row("Model",                     s => ProcessorLogic.CleanName(s.ChipModel)),
                Num("Everyday speed",            s => Chip(s)?.Single ?? 0,  Points,               Ranking.HigherBetter),
                Num("Heavy work",                s => Chip(s)?.Multi ?? 0,   Points,               Ranking.HigherBetter),
                Num("AI chip",                   s => Chip(s)?.NpuTops ?? 0, n => n > 0 ? $"{n:0} TOPS" : "None", Ranking.HigherBetter),
                Num("Cores",                     s => s.ChipCores,           n => $"{n:0}",        Ranking.None),
                Num("Top speed",                 s => s.ChipBoostGhz,        n => $"{n:0.0} GHz",  Ranking.None),
            ]),
            new("Graphics",
            [
                Row("Model",                     s => GraphicsLogic.Clean(s.GpuModel)),
                Num("Speed",                     s => GraphicsLogic.Rate(new GpuInfo(s.GpuModel, null), s.ChipModel) ?? 0, Points, Ranking.HigherBetter),
                Num("Own memory",                s => s.GpuVramGb,           n => n > 0 ? $"{n:0} GB" : "Shared", Ranking.HigherBetter),
            ]),
            new("Memory and storage",
            [
                Num("Memory",                    s => s.MemoryGb,            n => $"{n:0} GB",     Ranking.HigherBetter),
                Row("Memory type",               s => s.MemoryType),
                Row("Can you add more memory?",  s => s.MemoryUpgradable ? "Yes" : "No"),
                Num("Storage",                   s => s.StorageGb,           n => PcScoreLogic.StorageSize(n), Ranking.HigherBetter),
            ]),
            new("Display",
            [
                Num("Size",                      s => s.DisplaySizeInches,   n => $"{n:0.0} in",   Ranking.None),
                Row("Resolution",                s => s.DisplayResolution),
                Num("Sharpness",                 s => OemCatalogLogic.Ppi(s) ?? 0, n => $"{n:0} dots per inch", Ranking.HigherBetter),
                Num("Smoothness",                s => s.DisplayRefreshHz,    n => $"{n:0} Hz",     Ranking.HigherBetter),
                Num("Everyday brightness",       s => s.DisplayBrightnessNits, n => n > 0 ? $"{n:N0} nits" : NotStated, Ranking.HigherBetter),
                Row("Color range",               s => s.DisplayColorGamut),
                Row("HDR",                       s => s.DisplayHdr ? "Yes" : "No"),
                Row("Kind of screen",            s => s.DisplayPanel),
                Row("Touchscreen",               s => s.Touchscreen ? "Yes" : "No"),
            ]),
            new("Battery",
            [
                Num("Battery size",              s => s.BatteryWh,           n => $"{n:0} Wh",     Ranking.HigherBetter),
                Num("Battery life (maker's claim)", s => s.BatteryClaimedHours, n => n > 0 ? $"Up to {n:0} hours" : NotStated, Ranking.HigherBetter),
            ]),
            new("Everything else",
            [
                Row("Ports",                     s => s.Ports),
                Row("Webcam",                    s => s.Webcam),
                Row("Sign in with your face",    s => s.FaceSignIn ? "Yes" : "No"),
                Num("Weight",                    s => s.WeightKg,            n => $"{n:0.00} kg ({n * 2.205:0.0} lb)", Ranking.LowerBetter),
                Row("Dimensions",                s => s.Dimensions),
                Row("Kind",                      s => s.Kind),
                Row("Windows version",           s => s.WindowsEdition),
            ]),
        ];
    }
    [RelayCommand] private void ToggleSpecs() => IsSpecsOpen = !IsSpecsOpen;
    [RelayCommand] private Task OpenSlot1Async() => OpenAsync(Slot1);
    [RelayCommand] private Task OpenSlot2Async() => OpenAsync(Slot2);
    [RelayCommand] private Task OpenSlot3Async() => OpenAsync(Slot3);

    private static Task OpenAsync(OemSystem? s) =>
        s is { ShopUrl: { Length: > 0 } url } ? Launcher.OpenAsync(url) : Task.CompletedTask;
}
