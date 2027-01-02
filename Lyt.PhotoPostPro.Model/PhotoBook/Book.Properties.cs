namespace Lyt.PhotoPostPro.Model.PhotoBook;

using QuestPDF.Helpers;

// See:  https://github.com/GraphicMeat/PhotoBooks/blob/main/README.md 

public sealed partial class Book : IEditable
{
    public const string LowResPrefix = "Low_";
    public const string MediumResPrefix = "Medium_";
    public const string HighResPrefix = "High_";
    public const string JpgExtension = ".jpg";

    public Book( /* Required for serialization */ ) { }

    public string FriendlyName { get; set; } = string.Empty;

    public DateTime Created = DateTime.UtcNow;

    public DateTime Updated = DateTime.UtcNow;

    public string FolderName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string OutputPrintPdfPathName { get; set; } = string.Empty;

    public string OutputDisplayPdfPathName { get; set; } = string.Empty;

    public BookPage BookPage { get; set; } = BookPage.UsLetter;

    public BookBinding BookBinding { get; set; } = BookBinding.Left;

    public BookFormat Format { get; set; } = BookFormat.Landscape;

    public PageBackground DefaultPageBackground { get; set; } = PageBackground.Black;

    public ImageBorderStyle BorderStyle { get; set; } = ImageBorderStyle.None;

    public ImageBorderThickness BorderThickness { get; set; } = ImageBorderThickness.Thick;

    public bool WithFrontCover { get; set; } = true;

    public FrontCover? FrontCover { get; set; }

    public bool WithBackCover { get; set; } = true;

    public BackCover? BackCover { get; set; }

    public List<Page> Pages { get; set; } = [];

    public Dictionary<Guid, BookImage> ImageCandidates { get; set; } = [];

    public List<SlotTextStyle> TextStyles { get; set; } = [];

    public bool IsCalendar { get; set; } = false;

    public int CalendarYear { get; set; } = DateTime.UtcNow.Year;

    public bool FirstWeekDayIsMonday { get; set; } = false;

    public string LanguageCode { get; set; } = string.Empty;


    [JsonIgnore]
    public bool CanDelete => true;

    [JsonIgnore]
    public HashSet<Guid> IncludedImages { get; set; } = [];

    [JsonIgnore]
    public BookManager? BookManager { get; set; }

    [JsonIgnore]
    public ILocalizer? MaybeLocalizer { get; set; }

    [JsonIgnore]
    // ! Ok
    public ILocalizer Localizer => this.MaybeLocalizer!;

    [JsonIgnore]
    public ILogger? MaybeLogger { get; set; }

    [JsonIgnore]
    // ! Ok
    public ILogger Logger => this.MaybeLogger!;

    public PageSize PageSizeBase =>
        this.BookPage switch
        {
            BookPage.UsLetter => PageSizes.Letter,
            BookPage.EuroA4 => PageSizes.A4,
            _ => throw new NotImplementedException($"Book page {this.BookPage} is not implemented."),
        };

    public PageSize PageSize =>
            this.Format switch
            {
                BookFormat.Landscape => this.PageSizeBase.Landscape(),
                BookFormat.Portrait => this.PageSizeBase.Portrait(),
                _ => throw new NotImplementedException($"Book format {this.Format} is not implemented."),
            };

    public float PageWidth => this.PageSize.Width;

    public float PageHeight => this.PageSize.Height;
}
