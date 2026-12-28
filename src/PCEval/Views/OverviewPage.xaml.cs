using PCEval.ViewModels;

namespace PCEval.Views;

public partial class OverviewPage : ContentPage
{
    private readonly OverviewViewModel _vm;

    public OverviewPage(OverviewViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = _vm;
        DisplayRow.Extra = new ScreenOptions { BindingContext = _vm };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_vm.Report is null)
            _vm.LoadCommand.Execute(null);
    }
}
