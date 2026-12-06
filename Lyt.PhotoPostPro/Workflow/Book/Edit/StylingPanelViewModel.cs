namespace Lyt.PhotoPostPro.Workflow.Book.Edit;

using Slots = Model.PhotoBook.Slots;

public partial class StylingPanelViewModel :
    ViewModel<StylingPanelView>,
    IRecipient<BookTextSlotSelectedMessage>,
    IRecipient<BookStylesEditedMessage>    
{
    private const int MinFontSize = 4;
    private const int MaxFontSize = 200;

    private readonly PhotoPostProModel model;
    private bool isProgrammaticUpdate;
    private SlotViewModel? selectedTextSlot;
    private SlotTextStyle? selectedSlotTextStyle;
    private int fontSize = 22;

    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = false;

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
        this.model = model;
        this.SupportedFontFamilies = ToolsStatics.FontFamilies;
        this.Subscribe<BookTextSlotSelectedMessage>();
        this.Subscribe<BookStylesEditedMessage>();

        // Lame but works: Force state changes to prevent 
        // incorrect state displayed on the UI switches 
        this.IsBold = true;
        this.IsBold = false;
        this.IsItalic = true;
        this.IsItalic = false;

        this.UpdateStylesList();
    }

    public void UpdateStylesList()
    {
        // We may NOT have a book 
        var book = this.model.BookManager.CurrentBook;
        if (book is null)
        {
            return;
        }

        var pageColor =
            book.DefaultPageBackground == PageBackground.Black ? Brushes.Black : Brushes.White;
        var styles = book.TextStyles;
        List<TextStyleViewModel> list = [with(styles.Count)];
        foreach (var style in styles)
        {
            TextStyleViewModel textStyleViewModel = new(pageColor, style);
            list.Add(textStyleViewModel);
        }

        With.Flag(ref this.isProgrammaticUpdate, () =>
        {
            // But this is actually needed.
            this.Styles = [with(list)];
        });
    }

    public void Receive(BookStylesEditedMessage message)
    {
        this.UpdateStylesList();
    } 
        
    public void Receive(BookTextSlotSelectedMessage message)
    {
        Debug.WriteLine(" Received : BookTextSlotSelectedMessage");

        this.selectedTextSlot = message.TextSlotViewModel;
        if (this.selectedTextSlot is null)
        {
            // nothing selected 
            this.IsEnabled = false;
            this.selectedSlotTextStyle = null;
            return;
        }

        if (this.selectedTextSlot.Slot is not Slots.TextSlot textSlot)
        {
            // not text , should never happen 
            this.IsEnabled = false;
            this.selectedTextSlot = null;
            this.selectedSlotTextStyle = null;
            return;
        }

        this.IsEnabled = true;
        this.selectedSlotTextStyle = textSlot.Style;

        // Load UI from current style 
        With.Flag(ref this.isProgrammaticUpdate, () =>
        {
            this.fontSize = this.selectedSlotTextStyle.FontSize;
            this.FontSize = this.fontSize.ToString();
            var fontStyle = this.selectedSlotTextStyle.FontStyle;
            bool isBold = fontStyle == BookFontStyle.Bold || fontStyle == BookFontStyle.BoldItalic;
            bool isItalic = fontStyle == BookFontStyle.Italic || fontStyle == BookFontStyle.BoldItalic;

            // Bug in the Toggle switch , we should not have to do that 
            this.View.BoldSwitch.Value = isBold;
            this.View.ItalicSwitch.Value = isItalic;

            var pdfColor = this.selectedSlotTextStyle.Color;
            byte r = pdfColor.Red;
            byte g = pdfColor.Green;
            byte b = pdfColor.Blue;
            this.ForegroundColor = Color.FromRgb(r, g, b);

            // Find matching font family in list
            bool found = false;
            for (int index = 0; index < this.SupportedFontFamilies.Count; ++index)
            {
                var fontFamily = this.SupportedFontFamilies[index];
                if (fontFamily.Name == this.selectedSlotTextStyle.FontFamily)
                {
                    this.SelectedFontFamilyIndex = index;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                // Not found, select first one 
                this.SelectedFontFamilyIndex = 0;
            }
        });

        // Out the With because includes a "with" as well 
        this.ProgrammaticSelectAlignment(this.selectedSlotTextStyle.TextAlignment);

        // Default styles 
        string styleName = textSlot.Style.FriendlyName;
        With.Flag(ref this.isProgrammaticUpdate, () =>
        {
            // Find matching style in list             
            for (int index = 0; index < this.Styles.Count; ++index)
            {
                var styleViewModel = this.Styles[index];
                if (styleViewModel.SlotTextStyle.FriendlyName == styleName)
                {
                    this.SelectedStyleIndex = index;
                    break;
                }
            }
        });
    }

    partial void OnSelectedStyleIndexChanged(int value)
    {
        if (this.isProgrammaticUpdate)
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

        if (value < 0 || value >= this.Styles.Count)
        {
            // out of range,  can happen 
            return;
        }

        var style = this.Styles[value].SlotTextStyle;
        new BookApplyStyleMessage(this.selectedTextSlot, style).Publish();
    }

    partial void OnSelectedFontFamilyIndexChanged(int value)
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        if (value < 0 || value >= this.SupportedFontFamilies.Count)
        {
            // out of range, can happen 
            return;
        }

        this.selectedSlotTextStyle.FontFamily = this.SupportedFontFamilies[value].Name;
        this.UpdateTextSlotStyleInModel();
    }

    [RelayCommand]
    public void OnAlign(object? parameter)
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        if (parameter is string tag)
        {
            BookTextAlignment bookTextAlignment =
                Enum.TryParse(tag, out BookTextAlignment kind) ? kind : BookTextAlignment.Left;
            this.selectedSlotTextStyle.TextAlignment = bookTextAlignment;
            this.UpdateTextSlotStyleInModel();
        }
    }

    private void ProgrammaticSelectAlignment(BookTextAlignment bookTextAlignment)
    {
        string parameter = bookTextAlignment.ToString();
        GlyphButton? glyphButton = this.View.FindChildControlParametrized<GlyphButton>(parameter);
        if (glyphButton is not null)
        {
            With.Flag(ref this.isProgrammaticUpdate, () =>
            {
                if (glyphButton.Group is SelectionGroup group)
                {
                    group.Select(glyphButton);
                }
                else
                {
                    glyphButton.IsSelected = true;
                }
            });
        }
    }

    [RelayCommand]
    public void OnSmallerFont(object? parameter)
    {
        if (parameter is ButtonTag buttonTag && buttonTag == ButtonTag.CountinuousEnd)
        {
            return;
        }

        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        if (this.fontSize == MinFontSize)
        {
            return;
        }

        --this.fontSize;
        if (this.fontSize < MinFontSize)
        {
            this.fontSize = MinFontSize;
        }

        this.UpdateFontSize();
    }

    [RelayCommand]
    public void OnLargerFont(object? parameter)
    {
        if (parameter is ButtonTag buttonTag && buttonTag == ButtonTag.CountinuousEnd)
        {
            return;
        }

        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        if (this.fontSize == MaxFontSize)
        {
            return;
        }

        ++this.fontSize;
        if (this.fontSize > MaxFontSize)
        {
            this.fontSize = MaxFontSize;
        }

        this.UpdateFontSize();
    }

    private void UpdateFontSize()
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        this.FontSize = this.fontSize.ToString();
        this.selectedSlotTextStyle.FontSize = this.fontSize;
        this.UpdateTextSlotStyleInModel();
    }

    partial void OnIsBoldChanged(bool value) => this.UpdateFontStyle();

    partial void OnIsItalicChanged(bool value) => this.UpdateFontStyle();

    private void UpdateFontStyle()
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        BookFontStyle bookFontStyle =
            this.IsBold && this.IsItalic ?
                BookFontStyle.BoldItalic :
                this.IsBold && !this.IsItalic ?
                    BookFontStyle.Bold :
                    !this.IsBold && this.IsItalic ?
                        BookFontStyle.Italic :
                        BookFontStyle.Regular;
        this.selectedSlotTextStyle.FontStyle = bookFontStyle;
        this.UpdateTextSlotStyleInModel();
    }

    
    partial void OnForegroundColorChanged(Color value)
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        byte r = value.R;
        byte g = value.G;
        byte b = value.B;
        this.selectedSlotTextStyle.Colorize(r, g, b);
        this.UpdateTextSlotStyleInModel();
    }

    private void UpdateTextSlotStyleInModel()
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null || this.isProgrammaticUpdate)
        {
            return;
        }

        Schedule.OnUiThread(60, () => 
        {
            var bookManager = this.model.BookManager;
            var textSlot = (TextSlot)this.selectedTextSlot.Slot;
            var page = this.selectedTextSlot.Page;
            bookManager.UpdateTextSlotStyle(page, textSlot, this.selectedSlotTextStyle);
        }, DispatcherPriority.Background); 
    }

    [RelayCommand]
    public void OnApplyToStyle()
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null)
        {
            return;
        }

        var bookManager = this.model.BookManager;
        bookManager.ApplyTextSlotStyleToStyle(this.selectedSlotTextStyle);
    }

    [RelayCommand]
    public void OnAlwaysUseFont()
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null)
        {
            return;
        }

        var bookManager = this.model.BookManager;
        bookManager.ApplyTextSlotFontToAll(this.selectedSlotTextStyle);
    }

    [RelayCommand]
    public void OnAlwaysUseColor()
    {
        if (this.selectedTextSlot is null || this.selectedSlotTextStyle is null)
        {
            return;
        }

        var bookManager = this.model.BookManager;
        bookManager.ApplyTextSlotColorToAll(this.selectedSlotTextStyle);
    }
}
