namespace Lyt.PhotoPostPro.Workflow.Documentation;

using global::Avalonia.Controls.Presenters;

public sealed partial class DocumentViewModel :
    ViewModel<DocumentView>,
    IRecipient<PdfPageLoadedMessage>,
    IRecipient<PdfLoadedStatusMessage>,
    IRecipient<PdfPageInViewMessage>,
    IRecipient<DocPageNavigateMessage>,
    IRecipient<HotKeyMessage>
{
    public sealed record class PageThumbnail(int PageNumber, Bitmap Bitmap);

    private int currentPageIndex;
    private int documentPageCount;
    private Bitmap? oddPage;

    public int DocumentPageCount => this.documentPageCount;

    [ObservableProperty]
    public partial bool IsSinglePageView { get; set; }

    // The collection of pages in the film strip 
    [ObservableProperty]
    public partial ObservableCollection<PageThumbnail> PageThumbnails { get; set; } = [];

    // The collection of full single pages in the main area
    [ObservableProperty]
    public partial ObservableCollection<DocPageViewModel> Pages { get; set; } = [];

    // The collection of double pages in the main area
    [ObservableProperty]
    public partial ObservableCollection<DocDoublePageViewModel> DoublePages { get; set; } = [];

    [ObservableProperty]
    // SelectedIndex in the film strip 
    public partial int SelectedThumbnailIndex { get; set; }

    public DocumentViewModel() => this.currentPageIndex = -1;

    internal void Open(Document document, bool isSinglePageView = true)
    {
        this.SubscribeToAllEvents();
        PdfLoader.BeginLoadDocument(document);
        this.currentPageIndex = -1;
        this.oddPage = null;
        this.documentPageCount = 0;
        this.IsSinglePageView = isSinglePageView;
    }

    internal void Open(string filePath, bool isSinglePageView = true)
    {
        this.SubscribeToAllEvents();
        PdfLoader.BeginLoadDocument(filePath);
        this.currentPageIndex = -1;
        this.oddPage = null;
        this.documentPageCount = 0;
        this.IsSinglePageView = isSinglePageView;
    }

    private void SubscribeToAllEvents()
    {
        this.Subscribe<PdfPageLoadedMessage>();
        this.Subscribe<PdfLoadedStatusMessage>();
        this.Subscribe<PdfPageInViewMessage>();
        this.Subscribe<DocPageNavigateMessage>();
        this.Subscribe<HotKeyMessage>();
    }

    internal void Close()
    {
        PdfLoader.Unload();

        this.Pages.Clear();
        this.DoublePages.Clear();
        this.PageThumbnails.Clear();
        this.oddPage = null;

        this.Unregister<PdfPageLoadedMessage>();
        this.Unregister<PdfLoadedStatusMessage>();
        this.Unregister<PdfPageInViewMessage>();
        this.Unregister<DocPageNavigateMessage>();
        this.Unregister<HotKeyMessage>();
    }

    public void Receive(HotKeyMessage message)
    {
        if (message.Key == Key.PageDown)
        {
            if (this.SelectedThumbnailIndex < this.Pages.Count - 1)
            {
                ++this.SelectedThumbnailIndex;
            }
        }
        else if (message.Key == Key.PageUp)
        {
            if (this.SelectedThumbnailIndex > 0)
            {
                --this.SelectedThumbnailIndex;
            }
        }
    }

    public void Receive(PdfPageLoadedMessage message)
        => Dispatch.OnUiThread(() => { this.ReceiveOnUiThread(message); }, DispatcherPriority.Background);

    public void Receive(PdfLoadedStatusMessage message)
        => Dispatch.OnUiThread(() => { this.ReceiveOnUiThread(message); }, DispatcherPriority.Background);

    public void ReceiveOnUiThread(PdfPageLoadedMessage message)
    {
        if (this.documentPageCount == 0)
        {
            this.View.Initialize(this.IsSinglePageView);
        }

        var page = message.PdfPage;
        ++this.documentPageCount;
        var pageThumbnail = new PageThumbnail(page.PageNumber, page.Thumbnail);
        this.PageThumbnails.Add(pageThumbnail);

        if (this.IsSinglePageView)
        {
            this.Pages.Add(new DocPageViewModel(page.PageNumber, page.Page));
            new PdfPageInViewMessage(1 + this.currentPageIndex, this.Pages.Count).Publish();
        }
        else
        {
            if (page.PageNumber % 2 == 1)
            {
                this.oddPage = page.Page;
            }
            else
            {
                if (this.oddPage is null)
                {
                    // Should never happen
                    return;
                }

                this.DoublePages.Add(new DocDoublePageViewModel(this.documentPageCount - 1, this.oddPage, page.Page));
                this.oddPage = null;
                new PdfPageInViewMessage(
                    1 + this.currentPageIndex, this.DoublePages.Count, IsSinglePage: false).Publish();
            }
        }
    }

    public void ReceiveOnUiThread(PdfLoadedStatusMessage message)
    {
        if (message.Complete)
        {
            if (!this.IsSinglePageView && this.oddPage != null)
            {
                // We need to add the last odd page as a double page with a blank right page
                this.DoublePages.Add(new DocDoublePageViewModel(this.documentPageCount, this.oddPage, null));
                this.oddPage = null;
            }

            new PdfPageInViewMessage(
                1 + this.currentPageIndex, this.documentPageCount, IsSinglePage: this.IsSinglePageView).Publish();
        }
    }

    public void Receive(PdfPageInViewMessage message)
    {
        Debug.WriteLine(" Page in view: " + message.PageNumber.ToString());
        this.currentPageIndex = message.PageNumber - 1;
    }

    partial void OnSelectedThumbnailIndexChanged(int value)
    {
        this.currentPageIndex = this.SelectedThumbnailIndex;
        this.NavigateTo(this.SelectedThumbnailIndex);
    }

    public void Receive(DocPageNavigateMessage message)
    {
        int pageCount = this.documentPageCount;
        int offset = this.IsSinglePageView ? 1 : 2;

        int newPageIndex;
        switch (message.Navigate)
        {
            case DocPageNavigateMessage.NavigateTo.First:
                newPageIndex = 0;
                break;

            case DocPageNavigateMessage.NavigateTo.Previous:
                newPageIndex = this.currentPageIndex - offset;
                if (newPageIndex < 0)
                {
                    newPageIndex = 0;
                }

                break;

            case DocPageNavigateMessage.NavigateTo.Next:
                newPageIndex = this.currentPageIndex + offset;
                if (newPageIndex >= pageCount)
                {
                    newPageIndex = pageCount - 1;
                }

                break;

            case DocPageNavigateMessage.NavigateTo.Last:
                newPageIndex = pageCount - 1;
                break;

            default:
            case DocPageNavigateMessage.NavigateTo.PageNumber:
            case DocPageNavigateMessage.NavigateTo.Close:
                return;
        }

        if (newPageIndex >= 0 && newPageIndex < pageCount)
        {
            this.NavigateTo(newPageIndex);
            this.currentPageIndex = newPageIndex;
        }
    }

    private void NavigateTo(int pageIndex)
    {
        if (this.IsSinglePageView)
        {
            // First we scroll into view so that the page gets realized 
            this.View.SinglePagesItemControl.ScrollIntoView(pageIndex);
            Schedule.OnUiThread(60, () =>
            {
                // Then we bring into view the page once it gets realized 
                var container = this.View.SinglePagesItemControl.ContainerFromIndex(pageIndex);
                if (container is ContentPresenter contentPresenter)
                {
                    // Now realized 
                    object? content = contentPresenter.Content;
                    if (content is DocPageViewModel pageVm && pageVm.IsBound)
                    {
                        // Bring only the top pixels of the page into view                        
                        var view = pageVm.View;
                        var topRegion = new Rect(0, 0, view.Bounds.Width, 2);
                        view?.BringIntoView(topRegion);
                    }
                }
            }, DispatcherPriority.Background);
        }
        else
        {
            pageIndex /= 2; // Convert to double page index

            // First we scroll into view so that the page gets realized 
            this.View.DoublePagesItemControl.ScrollIntoView(pageIndex);
            Schedule.OnUiThread(60, () =>
            {
                // Then we bring into view the page once it gets realized 
                var container = this.View.DoublePagesItemControl.ContainerFromIndex(pageIndex);
                if (container is ContentPresenter contentPresenter)
                {
                    // Now realized 
                    object? content = contentPresenter.Content;
                    if (content is DocDoublePageViewModel pageVm && pageVm.IsBound)
                    {
                        // Bring only the top pixels of the page into view                        
                        var view = pageVm.View;
                        var topRegion = new Rect(0, 0, view.Bounds.Width, 2);
                        view?.BringIntoView(topRegion);
                    }
                }
            }, DispatcherPriority.Background);
        }
    }
}
