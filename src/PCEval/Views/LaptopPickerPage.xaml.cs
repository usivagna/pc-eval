using PCEval.Models;
using PCEval.ViewModels;

namespace PCEval.Views;

/// <summary>A searchable list that covers the window until a laptop is chosen.</summary>
public partial class LaptopPickerPage : ContentPage
{
    // Closing the page while the list is still handling the click crashes it, so carry on after that.
    private readonly TaskCompletionSource<OemSystem?> _choice = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly LaptopPickerViewModel _vm;
    private readonly IDispatcherTimer _typing;

    public LaptopPickerPage(IReadOnlyList<OemSystem> laptops, OemSystem? current)
    {
        InitializeComponent();
        BindingContext = _vm = new LaptopPickerViewModel(laptops, current);
        List.HandlerChanged += (_, _) => MakeListKeyboardFriendly();
        HandlerChanged += (_, _) => CloseOnEscape();

        // Screen readers don't notice that the list changed, so tell them once the typing stops.
        _typing = Dispatcher.CreateTimer();
        _typing.Interval = TimeSpan.FromMilliseconds(800);
        _typing.IsRepeating = false;
        _typing.Tick += (_, _) => SemanticScreenReader.Announce(_vm.CountText);
        _vm.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName != nameof(_vm.CountText)) return;
            _typing.Stop();
            _typing.Start();
        };
    }

    /// <summary>Shows the list and waits. Null means people closed it without choosing.</summary>
    public async Task<OemSystem?> ChooseAsync(INavigation navigation)
    {
        await navigation.PushModalAsync(this);
        SearchBox.Focus();
        var chosen = await _choice.Task;
        _typing.Stop();
        await navigation.PopModalAsync();
        return chosen;
    }

    private void OnChosen(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection is [LaptopChoice choice, ..]) _choice.TrySetResult(choice.Laptop);
    }

    private void OnCancel(object? sender, EventArgs e) => _choice.TrySetResult(null);

    protected override bool OnBackButtonPressed()
    {
        _choice.TrySetResult(null);
        return true;
    }

    private void MakeListKeyboardFriendly()
    {
#if WINDOWS
        if (List.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.ListViewBase list) return;

        // Arrow keys should move through the list. Only Enter, Space or a click chooses.
        if (list is Microsoft.UI.Xaml.Controls.ListView single) single.SingleSelectionFollowsFocus = false;

        // Without this, screen readers read out a class name for every row.
        list.ContainerContentChanging += (_, args) =>
        {
            if (args.ItemIndex >= 0 && args.ItemIndex < _vm.Results.Count)
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(args.ItemContainer, _vm.Results[args.ItemIndex].ReadAloud);
        };
#endif
    }

    /// <summary>The search box keeps Esc to itself, so this catches the key before it gets there.</summary>
    private void CloseOnEscape()
    {
#if WINDOWS
        if (Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement page) return;
        page.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Windows.System.VirtualKey.Escape) return;
            // While a filter's menu is open, Esc only closes that menu.
            if (Microsoft.UI.Xaml.Media.VisualTreeHelper.GetOpenPopupsForXamlRoot(page.XamlRoot)
                .Any(popup => popup.Child is not Microsoft.UI.Xaml.Controls.ToolTip)) return;
            args.Handled = true;
            _choice.TrySetResult(null);
        };
#endif
    }
}
