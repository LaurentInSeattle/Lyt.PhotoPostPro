namespace Lyt.PhotoPostPro.Workflow.Library;

public sealed partial class LibraryThumbnailViewModel :
    ViewModel<LibraryThumbnailView>,
    IRecipient<LanguageChangedMessage>
{
    public const double LargeBorderHeight = 292;
    public const double LargeImageHeight = 200;

    public readonly string Path;
    public Metadata Metadata;

    private readonly ISelectListener parent;

    [ObservableProperty]
    public partial double BorderHeight { get; set; }

    [ObservableProperty]
    public partial double ImageHeight { get; set; }

    [ObservableProperty]
    public partial int Rating { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MetadataString { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Details { get; set; } = string.Empty; 

    [ObservableProperty]
    public partial WriteableBitmap Thumbnail { get; set; }

    /// <summary>  Creates a thumbnail view model </summary>
    public LibraryThumbnailViewModel(ISelectListener parent, string path, Metadata metadata, byte[] imageBytes)
    {
        this.parent = parent;
        this.Path = path;
        this.Metadata = metadata;
        this.BorderHeight = LargeBorderHeight;
        this.ImageHeight = LargeImageHeight;
        this.Thumbnail = WriteableBitmap.Decode(new MemoryStream(imageBytes));
        this.Subscribe<LanguageChangedMessage>();

        this.Update(metadata);
    }

    // We need to reload the thumbnail view title, so that it will be properly localized
    public void Receive(LanguageChangedMessage _) => this.SetThumbnailStrings();

    internal void OnSelect() => this.parent.OnSelect(this);

#pragma warning disable CA1822 // Mark members as static
    // Relay commands cannot be static 

    [RelayCommand]
    public void OnIsToAddToLibraryChanged()
    {
        // TODO 
    }

    [RelayCommand]
    public void OnIsToRemoveFromCameraChanged()
    {
        // TODO 
    }

#pragma warning restore CA1822 // Mark members as static

    private void SetThumbnailStrings()
    {
        string? currentLanguage = this.Localizer.CurrentLanguage;
        if (!string.IsNullOrEmpty(currentLanguage))
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo(currentLanguage);
            Thread.CurrentThread.CurrentUICulture = new CultureInfo(currentLanguage);
        }

        this.Title = this.Metadata.Filename.Shorten(34);
        this.MetadataString =
            string.Format(
                    "{0} - {1} - {2} ",
                    this.Metadata.Extension, this.Metadata.Dimensions, this.Metadata.SizeMB);

        if (this.Metadata.HasExifMetadata)
        {
            (string date, string time) = this.Localizer.DateTimeStrings(this.Metadata.Captured); 
            this.Details = date + " " + time;
        }
        else
        {
            (string date, string time) = this.Localizer.DateTimeStrings(this.Metadata.FileDateUTC);
            string fileLabel = this.Localize("Workflow.Library.Thumbnail.File");
            this.Details = string.Format("{0} {1} {2}", fileLabel, date, time);
        }
    }

    internal void Update(Metadata metadata)
    {
        this.Metadata = metadata;
        this.Rating = metadata.Rating;
        this.SetThumbnailStrings();
    }

    //internal void ShowDeselected(Model.GameObjects.Game game)
    //{
    //}

    //internal void ShowSelected()
    //{
    //}
}
