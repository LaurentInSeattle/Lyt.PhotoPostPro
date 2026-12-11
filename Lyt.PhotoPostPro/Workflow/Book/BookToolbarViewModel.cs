namespace Lyt.PhotoPostPro.Workflow.Book;

public sealed partial class BookToolbarViewModel : 
    ViewModel<BookToolbarView>, 
    IRecipient<BookBrowsingMessage>
{
    public BookToolbarViewModel() => this.Subscribe<BookBrowsingMessage>();

    public void Receive(BookBrowsingMessage message)
        => this.IsBrowsingPdf = message.IsBrowsingPdf; 

    [ObservableProperty]
    public partial bool IsBrowsingPdf { get; set; } = false;

#pragma warning disable CA1822 // Mark members as static
    // RelayCommand's cannot be static 

    [RelayCommand]
    public void OnFullscreen() =>
        new ToolbarCommandMessage(ToolbarCommandMessage.ToolbarCommand.GoFullscreen).Publish();

#pragma warning restore CA1822
}
