namespace Lyt.PhotoPostPro.Workflow.Book.Edit;

using Pages = Model.PhotoBook.Pages;

public partial class BookPageViewModel :
    ViewModel<BookPageView>,
    IDropTarget,
    IRecipient<BookGridLinesMessage>,
    IRecipient<BookBindingAreaMessage>,
    IRecipient<BookSafeAreaMessage>,
    IRecipient<BookPageEditedMessage>
{
    private const double ConstBindingAreaWidth = 40;
    private const double ConstBindingAreaHeight = 40;

    public readonly Pages.Page? Page;

    private readonly PhotoPostProModel model;

    [ObservableProperty]
    public partial SolidColorBrush PageBackgroundBrush { get; set; }

    [ObservableProperty]
    public partial SolidColorBrush GridBrush { get; set; }

    [ObservableProperty]
    public partial double GridBrushOpacity { get; set; }

    [ObservableProperty]
    public partial double PageWidth { get; set; }

    [ObservableProperty]
    public partial double PageHeight { get; set; }

    [ObservableProperty]
    public partial bool IsDummy { get; set; }

    [ObservableProperty]
    public partial bool AreVisibleGridLines { get; set; } = true;

    [ObservableProperty]
    public partial bool IsVisibleBindingArea { get; set; } = true;

    [ObservableProperty]
    public partial bool IsVisibleSafeArea { get; set; } = true;

    [ObservableProperty]
    public partial HorizontalAlignment BindingAreaHorizontalAlignment { get; set; }

    [ObservableProperty]
    public partial VerticalAlignment BindingAreaVerticalAlignment { get; set; }

    [ObservableProperty]
    public partial double BindingAreaWidth { get; set; }

    [ObservableProperty]
    public partial double BindingAreaHeight { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<SlotViewModel> Slots { get; set; } = [];

    public BookPageViewModel(PhotoPostProModel model, Pages.Page? page)
    {
        this.model = model;
        this.Page = page;
        this.IsDummy = page is null;

        // ! We do have a book 
        var book = this.model.BookManager.CurrentBook!;
        var size = book.PageSize;
        var pageColor = book.DefaultPageBackground == PageBackground.Black ? Colors.Black : Colors.White;
        this.PageBackgroundBrush = new SolidColorBrush(pageColor);
        var gridColor = book.DefaultPageBackground == PageBackground.Black ? Colors.DarkGray : Colors.Black;
        this.GridBrush = new SolidColorBrush(gridColor);
        this.GridBrushOpacity = book.DefaultPageBackground == PageBackground.Black ? 0.4 : 0.8;
        this.PageWidth = size.Width;
        this.PageHeight = size.Height;

        if (this.IsDummy)
        {
            // Even dummy page needs to be sized 
            this.AreVisibleGridLines = false;
            this.IsVisibleBindingArea = false;
            this.IsVisibleSafeArea = false;
            this.PageBackgroundBrush = new SolidColorBrush(Colors.DarkGray);
            return;
        }

        this.Subscribe<BookGridLinesMessage>();
        this.Subscribe<BookSafeAreaMessage>();
        this.Subscribe<BookBindingAreaMessage>();
        this.Subscribe<BookPageEditedMessage>();
        this.ShowGridLines(show: false);
        this.ShowBindingArea(show: false);
        this.CreateSlots();
    }

    public void Receive(BookGridLinesMessage message) => this.ShowGridLines(message.ShowGridLines);

    public void Receive(BookBindingAreaMessage message) => this.ShowBindingArea(message.ShowBindingArea);

    public void Receive(BookSafeAreaMessage message) => this.ShowSafeArea(message.ShowSafeArea);

    public void Receive(BookPageEditedMessage message)
    {
        if (this.Page != message.Page)
        {
            return;
        }

        Schedule.OnUiThread(65, this.ReceiveBookPageEditedOnUiThread, DispatcherPriority.Background);
    } 

    public void ReceiveBookPageEditedOnUiThread()
    {
        // Save the Id of the selected slot if any 
        Guid slotId = Guid.Empty;
        if (SlotViewModel.SelectedSlot is not null)
        {
            slotId = SlotViewModel.SelectedSlot.Slot.Id;
        }

        try
        {
            this.Slots.Clear();
        }
        catch (Exception ex1)
        {
            Debug.WriteLine("BookPageViewModel.ReceiveBookPageEditedOnUiThread() Exception : " + ex1.Message);

            try
            {
                this.Slots.Clear();
            }
            catch (Exception ex2)
            {
                Debug.WriteLine("BookPageViewModel.ReceiveBookPageEditedOnUiThread() Exception : " + ex2.Message);
            }
        }

        this.CreateSlots();

        // Restore selection 
        if (slotId != Guid.Empty)
        {
            foreach (var slotViewModel in this.Slots)
            {
                if (slotViewModel.Slot.Id == slotId)
                {
                    slotViewModel.Select();
                    break;
                }
            }
        }
    }

    public void ShowGridLines(bool show) => this.AreVisibleGridLines = !this.IsDummy && show;

    public void ShowSafeArea(bool show) => this.IsVisibleSafeArea = !this.IsDummy && show;

    public void ShowBindingArea(bool show)
    {
        var book = this.model.BookManager.CurrentBook;
        if ( book is null || this.Page is null)
        {
            return;
        }

        BookBinding bookBinding = book.BookBinding; 
        if (bookBinding == BookBinding.None)
        {
            this.IsVisibleBindingArea = false;
            return; 
        }

        bool isFrontPage = this.Page.IsFront;
        this.IsVisibleBindingArea = !this.IsDummy && show;
        if (bookBinding == BookBinding.Left)
        {
            // ! we are a page 
            this.BindingAreaWidth = ConstBindingAreaWidth;
            this.BindingAreaHeight = this.PageHeight;
            this.BindingAreaVerticalAlignment = VerticalAlignment.Stretch; 
            this.BindingAreaHorizontalAlignment = isFrontPage ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        }
        else if (bookBinding == BookBinding.Top)
        {
            this.BindingAreaWidth = this.PageWidth;
            this.BindingAreaHeight = ConstBindingAreaHeight;
            this.BindingAreaHorizontalAlignment = HorizontalAlignment.Stretch;
            this.BindingAreaVerticalAlignment = isFrontPage ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        }
    }

    private void CreateSlots()
    {
        if (this.Page is null)
        {
            return;
        }

        // Ensure images slots are below text slots 
        List<SlotViewModel> slotViewModels = []; 

        void CreateSlot (Slot slot)
        {
            var slotViewModel = new SlotViewModel(this.model, this.Page, slot, this);
            slotViewModel.CreateViewAndBind();
            slotViewModels.Add(slotViewModel);
        }

        foreach (var slot in this.Page.Slots)
        {
            if ( slot is ImageSlot)
            {
                CreateSlot (slot);
            }
        }

        foreach (var slot in this.Page.Slots)
        {
            if (slot is TextSlot)
            {
                CreateSlot(slot);
            }
        }

        this.Slots = [with(slotViewModels)]; 
    }

    public bool CanDrop(Point point, object dropped)
    {
        if (this.IsDummy)
        {
            return false;
        }

        // We have a selected ImageSlot on the page we cannnot drop 
        foreach (var slot in this.Slots)
        {
            if (slot.CanDrop(point, dropped))
            {
                slot.Highlight(highlight: true);
                return true;
            }
        }

        return true;
    }

    public void OnDrop(Point point, object droppedObject)
    {
        if (this.Page is null)
        {
            return;
        }

        Debug.WriteLine(droppedObject.GetType().FullName);
        if (droppedObject is not BookImageViewModel bookImageViewModel)
        {
            return;
        }

        Guid imageId = bookImageViewModel.Key;
        if (imageId == Guid.Empty)
        {
            return;
        }

        // Ready for drop 
        Debug.WriteLine(" Dropped Guid : " + imageId.ToString());

        // If we have a selected ImageSlot on the page, this is our actual drop target
        foreach (var slot in this.Slots)
        {
            if (slot.CanDrop(point, droppedObject))
            {
                slot.OnDrop(point, droppedObject);
                return;
            }
        }

        // No image slot selected we edit the entire page 
        this.model.BookManager.AddDroppedImage(this.Page, imageId);
    }
}
