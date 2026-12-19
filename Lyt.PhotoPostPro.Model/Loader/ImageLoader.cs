namespace Lyt.PhotoPostPro.Model.Loader;

// Dont move to Global Usings : Conflicting with ImageSharp 
using Openize.Heic.Decoder;

public static partial class ImageLoader
{
    public const int ThumbnailQuality = 80;
    public const int HdImageQuality = 90;
    public const int ThumbnailLargestDimension = 420;
    public const int BookThumbnailLargestDimension = 220;
    public const int HdWidth = 1920;
    public const int HdHeight = 1080;

    public static string LibRawVersion => RawContext.Version;

    private static readonly Lock libRawLock = new();

    #region Loading 

    private static bool repairedImage = false;

    public static LoadedImage LoadImage(string imagePath)
    {
        repairedImage = false;
        return LoadImageInternal(imagePath);
    }

    internal static LoadedImage LoadImageInternal(string imagePath)
    {
        try
        {
            LoadedImage? loadedImage = Guard(imagePath);
            if (loadedImage is not null)
            {
                return loadedImage;
            }

            string? extension = System.IO.Path.GetExtension(imagePath);
            Debug.WriteLine(extension);
            if (HasHiefExtension(imagePath))
            {
                loadedImage = ImageLoader.TryLoadHiecWithOpenize(imagePath);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryLoadWithLibRaw(imagePath);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryLoadWithImageSharp(imagePath);
                    }
                }
            }
            else if (HasRawExtension(imagePath))
            {
                loadedImage = ImageLoader.TryLoadWithLibRaw(imagePath);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryLoadWithImageSharp(imagePath);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryLoadHiecWithOpenize(imagePath);
                    }
                }
            }
            else
            {
                loadedImage = ImageLoader.TryLoadWithImageSharp(imagePath);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryLoadWithLibRaw(imagePath);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryLoadHiecWithOpenize(imagePath);
                    }
                }
            }

            if (loadedImage is null)
            {
                return LoadedImage.Fail("Model.Loader.NoImage");
            }
            else
            {
                loadedImage.LoadedFrom = imagePath;
                if (loadedImage.IsSuccess)
                {
                    loadedImage.RotateIfNeeded();
                    Debug.WriteLine(" Image loaded");
                }

                return loadedImage;
            }
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the source image." + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    private static LoadedImage TryLoadHiecWithOpenize(string imagePath)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(imagePath);
            using MemoryStream fs = new(bytes);

            if (!HeicImage.CanLoad(fs))
            {
                // errorMessage = "The source image cannot be loaded with Openize.";
                return LoadedImage.Fail("Model.Loader.OpenizeCantLoad");
            }

            var image = HeicImage.Load(fs);
            var frame = image.DefaultFrame;
            int width = (int)frame.Width;
            int height = (int)frame.Height;
            byte[] pixels = frame.GetByteArray(Openize.Heic.Decoder.PixelFormat.Rgb24);
            var image24 = Image.LoadPixelData<Rgb24>(pixels, width, height);
            var imageFp = image24.CloneAs<RgbaHalf>();
            if (imageFp is null)
            {
                // errorMessage = "Failed to load the source image with Openize.";
                return LoadedImage.Fail("Model.Loader.OpenizeFailedLoad");
            }

            Debug.WriteLine("HIEC Image loaded with Openize: " + imagePath);

            IReadOnlyList<MetadataExtractor.Directory>? directories = null;
            ExifData? exif = image.Exif;
            if (exif is not null)
            {
                directories = exif.DirectoriesList;
            }
            // else // No metadata : Directories stays null 

            var metadata = new Metadata(imagePath, width, height, directories);
            return LoadedImage.FullyLoaded(imageFp, metadata);
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the HIEC image with Openize." + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    private static LoadedImage TryLoadWithImageSharp(string imagePath)
    {
        try
        {
            // Load the image file into memory 
            var imageFormat = Image.DetectFormat(imagePath);
            if (imageFormat is null)
            {
                // errorMessage = "Unsupported image format in ImageSharp.";
                return LoadedImage.Fail("Model.Loader.ImageSharpNotDetected");
            }

            Debug.WriteLine(imageFormat.Name);
            var imageFp = Image.Load<RgbaHalf>(imagePath);
            if (imageFp is null)
            {
                // errorMessage = "Failed to load the source image with ImageSharp.";
                return LoadedImage.Fail("Model.Loader.ImageSharpFailedLoad");
            }

            Debug.WriteLine("Image loaded with ImageSharp: " + imagePath);

            IReadOnlyList<MetadataExtractor.Directory>? directories = null;
            ImageMetadata imageMetadata = imageFp.Metadata;
            ExifProfile? exifProfile = imageMetadata.ExifProfile;
            if (exifProfile is not null)
            {
                var fieldInfo = exifProfile.GetType().GetField("data", BindingFlags.Instance | BindingFlags.NonPublic);
                if (fieldInfo is not null)
                {
                    object? fieldData = fieldInfo.GetValue(exifProfile);
                    if (fieldData is byte[] exifRawData)
                    {
                        var memoryStream = new MemoryStream(exifRawData);
                        directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(memoryStream);
                    }
                }
            }

            var metadata = new Metadata(imagePath, imageFp.Width, imageFp.Height, directories);
            return LoadedImage.FullyLoaded(imageFp, metadata);
        }
        catch (Exception ex)
        {
            if (HasJpgExtension(imagePath))
            {
                if (!repairedImage)
                {
                    if (ImageRepair.TryFixMissingJpgSOI(imagePath, out string repairedImagePath))
                    {
                        repairedImage = true;
                        try
                        {
                            var loadedImage = TryLoadWithImageSharp(repairedImagePath);
                            if (loadedImage is null)
                            {
                                // still broken  
                                throw;
                            }
                        }
                        catch (Exception innerEx)
                        {
                            Debug.WriteLine(innerEx);
                            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
                        }
                    }
                }
            }

            // errorMessage = "An error occurred while loading the source image with ImageSharp." + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    private static unsafe LoadedImage TryLoadWithLibRaw(string imagePath)
    {
        try
        {
            using var libRaw = RawContext.OpenFile(imagePath);
            libRaw.OutputBitsPerSample = 16;
            libRaw.AutoBright = false;
            libRaw.OutputColorSpace = LibRawColorSpace.SRGB;
            libRaw.AdjustMaximumThreshold = 0.00005f;
            libRaw.DemosaicAlgorithm = DemosaicAlgorithm.DirectHomogeneousTransformation; 

            //libraw_set_fbdd_noiserd(handler, LibRaw_FBDD_noise_reduction.FULL_FBDD);

            libRaw.Unpack();
            libRaw.DcrawProcess();
            LibRawImageParams imageParams = libRaw.ImageParams;
            LibRawImageOtherParams imageOtherParams = libRaw.ImageOtherParams;
            
            using ProcessedImage rawImage = libRaw.MakeDcrawMemoryImage();

            int width = rawImage.Width;
            int height = rawImage.Height;

            LibRawImageSizes imageSizes = libRaw.RawData.ImageSizes;
            var crops =  imageSizes.RawInsetCrops;
            var standardCrop = crops[0];
            int cropWidth = standardCrop.CWidth + standardCrop.CLeft;
            int cropHeight = standardCrop.CHeight + standardCrop.CTop;
            bool cropRequired = false; 
            bool maybeCropRequired =
                standardCrop.CWidth != 0 && standardCrop.CHeight != 0 &&
                standardCrop.CLeft != 65535 && standardCrop.CTop!= 65535 &&
                (cropWidth < width || cropHeight < height); 
            if ( maybeCropRequired)
            {
                cropRequired = cropWidth <= width && cropHeight <= height;
            }

            Image<RgbaHalf>? imageFp = null;
            if (rawImage.Bits == 8 && rawImage.Channels == 3)
            {
                var pixelDataByteSpan = rawImage.AsSpan<byte>();

                // Pixel data from LIBRAw is in C++ memory, need to pin it
                fixed (byte* pixelData = &pixelDataByteSpan[0])
                {
                    var image24 = Image.LoadPixelData<Rgb24>(pixelDataByteSpan, width, height);
                    imageFp = image24.CloneAs<RgbaHalf>();
                    if (imageFp is null)
                    {
                        // errorMessage = "Failed to load the source image with ImageSharp.";
                        return LoadedImage.Fail("Model.Loader.LibRawFailToConvert24to48");
                    }
                }

                Debug.WriteLine("8 bits Image loaded with LibRaw: " + imagePath);
            }
            else if (rawImage.Bits == 16 && rawImage.Channels == 3)
            {
                Span<ushort> pixelDataUshortSpan = rawImage.AsSpan<ushort>();
                // Pixel data from LIBRAw is in C++ memory, need to pin it
                fixed (ushort* pixelData = &pixelDataUshortSpan[0])
                {
                    Span<byte> byteSpan = MemoryMarshal.AsBytes(pixelDataUshortSpan);
                    var image48 = Image.LoadPixelData<Rgb48>(byteSpan, width, height);
                    imageFp = image48.CloneAs<RgbaHalf>();
                    if (imageFp is null)
                    {
                        // errorMessage = "Failed to load the source image with ImageSharp.";
                        return LoadedImage.Fail("Model.Loader.LibRawFailToConvert48to48");
                    }

                    Debug.WriteLine("16 bits Image loaded with LibRaw: " + imagePath);
                }
            }
            else
            {
                // errorMessage = "Unsupported image format.";
                return LoadedImage.Fail("Model.Loader.LibRawUnsupportedFormat");
            }

            if ( cropRequired)
            {
                SixLabors.ImageSharp.Rectangle cropArea = new (0, 0, cropWidth, cropHeight);
                imageFp.Mutate(x => x.Crop(cropArea)); 
            }

            var directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(imagePath);
            var metadata = new Metadata(imagePath, width, height, directories, alreadyRotated: true);
            var loadedImage = LoadedImage.FullyLoaded(imageFp, metadata);
            return loadedImage;
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the source image with LibRaw: " + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    #endregion Loading 

    #region Pre Loading 

    public static LoadedImage PreLoadImage(string imagePath)
    {
        try
        {
            LoadedImage? loadedImage = Guard(imagePath);
            if (loadedImage is not null)
            {
                return loadedImage;
            }

            string? extension = System.IO.Path.GetExtension(imagePath);
            Debug.WriteLine(extension);
            if (HasHiefExtension(imagePath))
            {
                loadedImage = ImageLoader.TryPreLoadHiecWithOpenize(imagePath, isHd: false);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryPreLoadWithLibRaw(imagePath);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryPreLoadWithImageSharp(imagePath, isHd: false);
                    }
                }
            }
            else if (HasRawExtension(imagePath))
            {
                loadedImage = ImageLoader.TryPreLoadWithLibRaw(imagePath);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryPreLoadWithImageSharp(imagePath, isHd: false);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryPreLoadHiecWithOpenize(imagePath, isHd: false);
                    }
                }
            }
            else
            {
                loadedImage = ImageLoader.TryPreLoadWithImageSharp(imagePath, isHd: false);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryPreLoadWithLibRaw(imagePath);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryPreLoadHiecWithOpenize(imagePath, isHd: false);
                    }
                }
            }

            if (loadedImage is null)
            {
                return LoadedImage.Fail("Model.Loader.NoImage");
            }
            else
            {
                if (loadedImage.IsSuccess)
                {
                    Debug.WriteLine(" Image loaded");
                }

                return loadedImage;
            }
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the source image." + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    private static LoadedImage TryPreLoadWithLibRaw(string imagePath)
    {
        try
        {
            using var r = RawContext.OpenFile(imagePath);
            r.Unpack();
            int width = r.Width;
            int height = r.Height;
            var directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(imagePath);
            var metadata = new Metadata(imagePath, width, height, directories);

            // Lock libraw because we use multple threads when loading thumbnails on Import
            byte[]? bytesJpgEncoded = null;
            lock (libRawLock)
            {
                // Extract the raw byte span containing the JPEG data
                ProcessedImage thumbnail = r.ExportThumbnail();
                ReadOnlySpan<byte> jpgEncoded = thumbnail.AsSpan<byte>();

                // Copy to .Net memory while locked 
                bytesJpgEncoded = jpgEncoded.ToArray();
            }

            if (bytesJpgEncoded is null)
            {
                return LoadedImage.Fail("Model.Loader.LibRawFailLoad");
            }

            var image = Image.Load(bytesJpgEncoded);
            if (image is null)
            {
                return LoadedImage.Fail("Model.Loader.LibRawFailLoad");
            }

            // Check if the thumbnail needs to be resized 
            bool resized = false;
            if ((image.Width > ThumbnailLargestDimension) || (image.Height > ThumbnailLargestDimension))
            {
                // Resize the thumbnail 
                resized = true;
                Size size = ThumbnailSize(image.Width, image.Height, isHd: false);
                image.Mutate(x => x.Resize(
                    new ResizeOptions
                    {
                        Size = size,
                        Mode = ResizeMode.Max, // Constrains dimensions while keeping aspect ratio
                        Sampler = KnownResamplers.Lanczos3 // High quality downsampling filter
                    }));
            }

            bool rotated = false;
            if (metadata.IsOrientationActionRequired)
            {
                // If orientation action is required, we need to load the image in ImageSharp and
                // apply the correct orientation
                rotated = true;
                LoadedImage.RotateIfNeeded(metadata, image);
            }

            if (rotated || resized)
            {
                var saveMemoryStream = new MemoryStream();
                image.SaveAsJpeg(saveMemoryStream, new JpegEncoder() { Quality = ThumbnailQuality });
                byte[] jpgMutatedEncoded = saveMemoryStream.ToArray();
                if (jpgMutatedEncoded.Length > 0)
                {
                    image.Dispose();
                    return LoadedImage.PreLoaded(metadata, jpgMutatedEncoded);
                }
            }
            else
            {
                // Nothing to do, the image was small enough and already in the correct orientation
                if (bytesJpgEncoded.Length > 0)
                {
                    image.Dispose();
                    return LoadedImage.PreLoaded(metadata, bytesJpgEncoded);
                }
            }

            image.Dispose();
            return LoadedImage.Fail("Model.Loader.LibRawFailLoad");
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the source image with LibRaw: " + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    #endregion Pre Loading 

    #region Loading HD Size Images

    public static LoadedImage? LoadHdImage(Metadata metadata)
    {
        try
        {
            string imagePath = metadata.FullPath;
            // Guard against null or empty image path, returns null if valid
            LoadedImage? loadedImage = Guard(imagePath);
            if (loadedImage is not null)
            {
                return loadedImage;
            }

            string? extension = System.IO.Path.GetExtension(imagePath);
            Debug.WriteLine(extension);
            if (HasHiefExtension(imagePath))
            {
                loadedImage = ImageLoader.TryPreLoadHiecWithOpenize(imagePath, isHd: true);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryLoadHdWithLibRaw(imagePath);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryPreLoadWithImageSharp(imagePath, isHd: true);
                    }
                }
            }
            else if (HasRawExtension(imagePath))
            {
                loadedImage = ImageLoader.TryLoadHdWithLibRaw(imagePath);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryPreLoadWithImageSharp(imagePath, isHd: true);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryPreLoadHiecWithOpenize(imagePath, isHd: true);
                    }
                }
            }
            else
            {
                loadedImage = ImageLoader.TryPreLoadWithImageSharp(imagePath, isHd: true);
                if (!loadedImage.IsSuccess)
                {
                    loadedImage = ImageLoader.TryLoadHdWithLibRaw(imagePath);
                    if (!loadedImage.IsSuccess)
                    {
                        loadedImage = ImageLoader.TryPreLoadHiecWithOpenize(imagePath, isHd: true);
                    }
                }
            }

            if (loadedImage is null)
            {
                return LoadedImage.Fail("Model.Loader.NoImage");
            }
            else
            {
                // Force original metadata so that we do loose added information and
                // more pre-calculated fields
                loadedImage.Metadata = metadata;
                loadedImage.LoadedFrom = imagePath;
                Debug.WriteLine(" Image loaded");
                return loadedImage;
            }
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the source image." + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    private static unsafe LoadedImage TryLoadHdWithLibRaw(string imagePath)
    {
        try
        {
            using var r = RawContext.OpenFile(imagePath);
            r.OutputBitsPerSample = 16;
            r.Unpack();
            r.DcrawProcess();
            using ProcessedImage rawImage = r.MakeDcrawMemoryImage();
            int width = rawImage.Width;
            int height = rawImage.Height;

            var directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(imagePath);

            // LibRaw rotates the image based on the EXIF orientation tag
            // If we use the built in JPG it is not rotated 
            var metadata = new Metadata(imagePath, width, height, directories, alreadyRotated: false);

            // Lock libraw because we use multple threads when loading HD images 
            bool thumbnailIsGoodEnough = false;
            byte[]? bytesJpgEncoded = null;
            Image<Rgb24>? image = null;
            lock (libRawLock)
            {
                // Extract the raw byte span containing the JPEG data
                ProcessedImage thumbnail = r.ExportThumbnail();

                // Copy to .Net memory while locked 
                ReadOnlySpan<byte> jpgEncoded = thumbnail.AsSpan<byte>();
                bytesJpgEncoded = jpgEncoded.ToArray();
                image = Image<Rgb24>.Load<Rgb24>(bytesJpgEncoded);
            }

            if (image is not null)
            {
                int thumbWidth = image.Width;
                int thumbHeight = image.Height;
                if (thumbWidth > thumbHeight)
                {
                    if (thumbWidth >= HdWidth * 0.9)
                    {
                        // Thumbnail provided by the camera is good enough
                        thumbnailIsGoodEnough = true;
                    }
                }
                else
                {
                    if (thumbHeight >= HdHeight * 0.9)
                    {
                        // Thumbnail provided by the camera is good enough
                        thumbnailIsGoodEnough = true;
                    }
                }

                if (thumbnailIsGoodEnough)
                {
                    // Check if the thumbnail needs to be resized 
                    if ((image.Width > HdWidth) || (image.Height > HdHeight))
                    {
                        // Resize the thumbnail 
                        bytesJpgEncoded = GenerateJpgThumbnailWithMutate(image, metadata, isHd: true);
                    }

                    // Camera provides a decent image, no need for more processing 
                    Debug.WriteLine(" HD loading: Using camera provided image");
                    return LoadedImage.PreLoaded(metadata, bytesJpgEncoded);
                }
            }

            // If we use the built in RAW data it is already rotated 
            metadata = new Metadata(imagePath, width, height, directories, alreadyRotated: true);
            if (rawImage.Bits == 8 && rawImage.Channels == 3)
            {
                var pixelDataByteSpan = rawImage.AsSpan<byte>();

                // Pixel data from LIBRAw is in C++ memory, need to pin it
                fixed (byte* pixelData = &pixelDataByteSpan[0])
                {
                    var image24 = Image.LoadPixelData<Rgb24>(pixelDataByteSpan, width, height);
                    byte[] jpgEncoded = GenerateJpgThumbnailWithMutate(image24, metadata, isHd: true);
                    Debug.WriteLine("8 bits Image loaded with LibRaw: " + imagePath);
                    return LoadedImage.PreLoaded(metadata, jpgEncoded);
                }
            }
            else if (rawImage.Bits == 16 && rawImage.Channels == 3)
            {
                Span<ushort> pixelDataUshortSpan = rawImage.AsSpan<ushort>();
                // Pixel data from LIBRAw is in C++ memory, need to pin it
                fixed (ushort* pixelData = &pixelDataUshortSpan[0])
                {
                    Span<byte> byteSpan = MemoryMarshal.AsBytes(pixelDataUshortSpan);
                    var image48 = Image.LoadPixelData<Rgb48>(byteSpan, width, height);
                    byte[] jpgEncoded = GenerateJpgThumbnailWithMutate(image48, metadata, isHd: true);
                    Debug.WriteLine("16 bits Image loaded with LibRaw: " + imagePath);
                    return LoadedImage.PreLoaded(metadata, jpgEncoded);
                }
            }
            else
            {
                // errorMessage = "Unsupported image format.";
                return LoadedImage.Fail("Model.Loader.LibRawUnsupportedFormat");
            }

        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the source image with LibRaw: " + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    #endregion Loading HD Size Images

    #region Shared

    private static LoadedImage TryPreLoadHiecWithOpenize(string imagePath, bool isHd)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(imagePath);
            using MemoryStream fs = new(bytes);

            if (!HeicImage.CanLoad(fs))
            {
                // errorMessage = "The source image cannot be loaded with Openize.";
                return LoadedImage.Fail("Model.Loader.OpenizeCantLoad");
            }

            var heicImage = HeicImage.Load(fs);
            var frames = heicImage.Frames;
            if (frames is null || frames.Count == 0)
            {
                // errorMessage = "The source image cannot be loaded with Openize.";
                return LoadedImage.Fail("Model.Loader.ImageSharpFailedLoad");
            }

            var frame = heicImage.DefaultFrame;
            int width = (int)frame.Width;
            int height = (int)frame.Height;

            byte[] pixels;
            var thumbnailFrame =
                (from f in frames.Values where f.Width < width select f).FirstOrDefault();
            if (thumbnailFrame is not null)
            {
                pixels = frame.GetByteArray(Openize.Heic.Decoder.PixelFormat.Rgb24);
                width = (int)thumbnailFrame.Width;
                height = (int)thumbnailFrame.Height;
            }
            else
            {
                pixels = frame.GetByteArray(Openize.Heic.Decoder.PixelFormat.Rgb24);
            }

            IReadOnlyList<MetadataExtractor.Directory>? directories = null;
            ExifData? exif = heicImage.Exif;
            if (exif is not null)
            {
                directories = exif.DirectoriesList;
            }
            // else // No metadata : Directories stays null 

            var metadata = new Metadata(imagePath, width, height, directories);
            var image24 = Image.LoadPixelData<Rgb24>(pixels, width, height);

            // Create thumbnail 
            byte[] jpgEncoded = GenerateJpgThumbnailWithMutate(image24, metadata, isHd);
            Debug.WriteLine("HIEC Image thumbnaiil loaded with Openize: " + imagePath);

            return LoadedImage.PreLoaded(metadata, jpgEncoded);
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the HIEC image with Openize." + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    private static LoadedImage TryPreLoadWithImageSharp(string imagePath, bool isHd)
    {
        try
        {
            // Load the image file into memory 
            var imageFormat = Image.DetectFormat(imagePath);
            if (imageFormat is null)
            {
                // errorMessage = "Unsupported image format in ImageSharp.";
                return LoadedImage.Fail("Model.Loader.ImageSharpNotDetected");
            }

            Debug.WriteLine(imageFormat.Name);

            var image24 = Image.Load<Rgb24>(imagePath);
            if (image24 is null)
            {
                // errorMessage = "Failed to load the source image with ImageSharp.";
                return LoadedImage.Fail("Model.Loader.ImageSharpFailedLoad");
            }

            // Save original image dimensions 
            int width = image24.Width;
            int height = image24.Height;

            Debug.WriteLine("Image 24 loaded with ImageSharp: " + imagePath);

            IReadOnlyList<MetadataExtractor.Directory>? directories = null;
            ImageMetadata imageMetadata = image24.Metadata;
            ExifProfile? exifProfile = imageMetadata.ExifProfile;
            if (exifProfile is not null)
            {
                var fieldInfo = exifProfile.GetType().GetField("data", BindingFlags.Instance | BindingFlags.NonPublic);
                if (fieldInfo is not null)
                {
                    object? fieldData = fieldInfo.GetValue(exifProfile);
                    if (fieldData is byte[] exifRawData)
                    {
                        var memoryStream = new MemoryStream(exifRawData);
                        directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(memoryStream);
                    }
                }
            }

            // Create thumbnail and metadata, image24 mutates! 
            var metadata = new Metadata(imagePath, width, height, directories);
            byte[] jpgEncoded = GenerateJpgThumbnailWithMutate(image24, metadata, isHd);
            return LoadedImage.PreLoaded(metadata, jpgEncoded);
        }
        catch (Exception ex)
        {
            // errorMessage = "An error occurred while loading the source image with ImageSharp." + ex.Message;
            Debug.WriteLine(ex);
            return LoadedImage.Fail("Model.Loader.Exception", ex.ToString());
        }
    }

    /// <summary> Returns null if OK ! </summary>
    private static LoadedImage? Guard(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return LoadedImage.Fail("Model.Loader.InvalidPath");
        }

        if (!File.Exists(imagePath))
        {
            // "Source file does not exist."
            return LoadedImage.Fail("Model.Loader.NotExisting");
        }

        if (HasExcludedExtension(imagePath))
        {
            // "Source file has a know extension for something that is def' not an image.";
            // Play safe with user documents 
            return LoadedImage.Fail("Model.Loader.ExcludedNotImage");
        }

        if (HasMovieExtension(imagePath))
        {
            // "Source file is likely a movie.";
            return LoadedImage.Fail("Model.Loader.MaybeMovie");
        }

        return null;
    }

    #endregion Shared

    #region Thumnails

    /// <summary> Generates rotated thumnail from image, original is lost </summary>
    /// <remarks> Returns a higher definition and better quality JPEG, if isHD is true . </remarks>
    /// <remarks> => MUST use TPixel here <= </remarks>
    public static byte[] GenerateJpgThumbnailWithMutate<TPixel>(Image<TPixel> image, Metadata metadata, bool isHd)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        // Rotate if metadata says so
        if (metadata.IsOrientationActionRequired)
        {
            RotateMode rotateMode = RotateMode.Rotate180;
            if (metadata.OrientationActionRequired == Metadata.OrientationAction.Rotate90Cw)
            {
                rotateMode = RotateMode.Rotate90;
            }
            else if (metadata.OrientationActionRequired == Metadata.OrientationAction.Rotate90Ccw)
            {
                rotateMode = RotateMode.Rotate270;
            }

            Debug.WriteLine(" Rotating: " + rotateMode);
            image.Mutate(x => x.Rotate(rotateMode));
        }

        // Create thumbnail 
        Size size = ThumbnailSize(image.Width, image.Height, isHd);
        image.Mutate(x => x.Resize(
            new ResizeOptions
            {
                Size = size,
                Mode = ResizeMode.Max, // Constrains dimensions while keeping aspect ratio
                Sampler = KnownResamplers.Lanczos3 // High quality downsampling filter
            }));

        // Save as JPG 
        var saveMemoryStream = new MemoryStream();
        image.SaveAsJpeg(saveMemoryStream, new JpegEncoder() { Quality = isHd ? HdImageQuality : ThumbnailQuality });
        byte[] jpgEncoded = saveMemoryStream.ToArray();
        return jpgEncoded;
    }

    public static byte[] GenerateJpgThumbnailWithClone(Image<RgbaHalf> imageFp)
    {
        // Create thumbnail with cloning 
        var clone = imageFp.Clone();
        clone.Mutate(x => x.Resize(
            new ResizeOptions
            {
                Size = ThumbnailSize(imageFp.Width, imageFp.Height, isHd: false),
                Mode = ResizeMode.Max, // Constrains dimensions while keeping aspect ratio
                Sampler = KnownResamplers.Lanczos3 // High quality downsampling filter
            }));

        var saveMemoryStream = new MemoryStream();
        clone.SaveAsJpeg(saveMemoryStream, new JpegEncoder() { Quality = ThumbnailQuality });
        byte[] jpgEncoded = saveMemoryStream.ToArray();
        return jpgEncoded;
    }

    public static Size ThumbnailSize(int width, int height, bool isHd)
    {
        int newWidth;
        int newHeight;
        if (isHd)
        {
            if (width > height)
            {
                float hdRatio = (float)width / HdWidth;
                newWidth = HdWidth;
                newHeight = (int)(0.5f + height / hdRatio);
            }
            else
            {
                float hdRatio = (float)height / HdHeight;
                newHeight = HdHeight;
                newWidth = (int)(0.5f + width / hdRatio);
            }
        }
        else
        {
            float thumbRatio;
            if (width > height)
            {
                newWidth = ThumbnailLargestDimension;
                thumbRatio = width / (float)ThumbnailLargestDimension;
                newHeight = (int)(0.5f + height / thumbRatio);
            }
            else
            {
                newHeight = ThumbnailLargestDimension;
                thumbRatio = height / (float)ThumbnailLargestDimension;
                newWidth = (int)(0.5f + width / thumbRatio);
            }
        }

        return new Size(newWidth, newHeight);
    }

    public static Size BookThumbnailSize(int width, int height)
    {
        int newWidth;
        int newHeight;
        float thumbRatio;
        if (width > height)
        {
            newWidth = BookThumbnailLargestDimension;
            thumbRatio = width / (float)ThumbnailLargestDimension;
            newHeight = (int)(0.5f + height / thumbRatio);
        }
        else
        {
            newHeight = BookThumbnailLargestDimension;
            thumbRatio = height / (float)ThumbnailLargestDimension;
            newWidth = (int)(0.5f + width / thumbRatio);
        }

        return new Size(newWidth, newHeight);
    }

    #endregion Thumbnails
}