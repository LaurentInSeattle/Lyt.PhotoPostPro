namespace Lyt.PhotoPostPro.Model.PhotoBook;

using QuestPDF.Infrastructure;

using System.IO;

public sealed partial class BookManager
{
    static BookManager()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.EnableCaching = true;
        QuestPDF.Settings.UseSystemFonts = true;
    }

    #region Doc - About:  QuestPDF.Settings.UseSystemFonts 
    /*
    About:  QuestPDF.Settings.UseSystemFonts = true;

    When you set QuestPDF.Settings.UseSystemFonts = true, QuestPDF scans the host operating system's font directories 
        (like C:\Windows\Fonts) so you can reference those fonts by name in your code. 
        Once a font is used in your document, QuestPDF (via its underlying SkiaSharp PDF rendering engine) embeds a 
        subset of that font's glyphs directly into the output PDF. Because the font data is inside the PDF, it will print 
        accurately even on machines or commercial print shops that do not have those Windows fonts installed.

    Important Caveats for Print & Deployment

    • Host-dependent generation: UseSystemFonts only affects where QuestPDF finds fonts when generating the PDF. 
        If you deploy your application to a Linux server or Docker container that lacks Windows fonts, 
        generation will fail or fall back to default fonts unless you deploy the .ttf/.otf files directly with 
        your app using FontManager.RegisterFont.

    • Font licensing restrictions: Some commercial Windows fonts contain embedding restriction flags (such as Preview & Print 
        or No Embedding). While QuestPDF's engine handles standard TrueType/OpenType embedding, commercial print preflight 
        tools may flag fonts whose internal metadata restricts editing or embedding.

    • PDF/A compliance: If your print vendor specifically requires PDF/A-1b or PDF/A-2b standards (which enforce strict 
        font embedding rules and color profiles), ensure you test the output or run it through a PDF/A validator, as 
        standard PDF generation does not automatically attach PDF/A conformance metadata.
    */
    #endregion

    public const string PhotoBooksFolderName = "PhotoBooks";
    public const string PhotoBooksFolderImagesName = "Images";
    public const string PhotoBookJSonFileName = "Photobook.json";
    public const string PhotoBookPrintPdfFileName = "Photobook_Print.pdf";
    public const string PhotoBookDisplayPdfFileName = "Photobook_Display.pdf";

    public readonly string PhotobooksFolderPath = string.Empty;

    private readonly PhotoPostProModel model;
    private readonly FileManagerModel fileManager;
    private readonly ILogger logger;

    public BookManager(PhotoPostProModel model, FileManagerModel fileManager, ILogger logger)
    {
        this.model = model;
        this.fileManager = fileManager;
        this.logger = logger;

        // Setup the photobook folder path based on the Pictures folder and the application name.
        string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        this.PhotobooksFolderPath = Path.Combine(pictures, PhotoPostProModel.PhotoPostProAppName, PhotoBooksFolderName);
        if (!Directory.Exists(this.PhotobooksFolderPath))
        {
            Directory.CreateDirectory(this.PhotobooksFolderPath);
        }

        this.LoadBooks();

        if (string.IsNullOrWhiteSpace(this.model.PhotoBook) && this.Books.Count > 0)
        {
            this.model.PhotoBook = this.Books[0].FriendlyName;
        }
    }

    public List<Book> Books { get; } = [];

    public bool IsEditing { get; set; }

    public Book? CurrentBook { get; set; }

    public Dictionary<Guid, byte[]> CurrentBookThumbnails { get; set; } = [];

    public Dictionary<Guid, byte[]> CurrentBookUnusedThumbnails()
    {
        if (this.CurrentBook is not Book book)
        {
            throw new InvalidOperationException("No current book.");
        }

        book.UpdateIncludedImages();
        Dictionary<Guid, byte[]> unused = [with(this.CurrentBookThumbnails.Count)];
        foreach (Guid guid in this.CurrentBookThumbnails.Keys)
        {
            if (book.IncludedImages.Contains(guid))
            {
                continue;
            }

            unused.Add(guid, this.CurrentBookThumbnails[guid]);
        }

        return unused;
    }

    #region Entire Book Management

    public void Clear()
        => this.CurrentBookThumbnails.Clear();

    public Book? CreateBook(
        string friendlyName,
        string description,
        BookPage bookPage,
        BookFormat format,
        PageBackground pageBackground,
        BookBinding bookBinding,
        ImageBorderStyle imageBorderStyle,
        ImageBorderThickness imageBorderThickness,
        bool withFrontCover,
        bool withBackCover,
        out string message)
    {
        message = string.Empty;

        var book = this.GetBook(friendlyName);
        if (book is not null)
        {
            message = "Book.Create.AlreadyExist";
            return null;
        }

        if (friendlyName.Length < 2)
        {
            message = "Book.Create.UniqueName";
            return null;
        }

        const string FallbackFolderName = "_F_a_l_l_b_a_c_k_";
        string folderName = FileSystemExtensions.SanitizeFolderName(friendlyName, FallbackFolderName, minLength: 2);
        if (folderName == FallbackFolderName)
        {
            message = "Book.Create.UniqueName";
            return null;
        }

        book = new Book
        {
            MaybeLogger = this.logger,
            BookManager = this,

            FriendlyName = friendlyName,
            FolderName = folderName,
            Description = description,
            BookPage = bookPage,
            Format = format,
            DefaultPageBackground = pageBackground,
            BookBinding = bookBinding,
            BorderStyle = imageBorderStyle,
            BorderThickness = imageBorderThickness,
            WithFrontCover = withFrontCover,
            WithBackCover = withBackCover,
        };

        book.InitializePages();
        book.CreateTextStyles(pageBackground);

        if (this.SaveBook(book))
        {
            this.Books.Add(book);
            this.BeginEditBook(book);
            new BookListChangedMessage().Publish();
            return book;
        }
        else
        {
            message = "Book.Create.CantSave";
            return null;
        }
    }

    public bool DeleteBook(string friendlyName, out string message)
    {
        var maybeBook = this.GetBook(friendlyName);
        if (maybeBook is not Book book)
        {
            message = "Book.Delete.NotExist";
            return false;
        }

        return this.DeleteBook(book, out message);
    }

    public bool DeleteBook(Book book, out string message)
    {
        message = string.Empty;
        try
        {
            var stillBook = this.GetBook(book.FriendlyName);
            if (stillBook is null)
            {
                message = "Book.Delete.NotExist";
                return false;
            }

            string photobookFolderPath = Path.Combine(this.PhotobooksFolderPath, book.FolderName);
            if (Directory.Exists(photobookFolderPath))
            {
                // Consider moving stuff to Recycle bin
                Directory.Delete(photobookFolderPath, recursive: true);
            }

            this.Books.Remove(book);
            this.EndEditBook();
            new BookListChangedMessage().Publish();
            return true;
        }
        catch (Exception ex)
        {
            string msg = "Exception thrown when saving book. \n" + ex.ToString();
            Debug.WriteLine(msg);
            this.logger.Error(msg);
            return false;
        }
    }

    public Book? GetBook(string friendlyName) => this.Books.FirstOrDefault(b => b.FriendlyName == friendlyName);

    public bool SelectBookIfAny(string friendlyName)
    {
        var maybeBook = this.GetBook(friendlyName);
        if (maybeBook is not Book book)
        {
            return false;
        }

        this.BeginEditBook(book);
        return true;
    }

    public void BeginEditBook(Book book)
    {
        this.IsEditing = true;
        this.CurrentBook = book;
        this.EnsurePathAndFolder(book);
        this.model.PhotoBook = book.FriendlyName;
        this.model.Save();
        this.LoadAllImageCandidates();

#if ADJUST_DATA
        this.FixImageCandidatesDimensions();
        this.FixThumbnailsSizes(); 
        this.model.Save();
#endif

        book.UpdateIncludedImages();
        new BookListChangedMessage().Publish();
    }

    public void EndEditBook()
    {
        if (this.CurrentBook is not null)
        {
            if (this.model.PhotoBook == this.CurrentBook.FriendlyName)
            {
                if (this.Books.Count > 0)
                {
                    this.BeginEditBook(this.Books[0]);
                }
                else
                {
                    this.IsEditing = false;
                    this.CurrentBook = null;
                    this.Clear();
                    this.model.PhotoBook = string.Empty;
                }
            }
        }
        else
        {
            this.IsEditing = false;
            this.model.PhotoBook = string.Empty;
        }

        this.model.Save();
        new BookListChangedMessage().Publish();
    }

    public bool SaveCurrentBook()
    {
        if (this.CurrentBook is null)
        {
            return false;
        }

        return this.SaveBook(this.CurrentBook);
    }

    public bool EnsurePathAndFolder(Book book)
    {
        try
        {
            string photobookFolderPath = Path.Combine(this.PhotobooksFolderPath, book.FolderName);
            if (!Directory.Exists(photobookFolderPath))
            {
                Directory.CreateDirectory(photobookFolderPath);
            }

            string imagesFolder = Path.Combine(photobookFolderPath, PhotoBooksFolderImagesName);
            if (!Directory.Exists(imagesFolder))
            {
                Directory.CreateDirectory(imagesFolder);
            }

            book.OutputPrintPdfPathName = Path.Combine(photobookFolderPath, PhotoBookPrintPdfFileName);
            book.OutputDisplayPdfPathName = Path.Combine(photobookFolderPath, PhotoBookDisplayPdfFileName);
            return true;
        }
        catch (Exception ex)
        {
            string msg = "Exception thrown when saving book. \n" + ex.ToString();
            Debug.WriteLine(msg);
            this.logger.Error(msg);
            return false;
        }
    }

    public bool SaveBook(Book book)
    {
        try
        {
            this.EnsurePathAndFolder(book);
            string photobookFolderPath = Path.Combine(this.PhotobooksFolderPath, book.FolderName);
            string photobookPath = Path.Combine(photobookFolderPath, PhotoBookJSonFileName);
            var jsonTypeInfo = AppJsonContext.Default.Book;
            string serialized = fileManager.Serialize(book, jsonTypeInfo);
            File.WriteAllText(photobookPath, serialized);
            return true;
        }
        catch (Exception ex)
        {
            string msg = "Exception thrown when saving book. \n" + ex.ToString();
            Debug.WriteLine(msg);
            this.logger.Error(msg);
            return false;
        }
    }

    public bool LoadBooks()
    {
        try
        {
            List<string> directories = FileSystemExtensions.EnumerateDirectories(this.PhotobooksFolderPath);
            if (directories.Count == 0)
            {
                Debug.WriteLine("No books yet.");
                return true;
            }

            foreach (string directory in directories)
            {
                string photobookPath = Path.Combine(directory, PhotoBookJSonFileName);
                if (!File.Exists(photobookPath))
                {
                    continue;
                }

                try
                {
                    string serialized = File.ReadAllText(photobookPath);
                    var maybeBook = fileManager.Deserialize<Book>(serialized, AppJsonContext.Default.Book);
                    if (maybeBook is Book book)
                    {
                        book.MaybeLogger = this.logger;
                        book.BookManager = this;
                        book.UpdateAllPageSides();
                        if (book.Validate())
                        {
                            this.Books.Add(book);
                        }
                    }
                }
                catch (Exception ex)
                {
                    string msg = "Exception thrown when loading book: " + photobookPath + " \n" + ex.ToString();
                    Debug.WriteLine(msg);
                    this.logger.Error(msg);

                    // Try to load other books 
                    continue;
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            string msg = "Exception thrown when loading books. \n" + ex.ToString();
            Debug.WriteLine(msg);
            this.logger.Error(msg);
            return false;
        }
    }

    #endregion Entire Book Management

    #region Image Management

    public void ImportImages(List<string> imagePaths)
    {
        Task.Run(() =>
        {
            try
            {
                int imported = 0;
                foreach (string imagePath in imagePaths)
                {
                    if (this.ImportImage(imagePath))
                    {
                        imported++;
                    }
                }

                new BookImagesImportedMessage(imported, string.Empty).Publish();
            }
            catch (Exception ex)
            {
                string msg = "Exception thrown when importing images. \n" + ex.ToString();
                Debug.WriteLine(msg);
                this.logger.Error(msg);
                new BookImagesImportedMessage(0, msg).Publish();
            }
        });
    }

    public bool ImportImage(string exportedImagePath)
    {
        if (this.CurrentBook is null)
        {
            return false;
        }

        var bookImage =
            this.CurrentBook.ImportImage(PhotobooksFolderPath, exportedImagePath, out string message);
        if (bookImage is null)
        {
            Debug.WriteLine(message);
            this.logger.Error("Failed to import image: " + message);
            return false;
        }

        this.LoadOneImageCandidate(bookImage);
        return this.SaveCurrentBook();
    }

#if ADJUST_DATA

    private bool FixImageCandidatesDimensions()
    {
        if (this.CurrentBook is null)
        {
            return false;
        }

        var images = this.CurrentBook.ImageCandidates;
        Parallel.ForEach(images.Keys, imageId =>
        {
            var bookImage = images[imageId];
            if ((bookImage.HighResWidth == 0) || (bookImage.HighResHeight == 0))
            {
                string imagePath = string.Empty;
                try
                {
                    imagePath = bookImage.HighResPath;
                    var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
                    if (image is not null)
                    {
                        bookImage.HighResWidth = image.Width;
                        bookImage.HighResHeight = image.Height;
                    }
                }
                catch (Exception ex)
                {
                    // Swallow
                    Debug.WriteLine(ex.Message);
                    this.logger.Error("Failed to load image: " + imagePath + "\n" + ex.Message);
                }
            }
        });

        return true;
    }

    private void FixThumbnailsSizes()
    {
        if (this.CurrentBook is null)
        {
            return;
        }

        var images = this.CurrentBook.ImageCandidates;
        Parallel.ForEach(images.Keys, imageId =>
        {
            var bookImage = images[imageId];
            string hiResPath = bookImage.HighResPath;
            string loResPath = bookImage.LowResPath;
            byte[]? imageBytes = null;
            try
            {
                imageBytes = File.ReadAllBytes(loResPath);
                //string savedPath = loResPath.Replace(".jpg", "_copy.jpg"); 
                //File.Copy(loResPath, savedPath);
                var image = SixLabors.ImageSharp.Image.Load<Rgb24>(hiResPath);
                SixLabors.ImageSharp.Size size =
                        ImageLoader.BookThumbnailSize(image.Width, image.Height);
                var clone = image.Clone();
                clone.Mutate(x => x.Resize(
                    new ResizeOptions
                    {
                        Size = size,
                        Mode = ResizeMode.Max, // Constrains dimensions while keeping aspect ratio
                        Sampler = KnownResamplers.Lanczos3 // High quality downsampling filter
                    }));

                var saveMemoryStream = new MemoryStream();
                int quality = ImageLoader.ThumbnailQuality;
                clone.SaveAsJpeg(saveMemoryStream, new JpegEncoder() { Quality = quality });
                byte[] jpgEncoded = saveMemoryStream.ToArray();
                File.WriteAllBytes(loResPath, jpgEncoded);
            }
            catch (Exception ex)
            {
                // Swallow
                Debug.WriteLine(ex.Message);
                this.logger.Error("Failed to load image: " + loResPath + "\n" + ex.Message);
            }
        });
    }

#endif

    private bool LoadAllImageCandidates()
    {
        if (this.CurrentBook is null)
        {
            return false;
        }

        this.model.Profiler.StartTiming();

        this.CurrentBookThumbnails.Clear();

        var images = this.CurrentBook.ImageCandidates;
        Parallel.ForEach(images.Keys, imageId =>
        {
            var bookImage = images[imageId];
            string path = bookImage.LowResPath;
            byte[]? imageBytes = null;
            try
            {
                imageBytes = File.ReadAllBytes(path);
            }
            catch (Exception ex)
            {
                // Swallow
                Debug.WriteLine(ex.Message);
                this.logger.Error("Failed to load image: " + path + "\n" + ex.Message);
            }

            if (imageBytes is not null)
            {
                lock (this.CurrentBookThumbnails)
                {
                    this.CurrentBookThumbnails.Add(imageId, imageBytes);
                }
            }
        });

        this.model.Profiler.EndTiming(" " + this.CurrentBookThumbnails.Count.ToString() + " Image thumbnails loaded.");
        return true;
    }

    private bool LoadOneImageCandidate(BookImage bookImage)
    {
        if (this.CurrentBook is null)
        {
            return false;
        }

        var images = this.CurrentBook.ImageCandidates;
        string path = bookImage.LowResPath;
        byte[]? imageBytes = null;
        try
        {
            imageBytes = File.ReadAllBytes(path);
        }
        catch (Exception ex)
        {
            // Swallow
            Debug.WriteLine(ex.Message);
            this.logger.Error("Failed to load image: " + path + "\n" + ex.Message);
        }

        if (imageBytes is not null)
        {
            this.CurrentBookThumbnails.Add(bookImage.Id, imageBytes);
        }

        return true;
    }

    public bool RemoveImageCandidate(Guid key)
    {
        if (this.CurrentBook is null)
        {
            return false;
        }

        var imageCandidates = this.CurrentBook.ImageCandidates;
        imageCandidates.Remove(key);
        this.CurrentBookThumbnails.Remove(key);

        var includedImages = this.CurrentBook.IncludedImages;
        includedImages.Remove(key);
        this.SaveCurrentBook();
        return true;
    }

    #endregion Image Management

    #region Page Management

    // Insert a single page at the provided page number in the current book, shifting existing pages and leaves forward.
    public bool InsertPage(int pageNumber, out string message)
    {
        message = string.Empty;
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to add a leaf to.");
        }

        if ((pageNumber <= 1) && this.CurrentBook.WithFrontCover)
        {
            message = "Workflow.Book.Edit.CantChangeCover";
            return false;
        }

        var pages = this.CurrentBook.Pages;
        if ((pageNumber > pages.Count - 2) && this.CurrentBook.WithBackCover)
        {
            message = "Workflow.Book.Edit.CantChangeCover";
            return false;
        }

        // If we have a front cover, page number needs to be ajusted 
        // because we pass in the page number in the PDF preview
        if (this.CurrentBook.WithFrontCover)
        {
            pageNumber -= 2;
        }

        // Create a page 
        var page = new Page(this.CurrentBook);

        // Insert in collection 
        if (pageNumber == pages.Count)
        {
            pages.Add(page);
        }
        else
        {
            pages.Insert(pageNumber, page);
        }

        // If we have a front cover, page number needs to be ajusted back the page number in the PDF preview
        if (this.CurrentBook.WithFrontCover)
        {
            pageNumber += 2;
        }

        this.CurrentBook.UpdateAllPageSides();

        // Save and Post message 
        this.SaveCurrentBook();
        new BookPagesChangedMessage(pageNumber).Publish();
        return true;
    }

    public bool RemovePage(int pageNumber, out string message)
    {
        message = string.Empty;
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to remove a leaf from.");
        }

        if ((pageNumber <= 1) && this.CurrentBook.WithFrontCover)
        {
            message = "Workflow.Book.Edit.CantChangeCover";
            return false;
        }

        var pages = this.CurrentBook.Pages;
        if ((pageNumber > pages.Count - 2) && this.CurrentBook.WithBackCover)
        {
            message = "Workflow.Book.Edit.CantChangeCover";
            return false;
        }

        // If we have a front cover, page number needs to be ajusted 
        // because we pass in the page number in the PDF preview
        if (this.CurrentBook.WithFrontCover)
        {
            pageNumber -= 2;
        }

        if (pages.Count == 1)
        {
            message = "Workflow.Book.Edit.CantDeleteLastPage";
            return false;
        }

        if (pageNumber < 0 || pageNumber >= pages.Count)
        {
            message = "Workflow.Book.Edit.InvalidPageNumber";
            return false;
        }

        pages.RemoveAt(pageNumber);

        // If we have a front cover, page number needs to be ajusted back the page number in the PDF preview
        if (this.CurrentBook.WithFrontCover)
        {
            pageNumber += 2;
        }

        // Show the page before 
        --pageNumber;

        this.CurrentBook.UpdateAllPageSides();

        // Save and Post message 
        this.SaveCurrentBook();
        new BookPagesChangedMessage(pageNumber).Publish();
        return true;
    }

    #endregion Page Management

    #region Page Editing

    public void AddDroppedImage(Page page, Guid imageId)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to add a slot to.");
        }

        SingleImageLayoutWithLegend.Create(this.CurrentBook, page, imageId, "Lorem Ipsum - Dolor sit amet");

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
    }

    public void ReplaceImage(Page page, ImageSlot slot, Guid imageId)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to Replace Image.");
        }

        slot.BookImageId = imageId;

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
    }

    public void OnToggleFullPage(int pageIndex, ImageSlot imageSlot)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to Replace Image.");
        }

        var page = this.CurrentBook.FromPageIndex(pageIndex);
        if (page is null)
        {
            return;
        }

        if (imageSlot.ImageStretch == BookImageStretch.Stretch)
        {
            // Change slot to cover the entire page, BUT with margins, and make the image to fit.
            float margin = this.CurrentBook.PageSize.Width * 0.05f;
            imageSlot.Position =
                new SlotPosition(
                    margin,
                    margin,
                    this.CurrentBook.PageSize.Width - 2 * margin,
                    this.CurrentBook.PageSize.Height - 2 * margin);
            imageSlot.ImageStretch = BookImageStretch.Fit;
        }
        else
        {
            // Change slot to cover the entire page, and stretch the image to fill the slot.
            imageSlot.Position =
                new SlotPosition(0, 0, this.CurrentBook.PageSize.Width, this.CurrentBook.PageSize.Height);
            imageSlot.ImageStretch = BookImageStretch.Stretch;
        }

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
    }

    public void AddImageSlot(int pageIndex)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to add a slot to.");
        }

        var page = this.CurrentBook.FromPageIndex(pageIndex);
        if (page is null)
        {
            return;
        }

        // Slot added with no image 
        var newSlot = new ImageSlot();
        newSlot.AdjustToPage(this.CurrentBook);
        page.Slots.Add(newSlot);

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
    }

    public void AddDualImageSlot(int pageIndex)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to add a slot to.");
        }

        var page = this.CurrentBook.FromPageIndex(pageIndex);
        if (page is null)
        {
            return;
        }

        // Add two image slots to the current page, with no images assigned yet.
        if (this.CurrentBook.Format == BookFormat.Landscape)
        {
            LandscapeDualImageLayoutWithLegends.Create(this.CurrentBook, page, "Lorem Ipsum", "Dolor sit amet");
        }
        else if (this.CurrentBook.Format == BookFormat.Portrait)
        {
            PortraitDualImageLayoutWithLegends.Create(this.CurrentBook, page, "Lorem Ipsum", "Dolor sit amet");
        }
        else
        {
            return;
        }

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
    }


    public void AddTextSlot(int pageIndex)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to add a slot to.");
        }

        var page = this.CurrentBook.FromPageIndex(pageIndex);
        if (page is null)
        {
            return;
        }

        // Slot added with dummy text 
        var newSlot =
            new TextSlot()
            {
                Text = "Lorem Ipsum ~ Dolor sit amet.",
                Style = SlotTextStyle.LargeBodyText
            };
        newSlot.AdjustToPage(this.CurrentBook);
        newSlot.AdjustColor(this.CurrentBook);
        page.Slots.Add(newSlot);

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
        new BookEditTextSlotMessage(page, newSlot).Publish();
    }

    public bool DeleteSlot(Slot slotToRemove, Page page, out string message)
    {
        message = string.Empty;
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to remove a slot from.");
        }

        page.Slots.Remove(slotToRemove);

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
        return true;
    }

    // Most likely not needed 
    //
    //public void MoveSlot(int fromPageNumber, int toPageNumber, Slot slotToRemove)
    //{
    //    if (this.CurrentBook == null)
    //    {
    //        throw new InvalidOperationException("No current book to remove a slot from.");
    //    }
    //
    //    var fromPage = this.CurrentBook.FromPageNumber(fromPageNumber);
    //    var toPage = this.CurrentBook.FromPageNumber(toPageNumber);
    //    if (fromPage is null || toPage is null)
    //    {
    //        return;
    //    }
    //
    //    fromPage.Slots.Remove(slotToRemove);
    //
    //}

    public bool RepositionSlot(Slot slotToMove, Page page, SlotPosition newPosition)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to move a slot from.");
        }

        var pageSize = this.CurrentBook.PageSize;
        if (!newPosition.Validate(pageSize.Width, pageSize.Height))
        {
            if (Debugger.IsAttached) { Debugger.Break(); }
            return false;
        }

        slotToMove.Position = newPosition;

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
        return true;
    }

    public void UpdatePageBackground(int pageNumber, PageBackground newBackground)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to update a page background in.");
        }

        var page = this.CurrentBook.FromPageNumber(pageNumber);
        if (page is null)
        {
            return;
        }

        page.PageBackground = newBackground;
    }

    public void UpdateTextSlotText(Page page, TextSlot textSlot, string slotText)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to move a slot from.");
        }

        textSlot.Text = slotText;

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
    }

    #endregion Page Editing

    #region Text Styles

    public void UpdateTextSlotStyle(Page page, TextSlot textSlot, SlotTextStyle slotTextStyle)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to move a slot from.");
        }

        textSlot.Style = slotTextStyle.DeepClone();

        // Save and Post message 
        new BookPageEditedMessage(page).Publish();
        this.SaveCurrentBook();
    }

    public void ApplyTextSlotFontToAll(SlotTextStyle selectedSlotTextStyle)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to update a text style in.");
        }

        // Update the styles 
        string fontFamily = selectedSlotTextStyle.FontFamily;
        foreach (var style in this.CurrentBook.TextStyles)
        {
            style.FontFamily = fontFamily;
        }

        // Update the existing slots 
        var allPages = this.CurrentBook.AllPages();
        foreach (var page in allPages)
        {
            foreach (var slot in page.Slots)
            {
                if (slot is TextSlot textSlot)
                {
                    textSlot.Style.FontFamily = fontFamily;
                }
            }
        }

        // Save and Post messages 
        new BookStylesEditedMessage().Publish();
        foreach (var page in allPages)
        {
            new BookPageEditedMessage(page).Publish();
        }

        this.SaveCurrentBook();
    }

    public void ApplyTextSlotColorToAll(SlotTextStyle selectedSlotTextStyle)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to update a text style in.");
        }

        byte red = selectedSlotTextStyle.Red;
        byte green = selectedSlotTextStyle.Green;
        byte blue = selectedSlotTextStyle.Blue;

        // Update the styles 
        foreach (var style in this.CurrentBook.TextStyles)
        {
            style.Colorize(red, green, blue);
        }

        // Update the existing slots 
        var allPages = this.CurrentBook.AllPages();
        foreach (var page in allPages)
        {
            foreach (var slot in page.Slots)
            {
                if (slot is TextSlot textSlot)
                {
                    textSlot.Style.Colorize(red, green, blue);
                }
            }
        }

        // Save and Post messages 
        new BookStylesEditedMessage().Publish();
        foreach (var page in allPages)
        {
            new BookPageEditedMessage(page).Publish();
        }

        this.SaveCurrentBook();
    }

    public void ApplyTextSlotStyleToStyle(SlotTextStyle selectedSlotTextStyle)
    {
        if (this.CurrentBook == null)
        {
            throw new InvalidOperationException("No current book to update a text style in.");
        }

        // Update the style
        foreach (var style in this.CurrentBook.TextStyles)
        {
            if (style.FriendlyName == selectedSlotTextStyle.FriendlyName)
            {
                style.DeepCloneFrom(selectedSlotTextStyle);
                break;
            }
        }

        // Apply the updated style to the existing slots
        var allPages = this.CurrentBook.AllPages();
        foreach (var page in allPages)
        {
            foreach (var slot in page.Slots)
            {
                if (slot is TextSlot textSlot)
                {
                    if (textSlot.Style.FriendlyName == selectedSlotTextStyle.FriendlyName)
                    {
                        textSlot.Style.DeepCloneFrom(selectedSlotTextStyle);
                    }
                }
            }
        }

        // Save and Post messages 
        new BookStylesEditedMessage().Publish();
        foreach (var page in allPages)
        {
            new BookPageEditedMessage(page).Publish();
        }

        this.SaveCurrentBook();
    }

    #endregion Text Styles
}
