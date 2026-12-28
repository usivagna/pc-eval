namespace PCEval.Models;

public enum Winner { Neither, You, Mac }

/// <summary>How the user's PC compares with one Mac.</summary>
/// <param name="Winner">Who is ahead overall. Needs a lead of at least two rows.</param>
/// <param name="Summary">One line naming what each side wins on.</param>
public record MacComparisonResult(MacConfig Mac, IReadOnlyList<MacComparisonRow> Rows, Winner Winner, string Summary);

/// <summary>One thing compared, e.g. "Memory: 32 GB against 16 GB".</summary>
public record MacComparisonRow(string Metric, string YourValue, string MacValue, Winner Winner)
{
    public string Result => Winner switch
    {
        Winner.You => "Yours is better",
        Winner.Mac => "Mac is better",
        _          => "About the same",
    };
}
