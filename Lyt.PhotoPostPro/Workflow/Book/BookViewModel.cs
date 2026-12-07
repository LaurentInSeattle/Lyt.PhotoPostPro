namespace Lyt.PhotoPostPro.Workflow.Book;

public partial class BookViewModel : ViewModel<BookView>
{
    private readonly PhotoPostProModel model;
    private readonly IToaster toaster;

    public BookViewModel(PhotoPostProModel model, IToaster toaster)
    {
        this.model = model;
        this.toaster = toaster;
        this.BookEditViewModel = new BookEditViewModel(this.model, this.toaster);
        this.BookManageViewModel = new BookManageViewModel(this.model, this.toaster);
    }
    
    [ObservableProperty]
    public partial bool BookPresent { get; set; }

    [ObservableProperty]
    public partial BookEditViewModel BookEditViewModel { get; set; }

    [ObservableProperty]
    public partial BookManageViewModel BookManageViewModel { get; set; }

    public override void Activate(object? activationParameters)
    {
        base.Activate(activationParameters);

        if ( this.model.BookManager.CurrentBook is null )
        {
            this.BookPresent = false;
            this.toaster.Show(
                "No photo book yet! ",
                "Create your first photo book from the 'Tools' area.",
                2_500, InformationLevel.Warning);
            return;
        }

        this.BookPresent = true; 
        this.BookEditViewModel.Activate(activationParameters);
    }

    public override void Deactivate()
    {
        base.Deactivate();
        if (this.model.BookManager.CurrentBook is null)
        {
            return; 
        }

        this.BookEditViewModel.Deactivate();
    }
}
