using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCEval.Models;
using PCEval.Services;

namespace PCEval.ViewModels;

/// <summary>One Mac in the list: a one-line verdict that opens to show the details.</summary>
public partial class MacRowViewModel(MacComparisonResult result, bool hasDivider) : ObservableObject
{
    public bool HasDivider => hasDivider;
    public string Name => result.Mac.Label;
    public string Price => $"From ${result.Mac.PriceUsd:N0}";
    public string Summary => result.Summary;
    public string About => result.Mac.Notes;

    public string Verdict => result.Winner switch
    {
        Winner.You => "Yours is ahead",
        Winner.Mac => "Mac is ahead",
        _ when result.Rows.All(r => r.Winner == Winner.Neither) => "About the same",
        _          => "It depends",
    };

    public Rating Rating => RatingFor(result.Winner);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows), nameof(Chevron), nameof(ReadAloud))]
    private bool _isExpanded;

    /// <summary>Empty until opened, so a list of closed rows stays quick to show.</summary>
    public IReadOnlyList<MacDetailRow> Rows => IsExpanded
        ? result.Rows.Select(r => new MacDetailRow(r.Metric, r.YourValue, r.MacValue, r.Result, RatingFor(r.Winner))).ToList()
        : [];

    public string Chevron => IsExpanded ? "\uE70E" : "\uE70D";
    public string ReadAloud => $"{Name}. {Price}. {Verdict}. {Summary} {(IsExpanded ? "Hide details" : "Show details")}";

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;

    private static Rating RatingFor(Winner winner) => winner switch
    {
        Winner.You => Rating.Good,
        Winner.Mac => Rating.Weak,
        _          => Rating.Unknown,
    };
}

public record MacDetailRow(string Metric, string YourValue, string MacValue, string Result, Rating Rating);

/// <summary>ViewModel for the "Compare with Macs" page.</summary>
public partial class MacLineupViewModel(IPcSnapshotService pc) : ObservableObject
{
    public ObservableCollection<MacRowViewModel> Macs { get; } = [];

    [ObservableProperty] private bool _isLoading = true;
    [ObservableProperty] private string _summary = "";

    /// <summary>Runs each time the page is shown, so changes made on "Your PC" carry over.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            var snapshot = await pc.GetAsync();
            var results = MacLineupLogic.BuildLineupComparison(snapshot.Processor, snapshot.Screen, snapshot.System);

            Macs.Clear();
            foreach (var result in results) Macs.Add(new MacRowViewModel(result, hasDivider: Macs.Count > 0));
            Summary = Describe(results);
        }
        catch
        {
            Summary = "We couldn't check this PC. Go to \"Your PC\" and select Check again.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static string Describe(IReadOnlyList<MacComparisonResult> results)
    {
        if (results.All(r => r.Rows.Count == 0)) return "Your PC didn't report enough to compare.";
        int ahead = results.Count(r => r.Winner == Winner.You), behind = results.Count(r => r.Winner == Winner.Mac);
        int close = results.Count - ahead - behind;
        string counts = (ahead, behind) switch
        {
            (0, 0) => "",
            (_, 0) => $"Your PC is ahead of {ahead} of these {results.Count} Macs. ",
            (0, _) => $"Your PC is behind {behind} of these {results.Count} Macs. ",
            _      => $"Your PC is ahead of {ahead} of these {results.Count} Macs and behind {behind}. ",
        };
        return counts + close switch
        {
            0 => "",
            1 => "With one, it depends on what you need.",
            _ => $"With {close}, it depends on what you need.",
        };
    }
}
