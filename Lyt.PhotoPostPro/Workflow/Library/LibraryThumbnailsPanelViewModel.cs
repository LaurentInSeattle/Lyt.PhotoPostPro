namespace Lyt.PhotoPostPro.Workflow.Library;

using static Lyt.PhotoPostPro.Workflow.Library.LibraryViewModel;

public sealed partial class LibraryThumbnailsPanelViewModel :
    ViewModel<LibraryThumbnailsPanelView>,
    IRecipient<LibraryKeywordsUpdateMessage>,
    ISelectListener
{
    private readonly PhotoPostProModel model;
    private readonly LibraryViewModel libraryViewModel;

    private HashSet<string>? metadataPaths;
    private bool isFilterActive;
    private bool isProgrammaticUpdate;

    public LibraryThumbnailsPanelViewModel(
        PhotoPostProModel model, LibraryViewModel libraryViewModel)
    {
        this.model = model;
        this.libraryViewModel = libraryViewModel;
        this.Subscribe<LibraryKeywordsUpdateMessage>();
    }

    [ObservableProperty]
    public partial bool SortOrder { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowRatingFilter { get; set; }

    [ObservableProperty]
    public partial bool ShowRatingControl { get; set; }

    [ObservableProperty]
    public partial bool ShowAll { get; set; } = true;

    [ObservableProperty]
    public partial int Rating { get; set; } = 1;

    [ObservableProperty]
    public partial bool ShowSearchWidgets { get; set; }

    [ObservableProperty]
    public partial bool IsFiltered { get; set; }

    [ObservableProperty]
    public partial string KeywordsText { get; set; } = string.Empty;

    private ObservableCollection<LibraryThumbnailViewModel> Thumbnails { get; set; } = [];

    [ObservableProperty]
    public partial ObservableCollection<LibraryThumbnailViewModel> DisplayedThumbnails { get; set; } = [];

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = string.Empty;

    public bool IsEmpty => this.Thumbnails.Count == 0;

    public void Receive(LibraryKeywordsUpdateMessage message)
        => Dispatch.OnUiThread(() => { this.ReceiveOnUiThread(); }, DispatcherPriority.Background);

    // Invoke OnFilter because we need to rebuild the metadata paths if needed 
    public void ReceiveOnUiThread() => this.OnFilter();

    public void SetViewingMode(Viewing viewing)
    {
        With.Flag(ref this.isProgrammaticUpdate, () =>
        {
            if (viewing == Viewing.Unrated)
            {
                this.ShowAll = true;
                this.ShowRatingFilter = false;
                this.ShowRatingControl = false; 
                this.ShowSearchWidgets = false;
            }
            else
            {
                this.ShowSearchWidgets = true;
                this.ShowRatingFilter = true;
                this.ShowRatingControl = this.ShowRatingFilter && !this.ShowAll;
            }
        });
    }

    public IEnumerable<string> GetUnratedThumbnailsPaths()
        => from thumb in this.Thumbnails
           // Filter out images already rated (0 => unrated) 
           where thumb.Metadata.Rating == 0
           // Reorder files by Date Captured 
           orderby thumb.Metadata.Captured ascending
           select thumb.Path;

    public void Populate(List<LibraryThumbnailViewModel> list)
    {
        this.Clear();
        if (list.Count > 0)
        {
            this.Thumbnails.CollectionChanged -= (_, _) => this.FilterAndSort();
            var collection = new ObservableCollection<LibraryThumbnailViewModel>(list);
            this.Thumbnails = collection;
            this.Thumbnails.CollectionChanged += (_, _) => this.FilterAndSort();
            this.FilterAndSort();
        }
    }

    public void Clear()
    {
        // Clear the panel 
        this.Thumbnails = [];
        this.DisplayedThumbnails = [];
    }

    public LibraryThumbnailViewModel? GetFirstDisplayed()
        => this.DisplayedThumbnails.FirstOrDefault();

    public void Remove(LibraryThumbnailViewModel thumbnail)
        // This should fire a collection changed event and trigger a sort
        => this.Thumbnails.Remove(thumbnail);

    public void Update(string path)
    {
        // Find old View model using the provided path and remove it 
        var oldVm =
            (from vm in this.Thumbnails
             where vm.Path.Equals(path, StringComparison.InvariantCultureIgnoreCase)
             select vm).FirstOrDefault();
        if (oldVm is null)
        {
            return;
        }

        this.Thumbnails.Remove(oldVm);

        // Bring in the new one 
        if (this.model.LibraryManager.LoadedThumbnails.TryGetValue(path, out var thumbnail))
        {
            // Add to list 
            LibraryThumbnailViewModel libraryThumbnailViewModel =
                new(this, path, thumbnail.Metadata, thumbnail.ImageBytes);
            this.Thumbnails.Add(libraryThumbnailViewModel);
        }
    }

    public bool TryFindThumbnail(Metadata metadata, [NotNullWhen(true)] out LibraryThumbnailViewModel? foundThumbnail)
    {
        foundThumbnail = null;
        foreach (var thumbnail in this.Thumbnails)
        {
            if (thumbnail.Metadata.FullPath.Equals(metadata.FullPath, StringComparison.InvariantCultureIgnoreCase))
            {
                foundThumbnail = thumbnail;
                return true;
            }
        }

        return false;
    }

    partial void OnShowAllChanged(bool value)
    {
        if (this.isProgrammaticUpdate)
        {
            return;
        }

        this.ShowRatingControl = this.ShowRatingFilter && !this.ShowAll;
        this.FilterAndSort();
    }

    partial void OnSortOrderChanged(bool value) => this.FilterAndSort();

    partial void OnRatingChanged(int value) => this.FilterAndSort();

    partial void OnKeywordsTextChanged(string value) => this.OnFilter();

    private void FilterAndSort()
    {
        this.isFilterActive = false;
        this.IsFiltered = false;
        if (this.Thumbnails.Count == 0)
        {
            this.DisplayedThumbnails.Clear();
            return;
        }

        // Filter thumbnails using metadata paths if not null and populated
        IEnumerable<LibraryThumbnailViewModel> filtered;
        if (this.metadataPaths is not null && this.metadataPaths.Count > 0)
        {
            this.isFilterActive = true;
            filtered =
                (from thumb in this.Thumbnails
                 where this.metadataPaths.Contains(thumb.Metadata.MetadataFullPath())
                 select thumb);
        }
        else
        {
            filtered = this.Thumbnails;
        }

        IEnumerable<LibraryThumbnailViewModel> sorted;
        if (this.ShowAll)
        {
            if (this.SortOrder)
            {
                sorted =
                    (from thumb in filtered
                     orderby thumb.Metadata.Captured ascending
                     select thumb);
            }
            else
            {
                sorted =
                    (from thumb in filtered
                     orderby thumb.Metadata.Captured descending
                     select thumb);
            }
        }
        else
        {
            if (this.SortOrder)
            {
                sorted =
                    (from thumb in filtered
                     where thumb.Metadata.Rating >= this.Rating
                     orderby thumb.Metadata.Captured ascending
                     select thumb);
            }
            else
            {
                sorted =
                    (from thumb in filtered
                     where thumb.Metadata.Rating >= this.Rating
                     orderby thumb.Metadata.Captured descending
                     select thumb);
            }
        }

        this.IsFiltered = this.ShowSearchWidgets && this.isFilterActive;
        this.DisplayedThumbnails = new(sorted);
        var first = sorted.FirstOrDefault();
        if (first is not null && this.IsBound)
        {
            // Does not work: possibly because of using virtualization 
            // first.View.BringIntoView();
            // Therefore directly manipulate the scroll viewer to scroll to top-left
            var scrollViewer = this.View.DisplayedThumbnailsScrollViewer;
            scrollViewer?.Offset = new(0.0, 0.0);
        }
    }

    [RelayCommand]
    public void OnFilter()
    {
        if (string.IsNullOrWhiteSpace(this.KeywordsText))
        {
            this.OnClear();
            return;
        }

        this.metadataPaths = this.model.LibraryManager.KeywordsLookup(this.KeywordsText);
        this.FilterAndSort();

        // If keyword search returns results auto select first sorted image 
        if (this.DisplayedThumbnails.Count > 0)
        {
            this.libraryViewModel.OnSelect(this.DisplayedThumbnails[0]);
        }
    }

    [RelayCommand]
    public void OnClear()
    {
        this.metadataPaths = null;
        if (!string.IsNullOrWhiteSpace(this.KeywordsText))
        {
            this.KeywordsText = string.Empty;
        }

        this.FilterAndSort();
    }

    public void OnSelect(object selectedObject)
    {
        //if (selectedObject is ThumbnailViewModel thumbnailViewModel)
        //{
        //    this.selectedThumbnail = thumbnailViewModel;
        //    var game = thumbnailViewModel.Game;
        //    if (this.selectedGame is null || this.selectedGame.Name != game.Name)
        //    {
        //        this.selectedGame = game;
        //        this.collectionViewModel.Select(game);
        //    }

        //    this.UpdateVisualSelection();
        //}
    }

    internal void UpdateVisualSelection()
    {
        //if (this.selectedGame is not null)
        //{
        //    foreach (ThumbnailViewModel thumbnailViewModel in this.Thumbnails)
        //    {
        //        if (thumbnailViewModel.Game == this.selectedGame)
        //        {
        //            thumbnailViewModel.ShowSelected();
        //        }
        //        else
        //        {
        //            thumbnailViewModel.ShowDeselected(this.selectedGame);
        //        }
        //    }
        //}
    }
}
