
#region System + MSFT 

global using System;
global using System.Collections;
global using System.Collections.Concurrent;
global using System.Collections.Generic;
global using System.Collections.ObjectModel;
global using System.Collections.Specialized;
global using System.ComponentModel;
global using System.Diagnostics;
global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
global using System.IO;
global using System.Linq;
global using System.Reflection;
global using System.Runtime.CompilerServices;
global using System.Runtime.InteropServices;
global using System.Runtime.Versioning;
global using System.Text;
global using System.Threading;
global using System.Threading.Tasks;
global using System.Windows.Input;

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;

global using CommunityToolkit.Mvvm.ComponentModel;
global using CommunityToolkit.Mvvm.Input;
global using CommunityToolkit.Mvvm.Messaging;

#endregion System 

#region Avalonia 

global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Controls.ApplicationLifetimes;
global using Avalonia.Controls.Generators;
global using Avalonia.Controls.Primitives;
global using Avalonia.Controls.Shapes;
global using Avalonia.Data;
global using Avalonia.Data.Converters;
global using Avalonia.Data.Core.Plugins;
global using Avalonia.Input;
global using Avalonia.Input.Platform;
global using Avalonia.Interactivity;
global using Avalonia.Layout;
global using Avalonia.Markup.Xaml;
global using Avalonia.Markup.Xaml.Styling;
global using Avalonia.Media;
global using Avalonia.Media.Imaging;
global using Avalonia.Media.Immutable;
global using Avalonia.Platform;
global using Avalonia.Platform.Storage;
global using Avalonia.Threading;
global using Avalonia.VisualTree;

#endregion Avalonia 

#region Framework 

global using Lyt.Framework.Interfaces;
global using Lyt.Framework.Interfaces.Binding;
global using Lyt.Framework.Interfaces.Localizing;
global using Lyt.Framework.Interfaces.Logging;
global using Lyt.Framework.Interfaces.Messaging;
global using Lyt.Framework.Interfaces.Modeling;
global using Lyt.Framework.Interfaces.Profiling;
global using Lyt.Framework.Interfaces.Randomizing;
global using Lyt.Framework.Interfaces.Dispatching;

global using Lyt.Avalonia.Interfaces.UserInterface;
global using Lyt.Avalonia.Controls;
global using Lyt.Avalonia.Controls.Images;
global using Lyt.Avalonia.Controls.Glyphs;

global using Lyt.Avalonia.Mvvm;
global using Lyt.Avalonia.Mvvm.Animations;
global using Lyt.Avalonia.Mvvm.Behaviors.DragDrop;
global using Lyt.Avalonia.Mvvm.Behaviors.DragMove;
global using Lyt.Avalonia.Mvvm.Behaviors.Visual;
global using Lyt.Avalonia.Mvvm.Dialogs;
global using Lyt.Avalonia.Mvvm.Input;
global using Lyt.Avalonia.Mvvm.Logging;
global using Lyt.Avalonia.Mvvm.Selector;
global using Lyt.Avalonia.Mvvm.Toasting;
global using Lyt.Avalonia.Mvvm.Utilities;

global using Lyt.Avalonia.Localizer;

global using Lyt.FileSystem;
global using Lyt.Model;
global using Lyt.Persistence;
global using Lyt.Utilities.Extensions;
global using Lyt.Utilities.Profiling;
global using Lyt.Utilities.Randomizing;

#endregion Framework 

global using PDFtoImage;

// global using SkiaSharp;

// Multiplatform dependencies 
//
global using Lyt.PhotoPostPro.MultiPlatformAbstractions.Mtp;
global using Lyt.PhotoPostPro.MultiPlatformAbstractions.Wallpaper;

// Main App assembly namespaces (Avalonia dependent)
//
global using Lyt.PhotoPostPro.Controls;
global using Lyt.PhotoPostPro.Panes;
global using Lyt.PhotoPostPro.Panes.HistogramPane;
global using Lyt.PhotoPostPro.Panes.CurvePane;
global using Lyt.PhotoPostPro.Panes.MetadataPane;
global using Lyt.PhotoPostPro.Interfaces;
global using Lyt.PhotoPostPro.Messaging;
global using Lyt.PhotoPostPro.Shell;
global using Lyt.PhotoPostPro.Utilities;

global using Lyt.PhotoPostPro.Workflow.Book;
global using Lyt.PhotoPostPro.Workflow.Book.Edit;
global using Lyt.PhotoPostPro.Workflow.Book.Manage;
global using Lyt.PhotoPostPro.Workflow.Book.Messages;
global using Lyt.PhotoPostPro.Workflow.Camera;
global using Lyt.PhotoPostPro.Workflow.Culling;
global using Lyt.PhotoPostPro.Workflow.Documentation;
global using Lyt.PhotoPostPro.Workflow.FirstRun;
global using Lyt.PhotoPostPro.Workflow.Library;
global using Lyt.PhotoPostPro.Workflow.Library.Dialogs;
global using Lyt.PhotoPostPro.Workflow.Gallery;
global using Lyt.PhotoPostPro.Workflow.Import;
global using Lyt.PhotoPostPro.Workflow.Import.File;
global using Lyt.PhotoPostPro.Workflow.Import.Folder;
global using Lyt.PhotoPostPro.Workflow.Language;
global using Lyt.PhotoPostPro.Workflow.Process;
global using Lyt.PhotoPostPro.Workflow.Process.Orient;
global using Lyt.PhotoPostPro.Workflow.Process.Straighten;
global using Lyt.PhotoPostPro.Workflow.Process.Compose;
global using Lyt.PhotoPostPro.Workflow.Process.Denoise;
global using Lyt.PhotoPostPro.Workflow.Process.Desaturation;
global using Lyt.PhotoPostPro.Workflow.Process.Exposure;
global using Lyt.PhotoPostPro.Workflow.Process.Contrast;
global using Lyt.PhotoPostPro.Workflow.Process.Lut;
global using Lyt.PhotoPostPro.Workflow.Process.Color;
global using Lyt.PhotoPostPro.Workflow.Process.TouchUp;
global using Lyt.PhotoPostPro.Workflow.Process.Sharpen;
global using Lyt.PhotoPostPro.Workflow.Process.Export;
global using Lyt.PhotoPostPro.Workflow.Process.Recovery;
global using Lyt.PhotoPostPro.Workflow.Process.Spotlight;
global using Lyt.PhotoPostPro.Workflow.Process.Vignette;
global using Lyt.PhotoPostPro.Workflow.Process.Filters;
global using Lyt.PhotoPostPro.Workflow.Process.WhiteBalance;
global using Lyt.PhotoPostPro.Workflow.Process.Shared;
global using Lyt.PhotoPostPro.Workflow.Settings;
global using Lyt.PhotoPostPro.Workflow.Shared;
global using Lyt.PhotoPostPro.Workflow.Tools;
global using Lyt.PhotoPostPro.Workflow.Tools.Editor;
global using Lyt.PhotoPostPro.Workflow.Tools.Exporting;
global using Lyt.PhotoPostPro.Workflow.Tools.Libraries;
global using Lyt.PhotoPostPro.Workflow.Tools.PhotoBooks;
global using Lyt.PhotoPostPro.Workflow.Tools.Signing;
global using Lyt.PhotoPostPro.Workflow.Tools.Statistics;
global using Lyt.PhotoPostPro.Workflow.Tools.Watermarking;


// Model assembly namespaces
//
global using Lyt.PhotoPostPro.Model;
global using Lyt.PhotoPostPro.Model.Camera;
global using Lyt.PhotoPostPro.Model.Export;
global using Lyt.PhotoPostPro.Model.Frames;
global using Lyt.PhotoPostPro.Model.Messaging;
global using Lyt.PhotoPostPro.Model.Library;
global using Lyt.PhotoPostPro.Model.Loader;
global using Lyt.PhotoPostPro.Model.LookUp;
global using Lyt.PhotoPostPro.Model.PhotoBook;
global using Lyt.PhotoPostPro.Model.PhotoBook.Layouts;
global using Lyt.PhotoPostPro.Model.PhotoBook.Pages;
global using Lyt.PhotoPostPro.Model.PhotoBook.Slots;
global using Lyt.PhotoPostPro.Model.PhotoBook.Typography;
global using Lyt.PhotoPostPro.Model.ProcessSteps;
global using Lyt.PhotoPostPro.Model.Process;
global using Lyt.PhotoPostPro.Model.Utilities;
