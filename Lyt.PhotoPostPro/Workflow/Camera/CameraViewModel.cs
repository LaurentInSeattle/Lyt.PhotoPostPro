namespace Lyt.PhotoPostPro.Workflow.Camera;

public sealed partial class CameraViewModel :
    ViewModel<CameraView>,
    ISelectListener,
    IRecipient<DevicesFoundMessage>,
    IRecipient<DeviceStatusMessage>,
    IRecipient<DeviceBeginFileListMessage>,
    IRecipient<DeviceFileListMessage>,
    IRecipient<DeviceFileDownloadedMessage>,
    IRecipient<DeviceDownloadCompleteMessage>,
    IRecipient<DeviceFileDeletedMessage>,
    IRecipient<DeviceDeleteCompleteMessage>
{    
    private const string BeginTransferLocKey = "Workflow.Camera.BeginTransfer";
    private const string CancelTransferLocKey = "Workflow.Camera.CancelTransfer";
    private const string TransferAbortedLocKey = "Workflow.Camera.TransferAborted";
    private const string NoDeviceLocKey = "Workflow.Camera.NoDevice"; // "No camera or device found...";
    private const string DetectedLocKey = "Workflow.Camera.Detected"; // "Device or Camera detected.";
    private const string ConnectedLocKey = "Workflow.Camera.Connected"; // "Connected";
    private const string NotRespondingLocKey = "Workflow.Camera.NotResponding"; // "Not responding.";
    private const string InProgressLocKey = "Workflow.Camera.InProgress"; //     
    private const string NoFilesLocKey = "Workflow.Camera.NoFiles"; // "No files on device.";
    private const string FilesReadyLocKey = "Workflow.Camera.FilesReady"; // " files ready to transfer.";
    private const string TransferedToLocKey = "Workflow.Camera.TransferedTo";
    private const string TransferErrorLocKey = "Workflow.Camera.TransferError";
    private const string TransferCompleteFmtLocKey = "Workflow.Camera.TransferComplete"; //"Transfer complete: {0} images transfered, other files or errors: {1} ",
    private const string DeleteCompleteFmtLocKey = "Workflow.Camera.DeleteCompleteFmt"; // "Deletion complete: {0} images deleted, errors: {1} ",
    private const string DeleteAbortedLocKey = "Workflow.Camera.DeleteAborted";
    private const string DeleteErrorLocKey = "Workflow.Camera.DeleteError";
    private const string DeletedFomCameraLocKey = "Workflow.Camera.DeleteFromCamera";

    private readonly PhotoPostProModel model;
    private readonly CameraManager cameraMgr;
    private readonly LibraryManager libraryMgr;
    private readonly List<string> selectedFiles;
    private readonly List<string> downloadedFiles;
    private readonly List<FoundDevice> selectedDevices;

    private FoundDevice? foundDevice;
    // private bool nothingSaved;
    private bool isDownloading;

    public CameraViewModel(PhotoPostProModel photoPostProModel)
    {
        this.model = photoPostProModel;
        this.cameraMgr = this.model.CameraManager;
        this.libraryMgr = this.model.LibraryManager;
        this.selectedFiles = [];
        this.downloadedFiles = [];
        this.selectedDevices = [];
        this.Devices = [];
        this.ThumbnailsPanelViewModel = new(this.model, this);
        this.OtherFilesPanelViewModel = new(this.model, this);
    }

    [ObservableProperty]
    public partial bool SpinnerIsActive { get; set; } = false;

    [ObservableProperty]
    public partial bool ShowImagesOrOtherFiles { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowImages { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowOtherFiles { get; set; } = false;

    [ObservableProperty]
    public partial bool ShowDeviceSelection { get; set; } = false;

    [ObservableProperty]
    public partial bool ShowImagesSwitchIsVisible { get; set; } = false;

    [ObservableProperty]
    public partial ObservableCollection<DeviceViewModel> Devices { get; set; }

    [ObservableProperty]
    public partial OtherFilesPanelViewModel OtherFilesPanelViewModel { get; set; }

    [ObservableProperty]
    public partial WriteableBitmap? SelectedThumbnail { get; set; }

    [ObservableProperty]
    public partial MetadataViewModel? SelectedThumnailMetadataViewModel { get; set; }

    [ObservableProperty]
    public partial ThumbnailsPanelViewModel ThumbnailsPanelViewModel { get; set; }

    [ObservableProperty]
    public partial string NoDevice { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DeviceStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DownloadButtonText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool DownloadButtonIsDisabled { get; set; } = true;

    [ObservableProperty]
    public partial string FileDownloaded { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool AddToLibraryButtonIsDisabled { get; set; } = true;

    [ObservableProperty]
    public partial bool RemoveFromCameraButtonIsDisabled { get; set; } = true;

    [ObservableProperty]
    public partial bool SelectDeviceIsDisabled { get; set; } = true;

    public override void Activate(object? activationParameters)
    {
        base.Activate(activationParameters);

        this.Subscribe<DevicesFoundMessage>();
        this.Subscribe<DeviceStatusMessage>();
        this.Subscribe<DeviceBeginFileListMessage>();
        this.Subscribe<DeviceFileListMessage>();
        this.Subscribe<DeviceFileDownloadedMessage>();
        this.Subscribe<DeviceDownloadCompleteMessage>();
        this.Subscribe<DeviceFileDeletedMessage>();
        this.Subscribe<DeviceDeleteCompleteMessage>();

        this.NullifyDevice();
        this.selectedFiles.Clear();
        this.downloadedFiles.Clear();
        this.selectedDevices.Clear();
        this.Devices.Clear();
        this.model.CameraManager.ClearDownloadFolder();

        this.SelectedThumbnail = null;

        this.NoDevice = string.Empty;
        this.DeviceStatus = string.Empty;
        this.FileDownloaded = string.Empty;

        // Enforce property changed 
        this.DownloadButtonIsDisabled = false;
        this.DownloadButtonIsDisabled = true;
        this.DownloadButtonText = this.Localize(BeginTransferLocKey);

        this.AddToLibraryButtonIsDisabled = true;
        this.RemoveFromCameraButtonIsDisabled = true;

        // Enforce property changed 
        this.ShowImagesOrOtherFiles = false;
        this.ShowImagesOrOtherFiles = true;

        this.ShowImages = false;
        this.ShowOtherFiles = false;
        this.ShowDeviceSelection = false;
        this.ShowImagesSwitchIsVisible = false; 
        this.isDownloading = false;

        // this.nothingSaved = true;
        this.cameraMgr.BeginMonitoringCameraConnexion();

        // We are potentially about to launch heavy stuff, so clean up while we still can
        // We have about at least one second for Drag and drop to happen 
        this.Dispatcher.OnIdle(() => GC.Collect());
    }

    public override void Deactivate()
    {
        base.Deactivate();

        this.Unregister<DevicesFoundMessage>();
        this.Unregister<DeviceStatusMessage>();
        this.Unregister<DeviceBeginFileListMessage>();
        this.Unregister<DeviceFileListMessage>();
        this.Unregister<DeviceFileDownloadedMessage>();
        this.Unregister<DeviceDownloadCompleteMessage>();
        this.Unregister<DeviceFileDeletedMessage>();
        this.Unregister<DeviceDeleteCompleteMessage>();

        this.NullifyDevice();
        this.cameraMgr.EndMonitoringCameraConnexion();
        this.cameraMgr.EndDownloadingFiles();

        this.selectedFiles.Clear();
        this.downloadedFiles.Clear();
        this.selectedDevices.Clear();
        this.Devices.Clear();
        this.ThumbnailsPanelViewModel.Thumbnails.Clear();
        this.SelectedThumbnail = null;

        // Do not clear the download folder in case we need or want to recover
        // any file left in there
    }

    public void Receive(DevicesFoundMessage message)
        => Dispatch.OnUiThread(() => { this.OnDevicesConnected(message); }, DispatcherPriority.Background);

    public void Receive(DeviceStatusMessage message)
        => Dispatch.OnUiThread(() => { this.OnDeviceStatus(message); }, DispatcherPriority.Background);

    public void Receive(DeviceBeginFileListMessage message)
        => Dispatch.OnUiThread(() => { this.OnDeviceBeginFileList(message); }, DispatcherPriority.Background);

    public void Receive(DeviceFileListMessage message)
        => Dispatch.OnUiThread(() => { this.OnDeviceFileList(message); }, DispatcherPriority.Background);

    public void Receive(DeviceFileDownloadedMessage message)
        => Dispatch.OnUiThread(() => { this.OnDeviceFileDownloaded(message); }, DispatcherPriority.Background);

    public void Receive(DeviceDownloadCompleteMessage message)
        => Dispatch.OnUiThread(() => { this.OnDeviceDownloadComplete(message); }, DispatcherPriority.Background);

    public void Receive(DeviceFileDeletedMessage message)
        => Dispatch.OnUiThread(() => { this.OnDeviceFileDeleted(message); }, DispatcherPriority.Background);

    public void Receive(DeviceDeleteCompleteMessage message)
        => Dispatch.OnUiThread(() => { this.OnDeviceDeleteComplete(message); }, DispatcherPriority.Background);

    private void NullifyDevice()
    {
        if (this.foundDevice is not null)
        {
            this.cameraMgr.DisposeDevice(this.foundDevice);
            this.foundDevice = null;
        }
    }

    partial void OnShowImagesOrOtherFilesChanged(bool value)
    {
        this.ShowImages = value;
        this.ShowOtherFiles = !value;
    }

    private void OnDevicesConnected(DevicesFoundMessage message)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        var list = message.Devices;
        if (list.Count == 0)
        {
            this.NoDevice = this.Localize(NoDeviceLocKey); // "No camera or device found...";
            this.NullifyDevice();
            Schedule.OnUiThread(
                CameraManager.FastCameraMonitoringTime_ms / 2,
                () => { this.NoDevice = string.Empty; },
                DispatcherPriority.ApplicationIdle);
        }
        else
        {
            // Friendly name not available yet
            this.NoDevice = string.Empty;
            this.DeviceStatus = this.Localize(DetectedLocKey); // "Device or Camera detected.";
            if (list.Count > 1)
            {
                // User needs to select which device to use, so that we will not connect to it 
                this.Devices.Clear();
                foreach (var device in list)
                {
                    this.Devices.Add(new DeviceViewModel(this, device));
                }

                this.ShowImages = false;
                this.ShowOtherFiles = false;
                this.ShowDeviceSelection = true;
            }
        }
    }

    private void OnDeviceStatus(DeviceStatusMessage message)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        this.DeviceStatus =
            message.Device.FriendlyName + ": " +
            (message.IsConnected ?
                this.Localize(ConnectedLocKey) : //  "Connected" :
                this.Localize(NotRespondingLocKey)); //  "Not responding.");
        this.FileDownloaded = string.Empty;
    }

    private void OnDeviceBeginFileList(DeviceBeginFileListMessage _)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        this.FileDownloaded = this.Localize(InProgressLocKey); 
        this.SpinnerIsActive = true;
    }

    private void OnDeviceFileList(DeviceFileListMessage message)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        this.FileDownloaded = string.Empty;
        this.SpinnerIsActive = false;

        var device = message.Device;
        if (message.Files.Count == 0)
        {
            this.DeviceStatus =
                device.FriendlyName + ": " + this.Localize(NoFilesLocKey); // No files on device.";
            this.selectedFiles.Clear();
            this.NullifyDevice();
        }
        else
        {
            this.foundDevice = device;
            this.DeviceStatus =
                device.FriendlyName + ": " + message.Files.Count + " " + this.Localize(FilesReadyLocKey); // files ready to transfer.";
            this.DownloadButtonIsDisabled = false;
            this.selectedFiles.Clear();
            this.selectedFiles.AddRange(message.Files);
            this.downloadedFiles.Clear();

            this.ShowImages = true;
            this.ShowOtherFiles = false;
            this.ShowDeviceSelection = false;
        }
    }

    private void OnDeviceFileDownloaded(DeviceFileDownloadedMessage message)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        string transferedTo = this.Localize(TransferedToLocKey);
        string transferError = this.Localize(TransferErrorLocKey);
        if (message.IsSuccess)
        {
            this.downloadedFiles.Add(message.File);
            this.FileDownloaded =
                message.Device.FriendlyName + ":  " + message.File + "  " + transferedTo + ": " + message.Path;
            if (message.ThumbnailBytes is not null && message.Metadata is not null)
            {
                var thumbnail = new CameraThumbnailViewModel(this, message.Metadata, message.ThumbnailBytes);
                this.ThumbnailsPanelViewModel.Thumbnails.Add(thumbnail);
            }
        }
        else if (message.IsDownloaded)
        {
            this.FileDownloaded =
                message.Device.FriendlyName + ":  " + message.File + "  " + transferedTo + ": " + message.Path;
            var cameraFile = new CameraFileViewModel(this, message);
            this.OtherFilesPanelViewModel.Files.Add(cameraFile);
        }
        else
        {
            this.FileDownloaded = message.Device.FriendlyName + ":  " + message.File + "  " + transferError;
        }

        if ((this.ThumbnailsPanelViewModel.Thumbnails.Count > 0 ) && 
            (this.OtherFilesPanelViewModel.Files.Count > 0))
        {
            this.ShowImagesSwitchIsVisible = true; 
        }
    }

    private void OnDeviceDownloadComplete(DeviceDownloadCompleteMessage message)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        // Update UI 
        this.DownloadButtonText = this.Localize(BeginTransferLocKey);
        if (message.Completed)
        {
            string format = this.Localize(TransferCompleteFmtLocKey);
            this.FileDownloaded =
            string.Format(
                format, // "Transfer complete: {0} images transfered, other files or errors: {1} ",
                message.DownloadedCount, message.ErrorCount);
        }
        else
        {
            this.FileDownloaded = this.Localize(TransferAbortedLocKey); //"Transfer Aborted.";
        }

        // Sort thumbnails by date ascending 
        this.ThumbnailsPanelViewModel.Sort(ascending: true);

        // Update visibility of action buttons:  Enable buttons
        this.AddToLibraryButtonIsDisabled = false;
        this.RemoveFromCameraButtonIsDisabled = false;

        // this.UpdateVisibilityOfActionButtons();
    }

    private void UpdateVisibilityOfActionButtons()
    {
        // Update visibility of action buttons depending of checkboxes states 
        var thumbs = this.ThumbnailsPanelViewModel.Thumbnails;
        bool anyToAddToLibrary =
            (from thumb in thumbs where thumb.IsToAddToLibrary select thumb).Any();
        if (anyToAddToLibrary)
        {
            this.AddToLibraryButtonIsDisabled = false;
        }

        bool anyToRemoveFromCamera = (from thumb in thumbs where thumb.IsToRemoveFromCamera select thumb).Any();
        if (anyToRemoveFromCamera)
        {
            this.RemoveFromCameraButtonIsDisabled = false;
        }
    }

    private void OnDeviceFileDeleted(DeviceFileDeletedMessage message)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        if (message.IsSuccess)
        {
            string deleted = this.Localize(DeletedFomCameraLocKey);
            this.downloadedFiles.Add(message.File);
            this.FileDownloaded = message.Device.FriendlyName + ":  " + message.File + ":  " + deleted;

            // Remove thumb image from panel 
            var thumbViewModel =
                (from vm in this.ThumbnailsPanelViewModel.Thumbnails
                 where vm.Metadata.CameraFullPath == message.File
                 select vm)
                 .FirstOrDefault();
            if (thumbViewModel is not null)
            {
                this.ThumbnailsPanelViewModel.Thumbnails.Remove(thumbViewModel);
                return; 
            }

            // It could also be another file or video 
            var otherFileViewModel = 
                (from vm in this.OtherFilesPanelViewModel.Files
                 where vm.CameraFile == message.File
                 select vm)
                 .FirstOrDefault();
            if (otherFileViewModel is not null) 
            {
                // Remove entry in UI list 
                this.OtherFilesPanelViewModel.Files.Remove(otherFileViewModel);
            }
        }
        else
        {
            string deleteError = this.Localize(DeleteErrorLocKey);
            this.FileDownloaded = message.Device.FriendlyName + ":  " + message.File + " " + deleteError;
        }
    }

    private void OnDeviceDeleteComplete(DeviceDeleteCompleteMessage message)
    {
        if (!this.IsActivated)
        {
            // ignore messages if we just moved away 
            return;
        }

        // Update UI 
        this.DownloadButtonText = this.Localize(BeginTransferLocKey);
        if (message.Completed)
        {
            string deleteCompleteFmt = this.Localize(DeleteCompleteFmtLocKey);
            this.FileDownloaded =
                string.Format(
                    deleteCompleteFmt, // "Deletion complete: {0} images deleted, errors: {1} ",
                    message.DeletedCount, message.ErrorCount);
        }
        else
        {
            string deleteAborted = this.Localize(DeleteAbortedLocKey);
            this.FileDownloaded = deleteAborted;
        }

        // Sort thumbnails by date ascending 
        this.ThumbnailsPanelViewModel.Sort(ascending: true);

        // Update visibility of action buttons: Enable buttons 
        this.AddToLibraryButtonIsDisabled = false;
        this.RemoveFromCameraButtonIsDisabled = false;
    }

    [RelayCommand]
    public void OnDownload()
    {
        if (this.foundDevice is null || this.selectedFiles.Count == 0)
        {
            return;
        }

        if (this.isDownloading)
        {
            this.cameraMgr.EndDownloadingFiles();
            this.DownloadButtonText = this.Localize(BeginTransferLocKey);
        }
        else
        {
            this.FileDownloaded = string.Empty;
            this.downloadedFiles.Clear();
            this.ThumbnailsPanelViewModel.Thumbnails.Clear();
            this.cameraMgr.BeginDownloadingFiles(this.foundDevice, this.selectedFiles);
            this.DownloadButtonText = this.Localize(CancelTransferLocKey);
        }

        this.isDownloading = !this.isDownloading;

        // Disable buttons while transfering 
        this.AddToLibraryButtonIsDisabled = true;
        this.RemoveFromCameraButtonIsDisabled = true;
    }

    [RelayCommand]
    public void OnAddToLibrary()
    {
        // TODO: Later: avoid making that copy 
        var toAddToLibrary =
            (from thumb in this.ThumbnailsPanelViewModel.Thumbnails
             where thumb.IsToAddToLibrary
             select thumb.Metadata).ToList();
        if (toAddToLibrary.Count == 0)
        {
            // TODO : Message User 
            return;
        }

        bool success = this.libraryMgr.AddDownloadedFiles(toAddToLibrary);

        // TODO : Message User about file count 
        //if (success)
        //{
        //    this.nothingSaved = false;
        //}
    }

    [RelayCommand]
    public void OnRemoveFromCamera()
    {
        if (this.foundDevice is null)
        {
            return;
        }

        if (this.ThumbnailsPanelViewModel.Thumbnails.Count == 0)
        {
            return;
        }

        // LATER 
        //if ( this.nothingSaved )
        //{
        //    // TODO : Message User 
        //    return; 
        //}

        // TODO: Later: avoid making that copy 
        var toRemoveFromCamera =
            (from thumb in this.ThumbnailsPanelViewModel.Thumbnails
             where (thumb.IsToRemoveFromCamera) && !string.IsNullOrWhiteSpace(thumb.Metadata.CameraFullPath)
             select thumb.Metadata.CameraFullPath).ToList();
        if (toRemoveFromCamera.Count == 0)
        {
            // TODO : Message User 
            return;
        }

        // Disable buttons while deleting 
        this.AddToLibraryButtonIsDisabled = true;
        this.RemoveFromCameraButtonIsDisabled = true;

        // Delete 
        this.cameraMgr.BeginDeletingFiles(this.foundDevice, toRemoveFromCamera);
    }

    public void OnSelect(object selectedObject)
    {
        if (selectedObject is CameraThumbnailViewModel cameraThumbnailViewModel)
        {
            this.SelectedThumbnail = cameraThumbnailViewModel.Thumbnail;
            if (this.SelectedThumnailMetadataViewModel is null)
            {
                this.SelectedThumnailMetadataViewModel = new MetadataViewModel(cameraThumbnailViewModel.Metadata);
            }
            else
            {
                this.SelectedThumnailMetadataViewModel.Update(cameraThumbnailViewModel.Metadata);
            }
        }
    }

    internal void RemoveFromCamera(string file)
    {
        if (this.foundDevice is null)
        {
            return;
        }

        // Disable buttons while deleting 
        this.AddToLibraryButtonIsDisabled = true;
        this.RemoveFromCameraButtonIsDisabled = true;

        // Delete 
        this.cameraMgr.BeginDeletingFiles(this.foundDevice, [file]);
    }

    [RelayCommand]
    public void OnSelectDevice()
    {
        if (this.selectedDevices.Count != 1)
        {
            return;
        }

        this.SelectDeviceIsDisabled = true;
        this.SpinnerIsActive = true;
        this.foundDevice = this.selectedDevices[0];
        this.cameraMgr.TryConnectTo(this.foundDevice);
    }

    internal void OnDeviceSelectionChanged(DeviceViewModel deviceViewModel, bool selected)
    {
        var device = deviceViewModel.Device;
        if (selected)
        {
            this.selectedDevices.Add(device);
        }
        else
        {
            this.selectedDevices.Remove(device);
        }

        this.SelectDeviceIsDisabled = this.selectedDevices.Count != 1;
    }
}
