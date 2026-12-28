namespace PCEval.Views;

public partial class FactRow : ContentView
{
    private const double RoomForTwoColumns = 440;

    public FactRow()
    {
        InitializeComponent();
        SizeChanged += (_, _) => FitToWidth();
    }

    /// <summary>Side by side when there's room, stacked when there isn't.</summary>
    private void FitToWidth()
    {
        bool isWide = Width >= RoomForTwoColumns;
        Columns.ColumnDefinitions[0].Width = isWide ? 144 : 0;
        Columns.ColumnSpacing = isWide ? 16 : 0;
        Grid.SetColumnSpan(Heading, isWide ? 1 : 2);
        Grid.SetRow(Body, isWide ? 0 : 1);
    }
}
