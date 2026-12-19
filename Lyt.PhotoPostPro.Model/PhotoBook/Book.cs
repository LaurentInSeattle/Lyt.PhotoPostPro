
namespace Lyt.PhotoPostPro.Model.PhotoBook;

using QuestPDF.Infrastructure;

// See:  https://github.com/GraphicMeat/PhotoBooks/blob/main/README.md 

public sealed partial class Book : IEditable
{
    public bool AlreadyHasImage(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return false;
        }

        foreach (var candidate in this.ImageCandidates.Values)
        {
            if (candidate.SourcePath == imagePath)
            {
                return true;
            }
        }

        return false;
    }

    public int PageIndexFromPage(Page targetPage)
    {
        int pageIndex = -1;
        int toAdd = 0;
        if (this.WithFrontCover)
        {
            // ! We have a cover 
            if (targetPage == this.FrontCover!.FrontPage)
            {
                return 0;
            }
            else
                // ! We have a cover 
                if (targetPage == this.FrontCover!.BackPage)
                {
                    return 1;
                }
                else
                {
                    toAdd = 2;
                }
        }

        if (this.WithBackCover)
        {
            // ! We have a cover 
            if (targetPage == this.BackCover!.FrontPage)
            {
                return toAdd + this.Pages.Count;
            }
            else
                // ! We have a cover
                if (targetPage == this.BackCover!.BackPage)
                {
                    return 1 + toAdd + this.Pages.Count;
                }
        }

        for (int i = 0; i < this.Pages.Count; ++i)
        {
            var page = this.Pages[i];
            if (page == targetPage)
            {
                pageIndex = i;
                break;
            }
        }

        return pageIndex + toAdd;
    }

    // Page INDEX does include the front and back covers, if any or both present
    public Page FromPageIndex(int pageIndex)
    {
        if (this.WithFrontCover)
        {
            if (pageIndex == 0)
            {
                // ! We have a cover
                return this.FrontCover!.FrontPage;
            }
            else if (pageIndex == 1)
            {
                // ! We have a cover
                return this.FrontCover!.BackPage;
            }
        }

        // For front and back, now we can index into Pages 
        pageIndex -= 2;
        if (pageIndex >= 0 && pageIndex < this.Pages.Count)
        {
            return this.Pages[pageIndex];
        }
        else if (this.WithBackCover)
        {
            pageIndex -= this.Pages.Count;
            if (pageIndex == 0)
            {
                // ! We have a cover
                return this.BackCover!.FrontPage;
            }
            else if (pageIndex == 1)
            {
                // ! We have a cover
                return this.BackCover!.BackPage;
            }
        }

        // Error 
        if (Debugger.IsAttached) { Debugger.Break(); }
        throw new Exception("Page indexing failed ");
    }

    // Page NUMBER does NOT include the front and back covers, just the Pages List
    public Page FromPageNumber(int pageNumber)
    {
        var page = this.MaybeFromPageNumber(pageNumber);
        if (page is null)
        {
            if (Debugger.IsAttached) { Debugger.Break(); }
            throw new Exception("Invalid page number");
        }

        return page;
    }

    public Page? MaybeFromPageNumber(int pageNumber)
    {
        if (this.Pages is null || this.Pages.Count == 0)
        {
            return null;
        }

        if ((pageNumber < 0) || (pageNumber >= this.Pages.Count))
        {
            return null;
        }

        return this.Pages[pageNumber];
    }

    internal void InitializePages()
    {
        if (this.WithFrontCover)
        {
            this.FrontCover =
                new FrontCover()
                {
                    FrontPage = new Page(this),
                    BackPage = new Page(this, isFront: false)
                };
        }

        this.Pages.Add(new Page(this));
        this.Pages.Add(new Page(this, isFront: false));

        if (this.WithBackCover)
        {
            this.BackCover =
                new BackCover()
                {
                    FrontPage = new Page(this),
                    BackPage = new Page(this, isFront: false)
                };
        }
    }

    internal bool Validate()
    {
        List<Tuple<Page, Slot>> toRemove = [];
        var pageSize = this.PageSize;
        foreach (var page in this.AllPages())
        {
            foreach (var slot in page.Slots)
            {
                SlotPosition position = slot.Position;
                bool isValid = position.Validate(pageSize.Width, pageSize.Height);
                if (!isValid)
                {
                    toRemove.Add(new(page, slot));
                }
            }
        }

        foreach (Tuple<Page, Slot> tuple in toRemove)
        {
            var (page, slot) = tuple;
            page.Slots.Remove(slot);
            if ( Debugger.IsAttached ) { Debugger.Break(); }
            string msg = "Book contained an invalid slot, removed.";
            Debug.WriteLine(msg); 
            this.Logger.Warning(msg); 
        }

        return true;
    }

    internal BookImage? ImportImage(string booksPath, string imagePath, out string message)
    {
        message = string.Empty;

        if (this.AlreadyHasImage(imagePath))
        {
            message = "Workflow.Book.AlreadyImported";
            return null;
        }

        if (!File.Exists(imagePath))
        {
            message = "Workflow.Book.NotExist";
            return null;
        }

        if (!ImageLoader.HasImageSharpExtension(imagePath))
        {
            message = "Workflow.Book.NotSupported";
            return null;
        }

        if (!ImageLoader.HasJpgExtension(imagePath))
        {
            message = "Workflow.Book.NotJpg";
            return null;
        }

        try
        {
            // Step 0 - Prepare file paths 
            BookImage bookImage = new() { SourcePath = imagePath };
            string imageBaseFileName = bookImage.Id.ToShortString();
            string highResImageFileName = string.Concat(HighResPrefix, imageBaseFileName, JpgExtension);
            string mediumResImageFileName = string.Concat(MediumResPrefix, imageBaseFileName, JpgExtension);
            string lowResImageFileName = string.Concat(LowResPrefix, imageBaseFileName, JpgExtension);
            string folderPath = System.IO.Path.Combine(booksPath, this.FolderName);
            folderPath = System.IO.Path.Combine(folderPath, BookManager.PhotoBooksFolderImagesName);

            string highResImageFilePath = System.IO.Path.Combine(folderPath, highResImageFileName);
            string mediumResImageFilePath = System.IO.Path.Combine(folderPath, mediumResImageFileName);
            string lowResImageFilePath = System.IO.Path.Combine(folderPath, lowResImageFileName);

            // Step 1 - Load the image file into memory 
            IImageFormat imageFormat = SixLabors.ImageSharp.Image.DetectFormat(imagePath);
            if (imageFormat is null)
            {
                // errorMessage = "Unsupported image format in ImageSharp.";
                message = "Model.Loader.ImageSharpNotDetected";
                return null;
            }

            Debug.WriteLine(imageFormat.Name);

            var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            if (image is null)
            {
                // errorMessage = "Failed to load the source image with ImageSharp.";
                message = "Model.Loader.ImageSharpFailedLoad";
                return null;
            }

            bookImage.HighResWidth = image.Width;
            bookImage.HighResHeight = image.Height;

            Debug.WriteLine("Image loaded with ImageSharp: " + imagePath);

            void EncodeAndSave(SixLabors.ImageSharp.Image image, string targetPath, bool isHd)
            {
                var saveMemoryStream = new MemoryStream();
                int quality = isHd ? ImageLoader.HdImageQuality : ImageLoader.ThumbnailQuality;
                image.SaveAsJpeg(saveMemoryStream, new JpegEncoder() { Quality = quality });
                byte[] jpgEncoded = saveMemoryStream.ToArray();
                File.WriteAllBytes(targetPath, jpgEncoded);
            }

            // Step 2 - Process original 
            if (this.BorderStyle == ImageBorderStyle.None)
            {
                // No border: just copy or reencode the original image
                if (ImageLoader.HasJpgExtension(imagePath))
                {
                    // Original is JPG : just copy
                    File.Copy(imagePath, highResImageFilePath);
                }
                else
                {
                    // Original is NOT JPG : Reencode and save 
                    EncodeAndSave(image, highResImageFilePath, isHd: true);
                }
            }
            else
            {
                // Add borders, then reencode and save as JPG.  
                if ((this.BorderStyle == ImageBorderStyle.BlackThinWhiteBorder) ||
                    (this.BorderStyle == ImageBorderStyle.WhiteThinBlackBorder))
                {
                    // Add a thin border first, then add the main border
                    int thinBorderWidth = (int)(image.Width / 800.0);
                    int thinBorderHeight = (int)(image.Height / 800.0);
                    int thinBorder = 2 * Math.Max(thinBorderWidth, thinBorderHeight);

                    SixLabors.ImageSharp.Color padColor =
                        this.BorderStyle == ImageBorderStyle.BlackThinWhiteBorder ?
                            SixLabors.ImageSharp.Color.White :
                            SixLabors.ImageSharp.Color.Black;
                    image.Mutate(x => x.Resize(
                    new ResizeOptions
                    {
                        // Add a thin one pixel white or black border 
                        Size = new SixLabors.ImageSharp.Size(image.Width + thinBorder, image.Height + thinBorder),
                        Mode = ResizeMode.BoxPad,
                        PadColor = padColor,
                    }));
                }

                // Now add the main border
                SixLabors.ImageSharp.Color borderColor =
                    ((this.BorderStyle == ImageBorderStyle.BlackBorder) ||
                    (this.BorderStyle == ImageBorderStyle.BlackThinWhiteBorder)) ?
                        SixLabors.ImageSharp.Color.Black :
                        SixLabors.ImageSharp.Color.White;
                double thicknessFactor = this.BorderThickness.ThicknessFactor();
                int borderWidth = (int)(thicknessFactor * image.Width / 100.0);
                int borderHeight = (int)(thicknessFactor * image.Height / 100.0);
                int border = Math.Max(borderWidth, borderHeight);

                // Weigthed padding would need a second pass 
                image.Mutate(x => x.Resize(
                    new ResizeOptions
                    {
                        // Add twice the border width to both dimensions for the final canvas size
                        Size = new SixLabors.ImageSharp.Size(image.Width + border * 2, image.Height + border * 2),
                        Mode = ResizeMode.BoxPad,
                        PadColor = borderColor,
                    }));

                EncodeAndSave(image, highResImageFilePath, isHd: true);
            }

            bookImage.HighResPath = highResImageFilePath;

            void Clone(string targetPath, bool isHd)
            {
                // Create with cloning 
                SixLabors.ImageSharp.Size size =
                    isHd ?
                        ImageLoader.ThumbnailSize(image.Width, image.Height, isHd) :
                        ImageLoader.BookThumbnailSize(image.Width, image.Height); 
                var clone = image.Clone();
                clone.Mutate(x => x.Resize(
                    new ResizeOptions
                    {
                        Size = size,
                        Mode = ResizeMode.Max, // Constrains dimensions while keeping aspect ratio
                        Sampler = KnownResamplers.Lanczos3 // High quality downsampling filter
                    }));

                EncodeAndSave(clone, targetPath, isHd);
            }

            // Step 3 - create a medium size for UI purposes  
            int maxDimension = Math.Max(image.Height, image.Width);
            if (maxDimension > 2000)
            {
                Clone(mediumResImageFilePath, isHd: true);
                bookImage.MediumResPath = mediumResImageFilePath;
            }
            else
            {
                // already medium size: will reuse the best high res image 
                // no need to resize
                bookImage.MediumResPath = highResImageFilePath;
            }

            // Step 4 - Always create thumbnail from master
            Clone(lowResImageFilePath, isHd: false);

            bookImage.LowResPath = lowResImageFilePath;

            // Step 5 - Now a candidate image 
            this.ImageCandidates.Add(bookImage.Id, bookImage);
            return bookImage;
        }
        catch (Exception ex)
        {
            string msg = "Exception thrown when importing image. \n" + ex.ToString();
            Debug.WriteLine(msg);
            this.Logger.Error(msg);
            return null;
        }
    }

    internal void IncludeImage(BookImage bookImage) => this.IncludeImage(bookImage.Id);

    internal void IncludeImage(Guid key)
    {
        if (this.ImageCandidates.TryGetValue(key, out BookImage? bookImage) && bookImage is not null)
        {
            this.IncludedImages.Add(key);
        }
    }

    internal void UpdateIncludedImages()
    {
        this.IncludedImages.Clear();
        foreach (var page in this.AllPages())
        {
            foreach (var slot in page.Slots)
            {
                if (slot is ImageSlot imageSlot)
                {
                    this.IncludedImages.Add(imageSlot.BookImageId);
                }
            }
        }
    }

    internal List<Page> AllPages()
    {
        List<Page> pages = [with(this.Pages.Count + 4)];
        if (this.WithFrontCover)
        {
            // ! we have the front cover
            pages.Add(this.FrontCover!.FrontPage);
            pages.Add(this.FrontCover.BackPage);
        }

        pages.AddRange(this.Pages);

        if (this.WithBackCover)
        {
            // ! we have the back cover
            pages.Add(this.BackCover!.FrontPage);
            pages.Add(this.BackCover.BackPage);
        }

        return pages;
    }

    internal void UpdateAllPageSides()
    {
        if (this.WithFrontCover)
        {
            // ! we have the front cover
            this.FrontCover!.FrontPage.IsFront = true;
            this.FrontCover.BackPage.IsFront = false;
        }

        for (int index = 0; index < this.Pages.Count; ++index)
        {
            var page = this.Pages[index];
            bool isEvenPage = index % 2 == 0;
            page.IsFront = isEvenPage;
        }

        if (this.WithBackCover)
        {
            // ! we have the back cover
            this.BackCover!.FrontPage.IsFront = true;
            this.BackCover.BackPage.IsFront = false;
        }
    }

    // When creating a new book, copy the built-in text styles into the book's text styles collection.
    internal void CreateTextStyles(PageBackground pageBackground)
    {
        void AddSlotTextStyle(SlotTextStyle style)
        {
            if (pageBackground == PageBackground.Black)
            {
                // White text on Black background 
                style.Colorize(255, 255, 255);
            }
            else
            {
                // Black text on white background 
                style.Colorize(0, 0, 0);
            }

            style.IsBuiltIn = false;
            this.TextStyles.Add(style);
        }

        AddSlotTextStyle(SlotTextStyle.Title);
        AddSlotTextStyle(SlotTextStyle.Header_1);
        AddSlotTextStyle(SlotTextStyle.Header_2);
        AddSlotTextStyle(SlotTextStyle.LargeBodyText);
        AddSlotTextStyle(SlotTextStyle.MediumBodyText);
        AddSlotTextStyle(SlotTextStyle.SmallBodyText);
    }

}
