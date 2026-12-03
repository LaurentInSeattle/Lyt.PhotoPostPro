namespace Lyt.PhotoPostPro.Workflow.Book.Edit;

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
            Debug.WriteLine(" SlotViewModel Click " + slotViewModel.IsImageSlot); 
            slotViewModel.OnClicked(false);
            e.Handled = true;
        }
    }

    private void OnSlotTextBoxLostFocus(object? sender, global::Avalonia.Input.FocusChangedEventArgs e)
    {
        if (this.DataContext is SlotViewModel slotViewModel)
        {
            slotViewModel.OnTextBoxLostFocus();
            e.Handled = true;
        }
    }
}