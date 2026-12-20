namespace Lyt.PhotoPostPro.Workflow.Process.Export;

public sealed partial class ExportToolboxViewModel : ToolboxViewModel<ExportToolboxView, ExportStep>
{
    private bool isInitializing;
    private bool hasExported;

    public ExportToolboxViewModel()
    {
        this.SpinViewModel = new SpinViewModel()
        {
            IsVisible = false,
            IsActive = false,
        };
    }

    protected override string Title => this.Localize("Workflow.Export.Title");

    [ObservableProperty]
    public partial int Rating { get; set; }
    
    [ObservableProperty]
    public partial bool NothingExportedYet { get; set; }

    [ObservableProperty]
    public partial bool IsExporting { get; set; }

    [ObservableProperty]
    public partial bool IsNavigateButtonDisabled { get; set; }

    [ObservableProperty]
    public partial string AddToPhotoBookButtonText { get; set; } = string.Empty; 

    [ObservableProperty]
    public partial bool IsAddToPhotoBookButtonDisabled { get; set; }

    [ObservableProperty]
    public partial SpinViewModel SpinViewModel { get; set; }

    public override void Activate(object? activationParameters)
    {
        base.Activate(activationParameters);

        this.hasExported = false;
        this.NothingExportedYet = true; 
        this.IsNavigateButtonDisabled = true;
        this.IsAddToPhotoBookButtonDisabled = true; 
        With.Flag(ref this.isInitializing, () =>
        {
            var metadata = this.model.Workflow.Metadata;
            this.Rating = metadata.Rating;
        });
    }

    private void SpinWait(bool start = true)
    {
        this.SpinViewModel.IsVisible = start;
        this.SpinViewModel.IsActive = start;
    }

    [RelayCommand]
    public void OnExport()
    {
        // Collect parameters and filter exports to be done, then pass them to model.Export()
        var exportViewModel = App.GetRequiredService<ExportViewModel>();
        List<ImageExport> imageExports = [];
        foreach (var imageExportViewModel in exportViewModel.SelectedImageExports)
        {
            imageExports.Add(imageExportViewModel.ImageExport);
        }

        // Always launch a spinner for big or small files 
        this.IsExporting = true;
        this.SpinWait(start: true);

        Task.Run(() =>
        {
            try
            {
                this.model.Export(imageExports);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
            finally
            {
                // Error or not: stop the spinner and enable the buttons again
                Dispatch.OnUiThread(() =>
                {
                    this.SpinWait(start: false);
                    this.IsExporting = false;
                    this.hasExported = true;
                    this.NothingExportedYet = false; 
                    this.IsNavigateButtonDisabled = false;
                    var photobook = this.model.BookManager.CurrentBook; 
                    if ( photobook is null)
                    {
                        this.IsAddToPhotoBookButtonDisabled = true;
                        this.AddToPhotoBookButtonText = string.Empty;
                    }
                    else
                    {
                        this.IsAddToPhotoBookButtonDisabled = false;
                        this.AddToPhotoBookButtonText =
                            this.Localize("Workflow.Export.AddToPhotoBook") + ": '" + photobook.FriendlyName +"'"; 
                    }
                });
            }
        });
    }

    [RelayCommand]
    public void OnNavigate() => this.model.NavigateToExport();

    [RelayCommand]
    public void OnAddToPhotoBook()
    {
        if ( this.model.BookManager.CurrentBook is null)
        {
            return; 
        }

        this.model.AddToPhotoBook();
    }

    [RelayCommand]
    public void OnFinish()
    {
        // Warn if nothing exported 
        if (!this.hasExported)
        {
            // TODO 
        }

        new ToolbarCommandMessage(ToolbarCommandMessage.ToolbarCommand.BackToWindowed).Publish();
        this.model.Finish();
    }

    public void OnCleanup() => this.model.CleanupOldEdits(this.model.Workflow.Metadata);

    partial void OnRatingChanged(int value)
    {
        if (this.isInitializing)
        {
            return;
        }

        if (value <= 0 && value > 5)
        {
            return;
        }

        // Save new value to model and to disk 
        var metadata = this.model.Workflow.Metadata;
        metadata.Rating = value;
        this.model.LibraryManager.SaveMetadata(metadata);
    }
}
