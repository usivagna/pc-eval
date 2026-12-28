namespace PCEval.Views;

/// <summary>
/// A scored row that opens to explain itself. Bind it to a <see cref="ViewModels.PartViewModel"/>.
/// </summary>
public partial class PartRow : ContentView
{
    private const double RoomForMeter = 600;

    public PartRow()
    {
        InitializeComponent();
        SizeChanged += (_, _) => FitToWidth();
    }

    /// <summary>Optional controls shown under the details, with the page's own binding context.</summary>
    public View? Extra
    {
        get => ExtraHost.Content;
        set => ExtraHost.Content = value;
    }

    /// <summary>In a narrow window the bar goes first. The number and word say the same thing.</summary>
    private void FitToWidth()
    {
        bool isWide = Width >= RoomForMeter;
        Meter.IsVisible = isWide;
        Details.Padding = isWide ? new Thickness(60, 0, 32, 18) : new Thickness(12, 0, 12, 14);
    }
}
