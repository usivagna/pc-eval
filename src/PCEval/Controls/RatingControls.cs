using PCEval.Models;

namespace PCEval.Controls;

/// <summary>
/// The one place that says which color each rating gets: traffic-light green, amber and
/// red, in shades that stay readable as text (4.5:1 or better) in light and dark mode.
/// </summary>
internal static class RatingColors
{
    public static (Color Light, Color Dark) For(Rating rating) => rating switch
    {
        Rating.Excellent or Rating.Good => (Color.FromArgb("#0F7B0F"), Color.FromArgb("#6CCB5F")),
        Rating.Ok                       => (Color.FromArgb("#9D5D00"), Color.FromArgb("#FCC419")),
        Rating.Weak or Rating.Poor      => (Color.FromArgb("#C42B1C"), Color.FromArgb("#FF7D7D")),
        _                               => (Color.FromArgb("#5D5D5D"), Color.FromArgb("#C5C5C5")),
    };
}

/// <summary>Text in the color of its rating. Always pair it with a word or number, never color alone.</summary>
public class RatingLabel : Label
{
    public static readonly BindableProperty RatingProperty = BindableProperty.Create(
        nameof(Rating), typeof(Rating), typeof(RatingLabel), Rating.Unknown,
        propertyChanged: (view, _, _) => ((RatingLabel)view).OnRatingChanged());

    public Rating Rating
    {
        get => (Rating)GetValue(RatingProperty);
        set => SetValue(RatingProperty, value);
    }

    protected virtual void OnRatingChanged()
    {
        var (light, dark) = RatingColors.For(Rating);
        this.SetAppThemeColor(TextColorProperty, light, dark);
    }
}

/// <summary>A score and its word side by side, e.g. "8 Good".</summary>
public class ScoreText : HorizontalStackLayout
{
    private readonly RatingLabel _number = new() { Text = "–", VerticalOptions = LayoutOptions.Center };
    private readonly RatingLabel _word = new() { VerticalOptions = LayoutOptions.Center };

    public static readonly BindableProperty ScoreProperty = BindableProperty.Create(
        nameof(Score), typeof(int?), typeof(ScoreText), null,
        propertyChanged: (view, _, _) => ((ScoreText)view).OnScoreChanged());

    public static readonly BindableProperty WhyNotProperty = BindableProperty.Create(
        nameof(WhyNot), typeof(string), typeof(ScoreText), "",
        propertyChanged: (view, _, _) => ((ScoreText)view).OnScoreChanged());

    public int? Score
    {
        get => (int?)GetValue(ScoreProperty);
        set => SetValue(ScoreProperty, value);
    }

    /// <summary>Shown instead of the word when there is no score, e.g. "No screen".</summary>
    public string WhyNot
    {
        get => (string)GetValue(WhyNotProperty);
        set => SetValue(WhyNotProperty, value);
    }

    public ScoreText()
    {
        Spacing = 7;
        _number.SetDynamicResource(StyleProperty, "RowTitleText");
        _number.FontSize = 20;
        _word.SetDynamicResource(StyleProperty, "CaptionText");
        Children.Add(_number);
        Children.Add(_word);
    }

    private void OnScoreChanged()
    {
        var rating = Services.PcScoreLogic.RatingFor(Score);
        _number.Text = Score?.ToString() ?? "–";
        _word.Text = Score is null ? WhyNot : Services.PcScoreLogic.Word(rating);
        _number.Rating = _word.Rating = rating;
    }
}

/// <summary>A check, dash or cross for "yes", "sort of" and "no".</summary>
public class RatingIcon : RatingLabel
{
    protected override void OnRatingChanged()
    {
        base.OnRatingChanged();
        Text = Rating switch
        {
            Rating.Excellent or Rating.Good => "\uE73E",
            Rating.Ok                       => "\uE738",
            _                               => "\uE711",
        };
    }
}

/// <summary>Names the five steps of the scale under the big score bar and highlights the current one.</summary>
public class RatingScale : Grid
{
    private static readonly Rating[] Steps = [Rating.Poor, Rating.Weak, Rating.Ok, Rating.Good, Rating.Excellent];

    public static readonly BindableProperty RatingProperty = BindableProperty.Create(
        nameof(Rating), typeof(Rating), typeof(RatingScale), Rating.Unknown,
        propertyChanged: (view, _, _) => ((RatingScale)view).Highlight());

    public Rating Rating
    {
        get => (Rating)GetValue(RatingProperty);
        set => SetValue(RatingProperty, value);
    }

    public RatingScale()
    {
        ColumnSpacing = ScoreMeter.LargeGap;
        foreach (var step in Steps)
        {
            ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var label = new RatingLabel { Text = Services.PcScoreLogic.Word(step), HorizontalTextAlignment = TextAlignment.Center };
            label.SetDynamicResource(StyleProperty, "CaptionText");
            // The headline already says this in words, so screen readers can skip the legend.
            AutomationProperties.SetIsInAccessibleTree(label, false);
            this.Add(label, ColumnDefinitions.Count - 1);
        }
    }

    private void Highlight()
    {
        for (int i = 0; i < Steps.Length; i++)
        {
            var label = (RatingLabel)Children[i];
            bool isCurrent = Steps[i] == Rating;
            label.Rating = isCurrent ? Rating : Rating.Unknown;
            label.FontAttributes = isCurrent ? FontAttributes.Bold : FontAttributes.None;
        }
    }
}

/// <summary>Ten blocks, filled up to the score.</summary>
public class ScoreMeter : GraphicsView, IDrawable
{
    private const int Blocks = 10;
    internal const float LargeGap = 5;

    private double _filled;

    public static readonly BindableProperty ScoreProperty = BindableProperty.Create(
        nameof(Score), typeof(int?), typeof(ScoreMeter), null,
        propertyChanged: (view, _, _) => ((ScoreMeter)view).OnScoreChanged());

    public static readonly BindableProperty FillsUpProperty = BindableProperty.Create(
        nameof(FillsUp), typeof(bool), typeof(ScoreMeter), false);

    private static readonly BindableProperty FillColorProperty = BindableProperty.Create(
        "FillColor", typeof(Color), typeof(ScoreMeter), Colors.Gray, propertyChanged: Redraw);

    private static readonly BindableProperty TrackColorProperty = BindableProperty.Create(
        "TrackColor", typeof(Color), typeof(ScoreMeter), Colors.LightGray, propertyChanged: Redraw);

    public int? Score
    {
        get => (int?)GetValue(ScoreProperty);
        set => SetValue(ScoreProperty, value);
    }

    /// <summary>Fill block by block when the score arrives, instead of all at once.</summary>
    public bool FillsUp
    {
        get => (bool)GetValue(FillsUpProperty);
        set => SetValue(FillsUpProperty, value);
    }

    public ScoreMeter()
    {
        Drawable = this;
        InputTransparent = true;
        BackgroundColor = Colors.Transparent;
        // The number next to it says the same thing.
        AutomationProperties.SetIsInAccessibleTree(this, false);
        this.SetAppThemeColor(TrackColorProperty, Color.FromArgb("#DADADA"), Color.FromArgb("#454545"));
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        float gap = area.Height > 12 ? LargeGap : 3;
        float width = (area.Width - gap * (Blocks - 1)) / Blocks;
        float corner = Math.Min(4, area.Height / 3);
        for (int i = 0; i < Blocks; i++)
        {
            canvas.FillColor = (Color)GetValue(i < _filled ? FillColorProperty : TrackColorProperty);
            canvas.FillRoundedRectangle(area.X + i * (width + gap), area.Y, width, area.Height, corner);
        }
    }

    private void OnScoreChanged()
    {
        var (light, dark) = RatingColors.For(Services.PcScoreLogic.RatingFor(Score));
        this.SetAppThemeColor(FillColorProperty, light, dark);

        int target = Score ?? 0;
        this.AbortAnimation("fill");
        if (FillsUp && SystemMotion.IsEnabled)
            new Animation(value => { _filled = Math.Round(value); Invalidate(); }, 0, target, Easing.CubicOut)
                .Commit(this, "fill", length: 600);
        else
            _filled = target;
        Invalidate();
    }

    private static void Redraw(BindableObject view, object oldValue, object newValue) => ((ScoreMeter)view).Invalidate();
}

/// <summary>Follows the "Animation effects" setting in Windows accessibility options.</summary>
internal static class SystemMotion
{
#if WINDOWS
    public static bool IsEnabled { get; } = new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
#else
    public static bool IsEnabled => true;
#endif
}
