namespace PCEval.Models;

/// <summary>How good something is, worst to best. Decides both the word and the color people see.</summary>
public enum Rating { Unknown, Poor, Weak, Ok, Good, Excellent }

public enum PartKind { Processor, Graphics, Ai, Display, Memory, Storage }

/// <summary>One detail about a part, plus what it means for the person using the PC.</summary>
public record SpecFact(string Label, string Value, string Meaning);

/// <summary>The 1–10 result for one part of the PC, in plain language.</summary>
/// <param name="Score">1–10, or null when the PC didn't report enough to judge.</param>
/// <param name="Headline">One line saying what the score means day to day.</param>
/// <param name="Facts">The details behind the score. The last one always answers "Can I improve it?".</param>
public record PartScore(PartKind Kind, int? Score, string Headline, IReadOnlyList<SpecFact> Facts);

/// <summary>Something people do with a PC, and whether this one is up to it.</summary>
public record UseCase(string Name, string Answer, Rating Rating);

/// <summary>The full result for one PC.</summary>
public record PcReport(
    string DeviceName,
    int? Score,
    string Headline,
    string Summary,
    IReadOnlyList<PartScore> Parts,
    IReadOnlyList<UseCase> Uses)
{
    public PartScore this[PartKind kind] => Parts.First(p => p.Kind == kind);
}
