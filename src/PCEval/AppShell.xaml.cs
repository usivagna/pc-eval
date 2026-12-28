using PCEval.Views;

namespace PCEval;

public partial class AppShell : Shell
{
    /// <summary>
    /// Pages come from DI and are only built when their tab is first opened, so
    /// the comparison pages don't slow down the first look at "Your PC".
    /// </summary>
    public AppShell(IServiceProvider services)
    {
        InitializeComponent();
        OverviewContent.ContentTemplate   = new DataTemplate(services.GetRequiredService<OverviewPage>);
        OemCompareContent.ContentTemplate = new DataTemplate(services.GetRequiredService<OemComparePage>);
        MacLineupContent.ContentTemplate  = new DataTemplate(services.GetRequiredService<MacLineupPage>);
    }
}
