namespace Lyt.PhotoPostPro.Workflow.Book.Edit;

using global::Avalonia.Input; 

public partial class SlotView : View
{
    public SlotView()
    {
        this.InitializeComponent();
        this.OuterGrid.PointerPressed += this.OnPointerPressed;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (this.DataContext is SlotViewModel slotViewModel)
        {
            // Debug.WriteLine(" SlotViewModel Click " + slotViewModel.IsImageSlot);
            slotViewModel.OnClicked(false);
            e.Handled = true;
        }
    }

    private void OnSlotTextBoxLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (this.DataContext is SlotViewModel slotViewModel)
        {
            slotViewModel.OnTextBoxLostFocus();
            e.Handled = true;
        }
    }

    private void OnSlotTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            // Clear focus via the TopLevel FocusManager
            // The text box will then receive 'Lost Focus' and the slot will get a notification 
            IFocusManager? focusManager = TopLevel.GetTopLevel(this)?.FocusManager;
            focusManager?.Focus(null);

            e.Handled = true;
        }
    }
}