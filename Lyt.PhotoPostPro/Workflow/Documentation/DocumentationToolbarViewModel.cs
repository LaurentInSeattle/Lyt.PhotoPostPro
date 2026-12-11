namespace Lyt.PhotoPostPro.Workflow.Documentation;

public sealed record class DocPageNavigateMessage(
    DocPageNavigateMessage.NavigateTo Navigate, int PageNumber = 1)
{
    public enum NavigateTo
    {
        First,
        Previous,
        Next,
        Last,
        PageNumber,
        Close,
    }
}

public sealed partial class DocumentationToolbarViewModel :
    ViewModel<DocumentationToolbarView>,
    IRecipient<PdfPageInViewMessage>,
    IRecipient<PdfLoadedStatusMessage>
{
    [ObservableProperty]
    public partial string CurrentPage { get; set; } = string.Empty;

    public DocumentationToolbarViewModel()
    {
        this.Subscribe<PdfPageInViewMessage>();
        this.Subscribe<PdfLoadedStatusMessage>();
    }

#pragma warning disable CA1822 // Mark members as static
    // RelayCommand's cannot be static 

    [RelayCommand]
    public void OnBack() =>
        new DocPageNavigateMessage(DocPageNavigateMessage.NavigateTo.Close).Publish();

    [RelayCommand]
    public void OnFirst() =>
        new DocPageNavigateMessage(DocPageNavigateMessage.NavigateTo.First).Publish();

    [RelayCommand]
    public void OnPrevious() =>
        new DocPageNavigateMessage(DocPageNavigateMessage.NavigateTo.Previous).Publish();

    [RelayCommand]
    public void OnNext() =>
        new DocPageNavigateMessage(DocPageNavigateMessage.NavigateTo.Next).Publish();

    [RelayCommand]
    public void OnLast() =>
        new DocPageNavigateMessage(DocPageNavigateMessage.NavigateTo.Last).Publish();

    [RelayCommand]
    public void OnFullscreen() =>
        new ToolbarCommandMessage(ToolbarCommandMessage.ToolbarCommand.GoFullscreen).Publish();

#pragma warning restore CA1822

    public void Receive(PdfPageInViewMessage message)
    {
        int pageNumber = message.PageNumber;
        int pageCount = message.PageCount;

        if (message.IsSinglePage)
        {
            this.CurrentPage = string.Format("{0} / {1}", pageNumber, pageCount);
        }
        else
        {
            if (pageNumber == pageCount)
            {
                this.CurrentPage = string.Format("{0} / {1}", pageNumber, pageCount);
            }
            else
            {
                this.CurrentPage = string.Format("{0}-{1} / {2}", pageNumber, 1 + pageNumber, pageCount);
            }
        }
    }

    public void Receive(PdfLoadedStatusMessage message)
        // Need to wait because the activation system will make the toolbar visible 
        // Hackish / Danger !  60 can be not long enough sometimes 
        => Schedule.OnUiThread(90, () =>
            {
                bool isComplete = message.Complete;
                this.View.IsVisible = isComplete;
                this.View.Opacity = isComplete ? 1.0 : 0.0; 
            }, DispatcherPriority.Background);
}
