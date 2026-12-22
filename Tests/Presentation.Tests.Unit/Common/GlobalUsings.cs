global using System.Globalization;
global using System.Runtime.InteropServices;

global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Headless;
global using Avalonia.Input;
global using Avalonia.Media;
global using Avalonia.Media.Imaging;
global using Avalonia.Media.Immutable;
global using Avalonia.Platform;
global using Avalonia.Threading;
global using Avalonia.VisualTree;

global using Erdmier.TagStudioTagEditor.Application.Common.Graphs;
global using Erdmier.TagStudioTagEditor.Application.Features.Layout.ArrangeGraph;
global using Erdmier.TagStudioTagEditor.Domain.Layout;
global using Erdmier.TagStudioTagEditor.Domain.Tags;
global using Erdmier.TagStudioTagEditor.Presentation.Common;
global using Erdmier.TagStudioTagEditor.Presentation.Controls;
global using Erdmier.TagStudioTagEditor.Presentation.Core.Views;
global using Erdmier.TagStudioTagEditor.Presentation.Models;
global using Erdmier.TagStudioTagEditor.Presentation.Resources;
global using Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;
global using Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;
global using Erdmier.TagStudioTagEditor.Presentation.ViewModels.Dialogs;
global using Erdmier.TagStudioTagEditor.Presentation.ViewModels.Editor;
global using Erdmier.TagStudioTagEditor.Presentation.ViewModels.Graph;
global using Erdmier.TagStudioTagEditor.Presentation.ViewModels.Shell;
global using Erdmier.TagStudioTagEditor.Presentation.ViewModels.Sidebar;
global using Erdmier.TagStudioTagEditor.Presentation.ViewModels.Toasts;
global using Erdmier.TagStudioTagEditor.Presentation.Views.Dialogs;
global using Erdmier.TagStudioTagEditor.Presentation.Views.Editor;
global using Erdmier.TagStudioTagEditor.Presentation.Views.Graph;
global using Erdmier.TagStudioTagEditor.Presentation.Views.Shell;
global using Erdmier.TagStudioTagEditor.Presentation.Views.Sidebar;
global using Erdmier.TagStudioTagEditor.Presentation.Views.Toasts;

global using ErrorOr;

global using Mediator;

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;

global using LayoutKind = Erdmier.TagStudioTagEditor.Domain.Layout.LayoutKind;
