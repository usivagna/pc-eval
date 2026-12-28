using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCEval.Models;
using PCEval.Services;

namespace PCEval.ViewModels;

/// <summary>One expandable row on the "Your PC" page.</summary>
public partial class PartViewModel(PartKind kind) : ObservableObject
{
    public PartKind Kind => kind;
    public string Name => PcScoreLogic.NameOf(kind).Name;
    public string Abbreviation => PcScoreLogic.NameOf(kind).Abbreviation;
    public string Explanation => PcScoreLogic.Explain(kind);

    // Every icon here is in both the Windows 11 and the Windows 10 icon font.
    public string Icon => kind switch
    {
        PartKind.Processor => "\uE950",
        PartKind.Graphics  => "\uE7FC",
        PartKind.Ai        => "\uF4A5",
        PartKind.Display   => "\uE7F4",
        PartKind.Memory    => "\uE964",
        _                  => "\uEDA2",
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoreText), nameof(Rating), nameof(Word), nameof(Facts), nameof(ReadAloud))]
    private PartScore? _part;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Chevron), nameof(Facts), nameof(ReadAloud))]
    private bool _isExpanded;

    public string ScoreText => Part?.Score?.ToString() ?? "–";
    public Rating Rating => PcScoreLogic.RatingFor(Part?.Score);
    public string Word => PcScoreLogic.Word(Rating);
    public string Chevron => IsExpanded ? "\uE70E" : "\uE70D";

    /// <summary>Empty until the row is opened, so closed rows cost nothing to show.</summary>
    public IReadOnlyList<SpecFact> Facts => IsExpanded && Part is not null ? Part.Facts : [];

    /// <summary>The whole row as one sentence for screen readers.</summary>
    public string ReadAloud
    {
        get
        {
            string score = Part?.Score is int s ? $"{s} out of 10, {Word}" : Word;
            return $"{Name}, {score}. {Part?.Headline} {(IsExpanded ? "Hide details" : "Show details")}";
        }
    }

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;
}
