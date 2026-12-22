namespace Lyt.PhotoPostPro.Shell;

using Lyt.Avalonia.Mvvm.Notifying;

public sealed partial class ShellViewModel
    : ViewModel<ShellView>,
    IRecipient<ToolbarCommandMessage>,
    IRecipient<LanguageChangedMessage>
{
    private readonly PhotoPostProModel model;
    private readonly Fullscreen fullscreen;
    private readonly INotify notifier;
    private readonly IToaster toaster;
    private readonly IAnimationService animationService;
    private readonly IDialogService dialogService;

    private ViewSelector<ActivatedView>? viewSelector;
    private bool isFirstActivation;

    [ObservableProperty]
    public partial NotificationsPanelViewModel NotificationsPanelViewModel { get; set; }

    public ShellViewModel(
        PhotoPostProModel photoPostProModel,
        INotify notifier, IToaster toaster, IAnimationService animationService, IDialogService dialogService)
    {
        this.model = photoPostProModel;
        this.model.CameraManager.Initialize(App.MtpService);
        this.notifier = notifier; 
        this.toaster = toaster;
        this.animationService = animationService;
        this.dialogService = dialogService;

        this.NotificationsPanelViewModel = new(); 

        this.fullscreen = new Fullscreen(App.MainWindow);
        this.MouseMonitor = new Mouse();
        this.MouseMonitor.Start(App.MainWindow);
        this.KeyboardMonitor = new Keyboard();
        this.KeyboardMonitor.Start(App.MainWindow);
        ToolsStatics.LoadFontFamilies();
        this.model.SetupLanguage();
        this.Subscribe<ToolbarCommandMessage>();
        this.Subscribe<LanguageChangedMessage>();

        // Disable photo book if not debugging
        // this.PhotoBookIsDisabled = !Debugger.IsAttached;
        this.PhotoBookIsDisabled = false; 
    }

    [ObservableProperty]
    public partial bool NavigationBarIsEnabled { get; set; }

    [ObservableProperty]
    public partial bool PhotoBookIsDisabled { get; set; }

    [ObservableProperty]
    public partial string AppName { get; set; } = string.Empty;

    public Mouse MouseMonitor { get; private set; }

    public Keyboard KeyboardMonitor { get; private set; }

    public ViewSelector<ActivatedView> ViewSelector
        => this.viewSelector ?? throw new Exception("No view selector");

    public Panel ModalHost => this.View.ToasterHost;

    public void Receive(LanguageChangedMessage _)
        => this.LocalizeAppTitle();

    public void Receive(ToolbarCommandMessage message)
    {
        if (this.viewSelector is null)
        {
            return;
        }

        if (message.Command == ToolbarCommandMessage.ToolbarCommand.GoFullscreen)
        {
            ViewModel? viewModel = this.viewSelector.CurrentPrimaryViewModel;
            if ((viewModel is null) || (viewModel.ViewBase is not View view))
            {
                return;
            }

            this.fullscreen.GoFullscreen(this.View.ShellViewContent, view);
            if (this.fullscreen.FullScreenWindow is Window fullscreenWindow)
            {
                // Monitor mouse button states in the fullscreen window 
                this.MouseMonitor = new Mouse();
                this.MouseMonitor.Start(fullscreenWindow);
            }
        }
        else if (message.Command == ToolbarCommandMessage.ToolbarCommand.BackToWindowed)
        {
            this.fullscreen.ReturnToWindowed();

            // Now, back to monitoring mouse button states in the app main window 
            this.MouseMonitor = new Mouse();
            this.MouseMonitor.Start(App.MainWindow);
        }
    }

    public override void OnViewLoaded()
    {
        this.Logger.Debug("OnViewLoaded begins");
        base.OnViewLoaded();
        if (this.View is null)
        {
            throw new Exception("Failed to startup...");
        }

        this.LocalizeAppTitle();

        // Create all statics views and bind them 
        this.SetupWorkflow();
        this.Logger.Debug("OnViewLoaded SetupWorkflow complete");

        // Almost Ready 
        this.toaster.Host = this.View.ToasterHost;
        this.toaster.Show(
            this.Localize("Shell.Greetings"), this.Localize("Imaging.InProgressHelp"),
            2_200, InformationLevel.Info);

        this.isFirstActivation = true;
        bool isFirstRun = this.model.IsFirstRun;
        this.NavigationBarIsEnabled = !isFirstRun;

        // ! viewSelector is Always there
        this.viewSelector!.SelectView(isFirstRun ? ActivatedView.Language : ActivatedView.Library);
        HotKeys.Instance.Set(this.View);

        this.Logger.Debug("OnViewLoaded complete");

        Schedule.OnUiThread(
            2500,
                () => { this.notifier.Notify("Shell.Ready", "Shell.Greetings", 10_000); },
                DispatcherPriority.ApplicationIdle);

        // #if LYT_DEBUG
        //Schedule.OnUiThread(
        //    1500,
        //        () => { this.model.BookManager.Test(); },
        //        DispatcherPriority.ApplicationIdle);
        // #endif
    }

    private void LocalizeAppTitle()
        => this.AppName = string.Format("{0} - ( {1} )", this.Localize("Shell.AppName"), App.Version);

    private void SetupWorkflow()
    {
        if (this.View is not ShellView view)
        {
            throw new Exception("No view: Failed to startup...");
        }

        var selectableViews = new List<SelectableView<ActivatedView>>();

        void Setup<TViewModel, TControl, TToolbarViewModel, TToolbarControl>(
                ActivatedView activatedView, Control? control = null)
            where TViewModel : ViewModel<TControl>
            where TControl : UserControl, IView, new()
            where TToolbarViewModel : ViewModel<TToolbarControl>
            where TToolbarControl : UserControl, IView, new()
        {
            var vm = App.GetRequiredService<TViewModel>();
            vm.CreateViewAndBind();
            var vmToolbar = App.GetRequiredService<TToolbarViewModel>();
            vmToolbar.CreateViewAndBind();
            selectableViews.Add(
                new SelectableView<ActivatedView>(activatedView, vm, control, vmToolbar));
        }

        void SetupNoToolbar<TViewModel, TControl>(
                ActivatedView activatedView, Control? control)
            where TViewModel : ViewModel<TControl>
            where TControl : UserControl, IView, new()
        {
            var vm = App.GetRequiredService<TViewModel>();
            vm.CreateViewAndBind();
            selectableViews.Add(new SelectableView<ActivatedView>(activatedView, vm, control));
        }

        #region  Unused for now 
        //void SetupNoToolbarNoButton<TViewModel, TControl>(ActivatedView activatedView)
        //    where TViewModel : ViewModel<TControl>
        //    where TControl : Control, IView, new()
        //{
        //    var vm = App.GetRequiredService<TViewModel>();
        //    vm.CreateViewAndBind();
        //    selectableViews.Add(new SelectableView<ActivatedView>(activatedView, vm, null));
        //}

        // Unused for now 
        //void SetupToolboxNoToolbar<TViewModel, TControl, TToolboxViewModel, TToolboxControl>(
        //        ActivatedView activatedView, Control? control)
        //    where TViewModel : ViewModel<TControl>
        //    where TControl : Control, IView, new()
        //    where TToolboxViewModel : ViewModel<TToolboxControl>
        //    where TToolboxControl : Control, IView, new()
        //{
        //    var vm = App.GetRequiredService<TViewModel>();
        //    vm.CreateViewAndBind();
        //    var vmToolbox = App.GetRequiredService<TToolboxViewModel>();
        //    vmToolbox.CreateViewAndBind();
        //    var v = vmToolbox.View; 
        //    var selectable = new SelectableView<ActivatedView>(activatedView, vm, control, null, vmToolbox);
        //    selectableViews.Add(selectable);
        //}
        #endregion  Unused for now 

        // Views present in the main selector on the left  
        Setup<LibraryViewModel, LibraryView, LibraryToolbarViewModel, LibraryToolbarView>(
            ActivatedView.Library, view.LibraryButton);
        SetupNoToolbar<CameraViewModel, CameraView>(ActivatedView.Camera, view.CameraButton);
        Setup<BookViewModel, BookView, BookToolbarViewModel, BookToolbarView>(ActivatedView.PhotoBook, view.PhotoBookButton);
        Setup<GalleryViewModel, GalleryView, GalleryToolbarViewModel, GalleryToolbarView>(
            ActivatedView.Gallery, view.GalleryButton);
        SetupNoToolbar<ImportViewModel, ImportView>(ActivatedView.Import, view.ImportButton);
        SetupNoToolbar<ToolsViewModel, ToolsView>(ActivatedView.Tools, view.ToolsButton);
        Setup<DocumentationViewModel, DocumentationView, DocumentationToolbarViewModel, DocumentationToolbarView>(
            ActivatedView.Documentation, view.DocumentationButton);
        Setup<LanguageViewModel, LanguageView, LanguageToolbarViewModel, LanguageToolbarView>(
            ActivatedView.Language, view.FlagButton);

        // No button for First Run 
        SetupNoToolbar<FirstRunViewModel, FirstRunView>(ActivatedView.FirstRun, null);

        // No button for process view, as it is only used as a secondary view (from single or folder)
        Setup<ProcessViewModel, ProcessView, ProcessToolbarViewModel, ProcessToolbarView>(ActivatedView.Process);

        // No toolbar and no button for the culling view, as it is only used as a secondary view (from the Library view)
        Setup<CullingViewModel, CullingView, CullingToolbarViewModel, CullingToolbarView>(ActivatedView.Culling);

        // Needs to be kept alive as a class member, or else callbacks will die (and wont work) 
        this.viewSelector =
            new ViewSelector<ActivatedView>(
                this.View.ShellViewContent,
                this.View.ShellViewToolbar,
                this.View.SelectionGroup,
                selectableViews,
                this.OnViewSelected,
                this.View.ShellViewToolbox,
                this.animationService);

        // Process view is only activated from single or folder view, so disable it by default
        ViewSelector<ActivatedView>.Disable(ActivatedView.Process);
    }

    private void OnViewSelected(ActivatedView activatedView)
    {
        if (this.viewSelector is null)
        {
            throw new Exception("No view selector");
        }

        if (!this.isFirstActivation && this.model.IsFirstRun)
        {
            this.NavigationBarIsEnabled = true;
            this.model.ClearFirstRun();
        }

        this.isFirstActivation = false;
    }

    internal void EnableAndSelect(ActivatedView view)
    {
        // ! viewSelector is Always there
        this.viewSelector!.EnableView(view);

        // ! viewSelector is Always there
        this.viewSelector!.SelectView(view);
    }

    [RelayCommand]
    public void OnLibrary() => this.viewSelector?.SelectView(ActivatedView.Library);

    [RelayCommand]
    public void OnCamera() => this.viewSelector?.SelectView(ActivatedView.Camera);

    [RelayCommand]
    public void OnPhotoBook() => this.viewSelector?.SelectView(ActivatedView.PhotoBook);

    [RelayCommand]
    public void OnGallery() => this.viewSelector?.SelectView(ActivatedView.Gallery);

    [RelayCommand]
    public void OnImport() => this.viewSelector?.SelectView(ActivatedView.Import);

    [RelayCommand]
    public void OnDocumentation() => this.viewSelector?.SelectView(ActivatedView.Documentation);

    [RelayCommand]
    public void OnLanguage() => this.viewSelector?.SelectView(ActivatedView.Language);

    [RelayCommand]
    public void OnTools() => this.viewSelector?.SelectView(ActivatedView.Tools);

    [RelayCommand]
    public void OnHelp() => this.viewSelector?.SelectView(ActivatedView.FirstRun);

    [RelayCommand]
    public void OnClose()
    {
        if (this.CanClose())
        {
            OnExit();
        }
    }

    internal bool CanClose()
    {
        if (this.KeyboardMonitor.Modifiers.HasFlag(KeyModifiers.Shift))
        {
            // Do not ask when "shifting" 
            return true;
        }

        var primaryViewModel = this.viewSelector?.CurrentPrimaryViewModel;
        if ((primaryViewModel is LibraryViewModel) ||
            (primaryViewModel is GalleryViewModel) ||
            (primaryViewModel is ToolsViewModel) ||
            (primaryViewModel is SettingsViewModel) ||
            (primaryViewModel is DocumentationViewModel) ||
            (primaryViewModel is FirstRunViewModel) ||
            (primaryViewModel is LanguageViewModel))
        {
            // Do not ask when doing numdane 'things'  
            return true;

            // Will ask for confirmation when closing the app from :
            // the camera view, import view, process view, or culling view.
        }

        if (this.dialogService is DialogService modalService)
        {
            var vm = new CanCloseDialogModel();
            modalService.RunViewModelModal(this.ModalHost, vm, this.OnCloseCanClose);
            return false;
        }

        return true;
    }

    private void OnCloseCanClose(object? _, bool result)
    {
        if (result)
        {
            OnExit();
        }
        ;
    }

    private static async void OnExit()
    {
        var application = App.GetRequiredService<IApplicationBase>();
        await application.Shutdown();
    }
}