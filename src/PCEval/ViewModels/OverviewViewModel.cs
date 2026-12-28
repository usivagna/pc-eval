using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCEval.Models;
using PCEval.Services;
using DisplayInfo = PCEval.Models.DisplayInfo;

namespace PCEval.ViewModels;

/// <summary>ViewModel for the "Your PC" page: one score, six parts, and what the PC can handle.</summary>
public partial class OverviewViewModel : ObservableObject
{
    private static readonly (int Inches, string Label)[] DistanceChoices =
    [
        (12, "12 in (30 cm), very close"),
        (15, "15 in (38 cm), on your lap"),
        (18, "18 in (46 cm), laptop on a desk"),
        (24, "24 in (60 cm), desktop monitor"),
        (30, "30 in (76 cm), large monitor"),
        (72, "6 ft (180 cm), across a room"),
    ];

    private readonly IPcSnapshotService _pc;
    private PcSnapshot? _snapshot;
    private bool _isFillingIn;
    private bool _choseDistance;

    public PartViewModel Processor { get; } = new(PartKind.Processor);
    public PartViewModel Graphics  { get; } = new(PartKind.Graphics);
    public PartViewModel Ai        { get; } = new(PartKind.Ai);
    public PartViewModel Display   { get; } = new(PartKind.Display);
    public PartViewModel Memory    { get; } = new(PartKind.Memory);
    public PartViewModel Storage   { get; } = new(PartKind.Storage);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReportVisible))]
    private bool _isChecking = true;

    [ObservableProperty] private bool _hasFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReportVisible), nameof(HasScore), nameof(HasUses), nameof(ScoreText), nameof(ScoreReadAloud), nameof(Rating))]
    private PcReport? _report;

    public bool IsReportVisible => Report is not null && !IsChecking;
    public bool HasScore => Report?.Score is not null;
    public bool HasUses => Report?.Uses.Count > 0;
    public string ScoreText => Report?.Score?.ToString() ?? "";
    public string ScoreReadAloud => $"{ScoreText} out of 10, {PcScoreLogic.Word(Rating)}";
    public Rating Rating => PcScoreLogic.RatingFor(Report?.Score);

    /// <summary>Written from the real weights so the explanation can't drift from the maths.</summary>
    public string HowItWorks { get; } =
        "Each part gets a score from 1 to 10, compared with laptops you can buy new in 2026. " +
        "The overall score is their average, but the parts you notice every day count more: " +
        string.Join(", ", PcScoreLogic.Weights.Select(w =>
            $"{(w.Key == PartKind.Ai ? "AI" : PcScoreLogic.NameOf(w.Key).Name.ToLowerInvariant())} {w.Value}%")) + ".";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HowItWorksChevron), nameof(HowItWorksReadAloud))]
    private bool _isHowItWorksOpen;

    public string HowItWorksChevron => IsHowItWorksOpen ? "\uE70E" : "\uE70D";
    public string HowItWorksReadAloud => $"How is the score worked out? {(IsHowItWorksOpen ? "Hide" : "Show")} details";

    // ── Screen options ────────────────────────────────────────────────────

    public ObservableCollection<string> Screens { get; } = [];
    public IReadOnlyList<string> Distances { get; } = DistanceChoices.Select(d => d.Label).ToList();

    [ObservableProperty] private bool _hasSeveralScreens;
    [ObservableProperty] private int _selectedScreen = -1;
    [ObservableProperty] private int _selectedDistance = -1;
    [ObservableProperty] private string _screenSize = "";
    [ObservableProperty] private bool _isScreenSizeInvalid;

    public OverviewViewModel(IPcSnapshotService pc) => _pc = pc;

    [RelayCommand]
    private Task Load() => CheckAsync(checkAgain: false);

    [RelayCommand]
    private Task CheckAgain() => CheckAsync(checkAgain: true);

    private async Task CheckAsync(bool checkAgain)
    {
        IsChecking = true;
        HasFailed = false;
        try
        {
            // Checking takes a blink, so hold "Checking" long enough for people to see it happened.
            var feedback = checkAgain ? Task.Delay(700) : Task.CompletedTask;
            _snapshot = await _pc.GetAsync(checkAgain);
            await feedback;
            ShowScreens(_snapshot.Displays);
            Rescore();
        }
        catch
        {
            Report = null;
            HasFailed = true;
        }
        finally
        {
            IsChecking = false;
        }
    }

    private void ShowScreens(IReadOnlyList<DisplayInfo> displays)
    {
        _isFillingIn = true;
        Screens.Clear();
        for (int i = 0; i < displays.Count; i++)
            Screens.Add(displays[i].IsBuiltIn == true ? "Built-in screen" : displays[i].MonitorName ?? $"Screen {i + 1}");
        HasSeveralScreens = displays.Count > 1;
        SelectedScreen = displays.Count > 0 ? 0 : -1;
        FillInScreen();
        _isFillingIn = false;
    }

    private DisplayInfo? CurrentScreen =>
        SelectedScreen >= 0 && SelectedScreen < _snapshot?.Displays.Count ? _snapshot.Displays[SelectedScreen] : null;

    private void FillInScreen()
    {
        double? inches = CurrentScreen?.DiagonalInches;
        ScreenSize = inches?.ToString("0.#", CultureInfo.CurrentCulture) ?? "";
        IsScreenSizeInvalid = false;
        _choseDistance = false;
        ShowUsualDistance(inches);
    }

    private void ShowUsualDistance(double? inches)
    {
        int usual = DisplayLogic.TypicalViewingDistance(inches);
        SelectedDistance = Array.FindIndex(DistanceChoices, d => d.Inches == usual);
    }

    partial void OnSelectedScreenChanged(int value)
    {
        if (_isFillingIn) return;
        _isFillingIn = true;
        FillInScreen();
        _isFillingIn = false;
        Rescore();
    }

    partial void OnSelectedDistanceChanged(int value)
    {
        if (_isFillingIn) return;
        _choseDistance = true;
        Rescore();
    }

    partial void OnScreenSizeChanged(string value)
    {
        if (_isFillingIn || CurrentScreen is not { } screen) return;
        bool isValid = double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out double inches) && inches is >= 5 and <= 120;
        IsScreenSizeInvalid = !isValid && value.Length > 0;
        if (!isValid) return;
        screen.DiagonalInches = inches;
        if (!_choseDistance)
        {
            // People sit further from bigger screens, so follow the new size until they say otherwise.
            _isFillingIn = true;
            ShowUsualDistance(inches);
            _isFillingIn = false;
        }
        Rescore();
    }

    private void Rescore()
    {
        if (_snapshot is null) return;
        _snapshot.Screen = CurrentScreen;
        _snapshot.ViewingDistance = SelectedDistance >= 0 ? DistanceChoices[SelectedDistance].Inches : null;
        var report = _snapshot.Score();
        foreach (var row in new[] { Processor, Graphics, Ai, Display, Memory, Storage })
            row.Part = report[row.Kind];
        Report = report;
    }

    [RelayCommand]
    private void ToggleHowItWorks() => IsHowItWorksOpen = !IsHowItWorksOpen;
}
