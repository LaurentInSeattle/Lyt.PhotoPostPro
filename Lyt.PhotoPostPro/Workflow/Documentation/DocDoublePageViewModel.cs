namespace Lyt.PhotoPostPro.Workflow.Documentation;

public sealed partial class DocDoublePageViewModel(int pageNumber, Bitmap leftPageBitmap, Bitmap? rightPageBitmap) 
    : ViewModel<DocDoublePageView>
{
    public readonly int PageNumber = pageNumber; 

    [ObservableProperty]
    public partial string PageNumberString { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Bitmap LeftPageBitmap { get; set; } = leftPageBitmap;

    [ObservableProperty]
    // The right page bitmap can be null if the document has an odd number of pages
    public partial Bitmap? RightPageBitmap { get; set; } = rightPageBitmap;
}
