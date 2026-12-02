namespace Lyt.PhotoPostPro.Workflow.Book.Edit;

using static Lyt.PhotoPostPro.Workflow.Tools.ToolsStatics;

using Books = Model.PhotoBook;
using Pages = Model.PhotoBook.Pages;
using Slots = Model.PhotoBook.Slots;

public partial class StylingPanelViewModel :
    ViewModel<StylingPanelView>,
    IRecipient<BookTextSlotSelectedMessage>
{
    private bool isProgammaticUpdate;
    private SlotViewModel? selectedTextSlot; 
    private int fontSize = 22;

    [ObservableProperty]
    // The collection of styles in the list box
    public partial ObservableCollection<TextStyleViewModel> Styles { get; set; } = [];

    [ObservableProperty]
    // SelectedIndex in the styles list box  
    public partial int SelectedStyleIndex { get; set; }

    [ObservableProperty]
    public partial List<FontFamily> SupportedFontFamilies { get; set; }

    [ObservableProperty]
    public partial int SelectedFontFamilyIndex { get; set; }

    [ObservableProperty]
    public partial Color ForegroundColor { get; set; } = Color.FromUInt32(0xFF_FF_FF_FF); // Pure White 

    [ObservableProperty]
    public partial string FontSize { get; set; } = "22";

    [ObservableProperty]
    public partial bool IsBold { get; set; } = false;

    [ObservableProperty]
    public partial bool IsItalic { get; set; } = false;

    public StylingPanelViewModel(PhotoPostProModel model)
    {
        this.SupportedFontFamilies = FontFamilies();

        this.Subscribe<BookTextSlotSelectedMessage>();

        this.Update(model); 
    }

    public void Update (PhotoPostProModel model)
    {
        // ! We have a book 
        var book = model.BookManager.CurrentBook!;
        var pageColor =
            book.DefaultPageBackground == PageBackground.Black ? Brushes.Black : Brushes.White;
        var styles = model.TextStyles.AvailableSlotTextStyles;
        List<TextStyleViewModel> list = [with(styles.Count)];
        foreach (var style in styles)
        {
            TextStyleViewModel textStyleViewModel = new(pageColor, style);
            list.Add(textStyleViewModel);
        }

        this.Styles = [with(list)];
    }

    public void Receive(BookTextSlotSelectedMessage message)
    {
        this.selectedTextSlot = message.TextSlotViewModel; 
        if (this.selectedTextSlot is null)
        {
            // nothing selected 
            return; 
        }

        if (this.selectedTextSlot.Slot is not Slots.TextSlot textSlot)
        {
            // not text , should never happen 
            return;
        }

        string styleName = textSlot.Style.FriendlyName; 
        With.Flag(ref this.isProgammaticUpdate, () =>
        {
            // Find matching style in list             
            for (int index = 0; index < this.Styles.Count; ++index)
            {
                var styleViewModel = this.Styles[index]; 
                if ( styleViewModel.SlotTextStyle.FriendlyName == styleName)
                {
                    this.SelectedStyleIndex = index;
                    break; 
                }
            }
        }); 
    }

    partial void OnSelectedStyleIndexChanged(int value)
    {
        if (this.isProgammaticUpdate)
        {
            return; 
        }

        if (this.selectedTextSlot is null)
        {
            // nothing selected 
            return;
        }

        if (this.selectedTextSlot.Slot is not Slots.TextSlot)
        {
            // not a text slot, should never happen 
            return;
        }

        var style = this.Styles[value].SlotTextStyle;
        new BookApplyStyleMessage(this.selectedTextSlot, style).Publish(); 
    }
    
    [RelayCommand]
    public void OnApplyToStyle()
    {
    }

    [RelayCommand]
    public void OnLeftAlign()
    {
    }

    [RelayCommand]
    public void OnCenterAlign()
    {
    }

    [RelayCommand]
    public void OnRightAlign()
    {
    }

    [RelayCommand]
    public void OnSmallerFont()
    {
        -- this.fontSize;
        this.FontSize = this.fontSize.ToString();
    }

    [RelayCommand]
    public void OnLargerFont()
    {
        ++this.fontSize;
        this.FontSize = this.fontSize.ToString();
    }

    partial void OnIsBoldChanged ( bool value)
    {

    }

    partial void OnIsItalicChanged(bool value)
    {

    }
}
