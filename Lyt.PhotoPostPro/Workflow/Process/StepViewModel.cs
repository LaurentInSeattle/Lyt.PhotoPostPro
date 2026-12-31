namespace Lyt.PhotoPostPro.Workflow.Process;

using global::Avalonia.LogicalTree;

public partial class StepViewModel<TView> : StepViewModel where TView : View, new()
{
    public bool IsBound => this.ViewBase is not null;

    public TView View => (TView)(this.ViewBase ?? throw new InvalidOperationException("View not initialized"));
}

public partial class StepViewModel :
    ViewModel,
    IRecipient<SourceImageGeneratedMessage>,
    IRecipient<ResultImageGeneratedMessage>
{
    private const double SplitterSizeAdjust = 2700.0;
    private const double SplitterOffsetAdjust = 0.04;

    protected readonly PhotoPostProModel model;

    private Frame? sourceImageFrame;

    public StepViewModel() => this.model = App.GetRequiredService<PhotoPostProModel>();

    [ObservableProperty]
    public partial bool IsPortrait { get; set; }

    [ObservableProperty]
    public partial WriteableBitmap? SourceImage { get; set; }

    [ObservableProperty]
    public partial bool SourceImageIsVisible { get; set; }

    [ObservableProperty]
    public partial WriteableBitmap? ResultImage { get; set; }

    [ObservableProperty]
    public partial bool ResultImageIsVisible { get; set; }

    [ObservableProperty]
    public partial double StepImageWidth { get; set; } = 100.0;

    [ObservableProperty]
    public partial double StepImageHeight { get; set; } = 100.0;

    [ObservableProperty]
    public partial GridLength SplitterGridLength { get; set; } = new GridLength(3, GridUnitType.Pixel);

    [ObservableProperty]
    public partial double SplitterSize { get; set; } = 1.0;

    [ObservableProperty]
    public partial GridLength LeftGridLength { get; set; } = new GridLength(1, GridUnitType.Star);

    [ObservableProperty]
    public partial GridLength RightGridLength { get; set; } = new GridLength(1, GridUnitType.Star);

    [ObservableProperty]
    public partial GridLength TopGridLength { get; set; } = new GridLength(1, GridUnitType.Star);

    [ObservableProperty]
    public partial GridLength BottomGridLength { get; set; } = new GridLength(1, GridUnitType.Star);

    public virtual bool ShouldShowHistograms => true;

    public override void Activate(object? activationParameters)
    {
        base.Activate(activationParameters);

        this.Subscribe<SourceImageGeneratedMessage>();
        this.Subscribe<ResultImageGeneratedMessage>();
        this.model.GetStepSourceImage();
        this.model.GetStepResultImage();
        this.LeftGridLength = new GridLength(1, GridUnitType.Star);
        this.RightGridLength = new GridLength(1, GridUnitType.Star);
    }

    public override void Deactivate()
    {
        this.Unregister<SourceImageGeneratedMessage>();
        this.Unregister<ResultImageGeneratedMessage>();

        if (this.IsActivated)
        {
            Dispatch.OnUiThread(() =>
            {
                this.SourceImageIsVisible = false;
                this.ResultImageIsVisible = false;

                // Do NOT dispose
                // This creates Bitmaps to fail... Especially when going Full Screen or transitioning back
                //
                // this.SourceImage?.Dispose();
                // this.ResultImage?.Dispose();

                // Clear the Source Image Frame in case we have not received a Result Image 
                if ((this.sourceImageFrame is not null) && (this.sourceImageFrame.Data is not null))
                {
                    this.sourceImageFrame.Dispose();
                }
            }, DispatcherPriority.ApplicationIdle);
        }

        base.Deactivate();
    }

    public void Receive(SourceImageGeneratedMessage message)
    {
        Dispatch.OnUiThread(() =>
        {
            if (this.IsActivated)
            {
                var bitmap = message.Frame.ToWriteableBitmap();
                this.sourceImageFrame = message.Frame;

                // do NOT dispose the frame just yet, because the same frame instance could be given 
                // in the result image message: See below
                var size = bitmap.PixelSize;
                this.IsPortrait = size.Height >= size.Width;
                this.SourceImageIsVisible = true;
                this.SourceImage = bitmap;

                // Adjust splitter dimensions according to image size
                this.StepImageHeight = size.Height;
                this.StepImageWidth = size.Width;
                double extra = this.IsPortrait ? this.StepImageHeight : this.StepImageWidth ;
                extra /= SplitterSizeAdjust; 
                this.SplitterSize = 1.0 + extra;
                this.SplitterGridLength = new GridLength(this.SplitterSize +  1.0 + 2.0f * extra);

                this.ZoomToFit();
                this.OnSourceImageReceived(bitmap);
            }
        }, DispatcherPriority.ApplicationIdle);
    }

    public void Receive(ResultImageGeneratedMessage message)
    {
        Dispatch.OnUiThread(() =>
        {
            if (this.IsActivated)
            {
                var bitmap = message.Frame.ToWriteableBitmap();
                message.Frame.Dispose();

                // Now we can dispose the source image frame, if not already done in the line just above 
                if ((this.sourceImageFrame is not null) && (this.sourceImageFrame.Data is not null))
                {
                    this.sourceImageFrame.Dispose();
                }

                var size = bitmap.PixelSize;
                this.IsPortrait = size.Height >= size.Width;
                this.ResultImageIsVisible = true;
                this.ResultImage = bitmap;
                this.ZoomToFit();
                this.OnResultImageReceived(bitmap);
            }
        }, DispatcherPriority.ApplicationIdle);
    }

    // Derived view models MUST call this base method 
    // public because base is ViewModel 
    public override void Initialize()
    {
        this.SourceImageIsVisible = false;
        this.ResultImageIsVisible = false;
        this.SourceImage?.Dispose();
        this.ResultImage?.Dispose();
        this.ResultImage = null;
        this.SourceImage = null;
    }

    protected virtual void OnSourceImageReceived(WriteableBitmap bitmap) { }

    protected virtual void OnResultImageReceived(WriteableBitmap bitmap) { }

    //private void ZoomToFit()
    //{
    //    Schedule.OnUiThread(66, () =>
    //    {
    //        if (this.IsActivated)
    //        {
    //            if (this.ViewBase is View view)
    //            {
    //                var baBiew = view.GetLogicalDescendants().OfType<BeforeAfterView>().FirstOrDefault();
    //                baBiew?.ZoomToFit();
    //            }
    //        }
    //    }, DispatcherPriority.Background);
    //}

    private void ZoomToFit()
    {
        Schedule.OnUiThread(66, () =>
        {
            if (this.IsActivated)
            {
                if (this.ViewBase is View view)
                {
                    var baBiew = view.GetLogicalDescendants().OfType<BeforeAfterView>().FirstOrDefault();
                    baBiew?.ZoomToFit();
                }
            }
        }, DispatcherPriority.Background);
    }

    [RelayCommand]
    public void OnCenterTop()
    {
        // After moving the splitter manually with the mouse, both grid lengths are still 1*
        // so there is no property changed if we dont enforce a change.
        this.LeftGridLength = new GridLength(0.98, GridUnitType.Star);
        this.RightGridLength = new GridLength(1.02, GridUnitType.Star);
        
        // Final position
        this.LeftGridLength = new GridLength(1, GridUnitType.Star);
        this.RightGridLength = new GridLength(1, GridUnitType.Star);
        this.ZoomToFit();
    }

    [RelayCommand]
    public void OnLeft ()
    {
        // About 4 % of image width 
        double length = this.StepImageWidth * SplitterOffsetAdjust; 
        this.LeftGridLength = new GridLength(length, GridUnitType.Pixel);
        this.RightGridLength = new GridLength(1, GridUnitType.Star);
        this.ZoomToFit();
    }

    [RelayCommand]
    public void OnRight()
    {
        // About 4 % of image width 
        double length = this.StepImageWidth * SplitterOffsetAdjust;
        this.LeftGridLength = new GridLength(1, GridUnitType.Star);
        this.RightGridLength = new GridLength(length, GridUnitType.Pixel);
        this.ZoomToFit();
    }

    [RelayCommand]
    public void OnCenterRight()
    {
        // After moving the splitter manually with the mouse, both grid lengths are still 1*
        // so there is no property changed if we dont enforce a change.
        this.TopGridLength = new GridLength(0.98, GridUnitType.Star);
        this.BottomGridLength = new GridLength(1.02, GridUnitType.Star);

        this.TopGridLength = new GridLength(1, GridUnitType.Star);
        this.BottomGridLength = new GridLength(1, GridUnitType.Star);
        this.ZoomToFit();
    }

    [RelayCommand]
    public void OnTop()
    {
        // About 4 % of image height
        double length = this.StepImageHeight * SplitterOffsetAdjust;
        this.TopGridLength = new GridLength(length, GridUnitType.Pixel);
        this.BottomGridLength = new GridLength(1, GridUnitType.Star);
        this.ZoomToFit();
    }

    [RelayCommand]
    public void OnBottom()
    {
        // About 4 % of image height
        double length = this.StepImageHeight* SplitterOffsetAdjust;
        this.TopGridLength = new GridLength(1, GridUnitType.Star);
        this.BottomGridLength = new GridLength(length, GridUnitType.Pixel);
        this.ZoomToFit();
    }
}