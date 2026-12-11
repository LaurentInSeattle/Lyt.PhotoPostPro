namespace Lyt.PhotoPostPro.Workflow.Documentation;

using global::Avalonia.Media.Imaging;

using Lyt.Resources;

public sealed record class PdfPageInViewMessage(int PageNumber, int PageCount, bool IsSinglePage = true);

public sealed record class PdfPageLoadedMessage(PdfPage PdfPage);

public sealed record class PdfLoadedStatusMessage(bool Complete, Exception? Exception = null);

public sealed record class PdfPage(int PageNumber, Bitmap Page, Bitmap Thumbnail);

// [SupportedOSPlatform("Windows")]
public static class PdfLoader
{
    public static List<Bitmap> LoadThumnailImages(
        MemoryStream pdfStream, int width, int height, string? pdfPassword = null)
    {
        try
        {
            PDFtoImage.RenderOptions renderOptions = new()
            {
                Dpi = 96,
                Width = width,
                Height = height,
            };

            List<Bitmap> list = [];
            var pdfFrames = pdfStream.AllImages(leaveOpen: false, password: pdfPassword, renderOptions);
            foreach (var pdfFrame in pdfFrames)
            {
                // Create an Avalonia bitmap usable as a source for an image control and scale it down
                var bitmapPage = ToAvaloniaBitmap(pdfFrame);
                list.Add(bitmapPage);
            }

            return list;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            return [];
        }
    }

#pragma warning restore CA1416

    public static void Unload()
        => new PdfLoadedStatusMessage(Complete: false).Publish();

    public static bool LoadFirstPage(Document document, string language = "", string? pdfPassword = null)
    {
        MemoryStream memoryStream = LoadDocumentFile(document, language);
        var bitmap = LoadFirstPage(memoryStream, pdfPassword);
        document.FirstPage = bitmap;
        return bitmap is not null;
    }

    public static void BeginLoadDocument(string filePath, string? pdfPassword = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            if (!File.Exists(filePath))
            {
                return;
            }

            byte[] pdfBytes = File.ReadAllBytes(filePath);
            Task.Run(() =>
            {
                MemoryStream memoryStream = new(pdfBytes);
                LoadPages(memoryStream, pdfPassword);
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    public static void BeginLoadDocument(Document document, string language = "", string? pdfPassword = null)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            language = "en-US";
        }

        Task.Run(() =>
        {
            MemoryStream memoryStream = LoadDocumentFile(document, language);
            LoadPages(memoryStream, pdfPassword);
        });
    }

    private static MemoryStream LoadDocumentFile(Document document, string _ /* TODO: language */ )
    {
        ResourcesUtilities.SetExecutingAssembly(Assembly.GetExecutingAssembly());
        ResourcesUtilities.SetResourcesPath("Lyt.PhotoPostPro");
        string docPath = document.ResourcePath; //  string.Format("Doc_{0}.pdf", language);
        byte[] pdfBytes = ResourcesUtilities.LoadEmbeddedBinaryResource(docPath, out string? _);
        return new MemoryStream(pdfBytes);
    }

#pragma warning disable CA1416 
    // Validate platform compatibility
    // For : Conversion.ToImagesAsync  , Conversion.ToImage 

    private static Bitmap? LoadFirstPage(MemoryStream pdfStream, string? pdfPassword = null)
    {
        try
        {
            // Single image load is synchronous 
            PDFtoImage.RenderOptions renderOptions = new();
            var skiaBitmap = pdfStream.SingleImage(page: 0, leaveOpen: false, password: pdfPassword, renderOptions);

            // Create an Avalonia bitmap usable as a source for an image control and scale it down
            var bitmapPage = ToAvaloniaBitmap(skiaBitmap);
            var bitmapThumbnail = CreateThumbnail(bitmapPage, targetWidth: 1200, targetHeight: 1200);
            Debug.WriteLine(" Loaded document first page ");
            return bitmapThumbnail;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            return null;
        }
    }

    #region Doc 
    // DONT: This is the way mentioned on the PDFtoImage github page 
    // But this is very slow ad inefficient
    //
    //// Encode SKBitmap to PNG format into the stream
    //using var memoryStream = new MemoryStream();
    //skiaBitmap.Encode(memoryStream, SKEncodedImageFormat.Png, 100);
    //memoryStream.Seek(0, SeekOrigin.Begin);
    //
    //// Create an Avalonia Bitmap from the stream 
    //var bitmapPage = new Bitmap(memoryStream);
    #endregion Doc 

    private static async void LoadPages(MemoryStream pdfStream, string? pdfPassword = null)
    {
        try
        {
            PDFtoImage.RenderOptions renderOptions = new();
            int pageNumber = 0;
            var skiaBitmaps = pdfStream.AllImagesAsync(leaveOpen: false, password: pdfPassword, renderOptions);
            await foreach (var skiaBitmap in skiaBitmaps)
            {
                // Create an Avalonia bitmap usable as a source for an image control and scale it down
                var bitmapPage = ToAvaloniaBitmap(skiaBitmap);
                var bitmapThumbnail = CreateThumbnail(bitmapPage);
                ++pageNumber;
                var page = new PdfPage(pageNumber, bitmapPage, bitmapThumbnail);
                new PdfPageLoadedMessage(page).Publish();
            }

            new PdfLoadedStatusMessage(Complete: true).Publish();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            new PdfLoadedStatusMessage(Complete: false, Exception: ex).Publish();
        }
    }

    public static Bitmap ToAvaloniaBitmap(PdfFrame pdfFrame)
    {
        // Create an Avalonia Bitmap matching the exact dimensions of the provided Pdf Frame
        var pixelSize = new PixelSize(pdfFrame.Width, pdfFrame.Height);

        // Match Avalonia's native screen DPI (typically 96)
        var dpi = new Vector(96, 96);
        unsafe
        {
            fixed (byte* p = pdfFrame.Data)
            {
                IntPtr ptr = (IntPtr)p;
                return new Bitmap(
                    PixelFormat.Bgra8888, AlphaFormat.Opaque, data: ptr, pixelSize, dpi, stride: pdfFrame.Stride);
            } // Automatically unpinned here
        }
    }

    public static Bitmap ToAvaloniaBitmap(SKBitmap skBitmap)
    {
        // Create an Avalonia WriteableBitmap matching the exact dimensions
        var pixelSize = new PixelSize(skBitmap.Width, skBitmap.Height);

        // Match Avalonia's native screen DPI (typically 96)
        var dpi = new Vector(96, 96);

        // Ensure the color type and alpha aligns with Avalonia expectations
        PixelFormat pixelFormat =
            skBitmap.ColorType == SKColorType.Bgra8888 ? PixelFormat.Bgra8888 : PixelFormat.Rgba8888;
        AlphaFormat alphaFormat =
            skBitmap.AlphaType == SKAlphaType.Premul ? AlphaFormat.Premul : AlphaFormat.Opaque;

        return new Bitmap(
            pixelFormat, alphaFormat, data: skBitmap.GetPixels(),
            pixelSize, dpi, stride: skBitmap.RowBytes);
    }

    public static Bitmap CreateThumbnail(Bitmap originalBitmap, int targetWidth = 400, int targetHeight = 420)
    {
        // Calculate scale factor while maintaining the aspect ratio
        double scale = Math.Min(
            targetWidth / (double)originalBitmap.Size.Width,
            targetHeight / (double)originalBitmap.Size.Height);
        int scaledWidth = (int)(originalBitmap.Size.Width * scale);
        int scaledHeight = (int)(originalBitmap.Size.Height * scale);

        // Create the scaled thumbnail bitmap
        return originalBitmap.CreateScaledBitmap(
            new PixelSize(scaledWidth, scaledHeight), BitmapInterpolationMode.HighQuality);
    }
}