namespace Lyt.PhotoPostPro.Workflow.Documentation;

using global::Avalonia.Controls.Presenters;

public partial class DocumentView : View
{
    private int pdfPageInView;
    private bool isSinglePageView;

    private ScrollViewer? scrollViewer;
    private ItemsControl? itemsControl;

    public DocumentView() : base() => this.Initialize(isSinglePageView: true);

    public void Initialize (bool isSinglePageView)
    {
        this.pdfPageInView = -1;
        this.isSinglePageView = isSinglePageView;

        this.SinglePagesScrollViewer.ScrollChanged -= this.OnScrollViewerScrollChanged;
        this.DoublePagesScrollViewer.ScrollChanged -= this.OnScrollViewerScrollChanged;
        if (isSinglePageView)
        {
            this.scrollViewer = this.SinglePagesScrollViewer;
            this.itemsControl = this.SinglePagesItemControl;
            this.SinglePagesScrollViewer.ScrollChanged += this.OnScrollViewerScrollChanged;
        }
        else
        {
            this.scrollViewer = this.DoublePagesScrollViewer;
            this.itemsControl = this.DoublePagesItemControl;
            this.DoublePagesScrollViewer.ScrollChanged += this.OnScrollViewerScrollChanged;
        }
    }

    private void OnScrollViewerScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if( (this.scrollViewer is null) || (this.itemsControl is null))
        {
            return;
        }

        void PublishPageNumberIfChanged(DocPageViewModel docPageViewModel)
        {
            int page = docPageViewModel.PageNumber;
            if (page != this.pdfPageInView)
            {
                int pageCount = this.itemsControl.ItemCount;
                new PdfPageInViewMessage(page, pageCount).Publish();
                this.pdfPageInView = page;
            }
        }

        void PublishDoublePageNumberIfChanged(DocDoublePageViewModel docDoublePageViewModel)
        {
            int page = docDoublePageViewModel.PageNumber;
            if (page != this.pdfPageInView)
            {
                int pageCount = this.itemsControl.ItemCount *2 ;
                if ( this.DataContext is DocumentViewModel documentViewModel)
                {
                    pageCount = documentViewModel.DocumentPageCount;
                }

                new PdfPageInViewMessage(page, pageCount, IsSinglePage:false).Publish();
                this.pdfPageInView = page;
            }
        }

        var controls = this.itemsControl.GetRealizedContainers().ToList();
        if (controls.Count == 0)
        {
            // Happens when the pages are about to load and user shake the mouse
            return;
        }

        if (controls.Count == 1)
        {
            // Very common case when the application window is large enough
            if ((controls[0] is ContentPresenter presenter) && 
                (presenter.Content is DocPageViewModel docPageViewModel))
            {
                PublishPageNumberIfChanged(docPageViewModel);
            }

            return;
        }

        double bestVisibleRatio = double.MinValue;
        DocPageViewModel? bestDocPageViewModel = null;
        DocDoublePageViewModel? bestDocDoublePageViewModel = null;
        var viewport = this.scrollViewer.Viewport;
        foreach (var control in controls)
        {
            if (control is not ContentPresenter presenter)
            {
                continue;
            }

            object? content = presenter.Content;
            if ((content is not DocPageViewModel ) &&  (content is not DocDoublePageViewModel ))
            {
                continue;
            }

            var transform = control.TransformToVisual(this.scrollViewer);
            if (transform is null)
            {
                continue;
            }

            var itemRect = new Rect(control.Bounds.Size).TransformToAABB(transform.Value);
            var viewportRect = new Rect(0, 0, viewport.Width, viewport.Height);
            Rect intersection = itemRect.Intersect(viewportRect);
            double visibleRatio =
                (intersection.Width * intersection.Height) / (itemRect.Width * itemRect.Height);
            if (visibleRatio > bestVisibleRatio)
            {
                bestVisibleRatio = visibleRatio;
                if ( this.isSinglePageView && content is DocPageViewModel docPageViewModel)
                {
                    bestDocPageViewModel = docPageViewModel;
                }
                else if (!this.isSinglePageView && content is DocDoublePageViewModel docDoublePageViewModel)
                {
                    bestDocDoublePageViewModel = docDoublePageViewModel;
                }
            }
        }

        if (bestDocPageViewModel is not null)
        {
            PublishPageNumberIfChanged(bestDocPageViewModel);
        }
        
        if (bestDocDoublePageViewModel is not null)
        {
            PublishDoublePageNumberIfChanged(bestDocDoublePageViewModel);
        }
    }
}