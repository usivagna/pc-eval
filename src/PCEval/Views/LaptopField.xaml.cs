using PCEval.ViewModels;

namespace PCEval.Views;

public partial class LaptopField : Border
{
    public LaptopField() => InitializeComponent();

    /// <summary>When the list closes, keyboard focus comes back here. Otherwise it jumps to the first tab.</summary>
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is not LaptopSlot slot) return;
        slot.ChooseCommand.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(slot.ChooseCommand.IsRunning) && !slot.ChooseCommand.IsRunning)
                Dispatcher.Dispatch(() => Opener.Focus());
        };
    }
}
