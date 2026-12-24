namespace Lyt.PhotoPostPro.Workflow.Process.Shared;

using global::Avalonia.Controls.PanAndZoom;

public partial class BeforeAfterView : UserControl
{
    public BeforeAfterView()
    {
        this.InitializeComponent();
        // this.SourceImagePortrait.PointerPressed += this.OnImagePointerPressed;
        this.SourceImageLandscape.PointerPressed += this.OnImagePointerPressed;
        // this.ResultImagePortrait.PointerPressed += this.OnImagePointerPressed;
        this.ResultImageLandscape.PointerPressed += this.OnImagePointerPressed;
    }

    public void ZoomToFit()
    {
        Dispatch.OnUiThread(() =>
        {
            if (this.ZoomableImage is not ZoomBorder zoomBorder)
            {
                return;
            }

            zoomBorder.Stretch = StretchMode.UniformToFill;
            zoomBorder.ResetMatrix();
            zoomBorder.UniformToFill(skipTransitions: true);
        }, DispatcherPriority.Background);
    }

    private void OnImagePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Image image)
        {
            return;
        }

        string? name = image.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        if (image.Source is not WriteableBitmap wbm)
        {
            return;
        }

        // Get coordinates relative to the Image's local space (ignores pan/zoom distortion)
        var localPoint = e.GetPosition(image);
        int pixelX = (int)localPoint.X;
        int pixelY = (int)localPoint.Y;
        if (pixelX == 0 && pixelY == 0)
        {
            // Out of bounds, by design of GetPosition above 
            return;
        }

        // Stay away from the border by one pixel, because later we will average pixel colors
        // in a 3x3 square around this center pixel 
        int width = wbm.PixelSize.Width;
        int height = wbm.PixelSize.Height;
        if (pixelX == 0)
        {
            pixelX = 1;
        }
        else if (pixelX == width - 1)
        {
            pixelX = width - 2;
        }

        if (pixelY == 0)
        {
            pixelY = 1;
        }
        else if (pixelY == height - 1)
        {
            pixelY = height - 2;
        }

        bool isSourceImage = name.StartsWith("Source");
        bool isShifted = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        new ImageClickedMessage(isSourceImage, isShifted, pixelX, pixelY, wbm).Publish();
        e.Handled = true;
    }
}