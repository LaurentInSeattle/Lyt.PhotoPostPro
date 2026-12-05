namespace Lyt.PhotoPostPro.Workflow.Documentation;

using global::Avalonia.Controls.Presenters;

public partial class DocumentView : View
{
    private int pdfPageInView = -1;

    public DocumentView() : base()
    {
        this.SinglePagesScrollViewer.ScrollChanged += this.OnScrollViewerScrollChanged;
        this.DoublePagesScrollViewer.ScrollChanged += this.OnScrollViewerScrollChanged;
    }

    private void OnScrollViewerScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        void PublishPageNumberIfChanged(DocPageViewModel docPageViewModel)
        {
            int page = docPageViewModel.PageNumber;
            if (page != this.pdfPageInView)
            {
                int pageCount = this.SinglePagesItemControl.ItemCount;
                new PdfPageInViewMessage(page, pageCount).Publish();
                this.pdfPageInView = page;
            }
        }

        var controls = this.SinglePagesItemControl.GetRealizedContainers().ToList();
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
        var viewport = this.SinglePagesScrollViewer.Viewport;
        foreach (var control in controls)
        {
            if ((control is not ContentPresenter presenter) ||
                (presenter.Content is not DocPageViewModel docPageViewModel))
            {
                continue;
            }

            // TODO ! 
            var transform = control.TransformToVisual(this.SinglePagesScrollViewer);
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
                bestDocPageViewModel = docPageViewModel;
            }
        }

        if (bestDocPageViewModel is not null)
        {
            PublishPageNumberIfChanged(bestDocPageViewModel);
        }
    }
}