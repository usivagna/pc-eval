using PCEval.Models;
using PCEval.ViewModels;

namespace PCEval.Views;

/// <summary>A searchable list that covers the window until a laptop is chosen.</summary>
public partial class LaptopPickerPage : ContentPage
{
    // Closing the page while the list is still handling the click crashes it, so carry on after that.
    private readonly TaskCompletionSource<OemSystem?> _choice = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public LaptopPickerPage(IReadOnlyList<OemSystem> laptops, OemSystem? current)
    {
        InitializeComponent();
        BindingContext = new LaptopPickerViewModel(laptops, current);
        List.HandlerChanged += (_, _) => MakeListKeyboardFriendly();
    }

    /// <summary>Shows the list and waits. Null means people closed it without choosing.</summary>
    public async Task<OemSystem?> ChooseAsync(INavigation navigation)
    {
        await navigation.PushModalAsync(this);
        SearchBox.Focus();
        var chosen = await _choice.Task;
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
            if (args.ItemIndex >= 0 && args.ItemIndex < ((LaptopPickerViewModel)BindingContext).Results.Count)
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(args.ItemContainer, ((LaptopPickerViewModel)BindingContext).Results[args.ItemIndex].ReadAloud);
        };

        var escape = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = Windows.System.VirtualKey.Escape };
        escape.Invoked += (_, args) => { args.Handled = true; _choice.TrySetResult(null); };
        list.KeyboardAccelerators.Add(escape);
#endif
    }
}
