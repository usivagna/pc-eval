using PCEval.ViewModels;

namespace PCEval.Views;

public partial class OemComparePage : ContentPage
{
    private const double NarrowestTable = 720;
    private readonly OemCompareViewModel _vm;

    public OemComparePage(OemCompareViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = _vm;
        Body.SizeChanged += (_, _) => FitTables();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadCommand.Execute(null);
    }

    /// <summary>
    /// Content of a sideways-scrolling view doesn't stretch by itself, so give the tables
    /// the page's width, but never less than they need to stay readable.
    /// </summary>
    private void FitTables()
    {
        double available = Body.Width - Body.Padding.HorizontalThickness - 2;
        ScoreTable.WidthRequest = Math.Max(NarrowestTable, available);
        SpecTable.WidthRequest = Math.Max(NarrowestTable, available - 8);
    }
}
