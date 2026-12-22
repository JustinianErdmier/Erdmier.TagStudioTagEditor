global using System.Globalization;

global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Input;
global using Avalonia.Interactivity;
global using Avalonia.Markup.Xaml;
global using Avalonia.Media;
global using Avalonia.Media.Immutable;

global using CommunityToolkit.Mvvm.ComponentModel;
global using CommunityToolkit.Mvvm.Input;

global using Erdmier.TagStudioTagEditor.Application.Common.Extensions;
global using Erdmier.TagStudioTagEditor.Application.Common.Graphs;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.LoadDemoGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.OpenGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.CreateTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.DeleteTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.UpdateTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Layout.ArrangeGraph;
global using Erdmier.TagStudioTagEditor.Domain.Categories;
global using Erdmier.TagStudioTagEditor.Domain.Layout;
global using Erdmier.TagStudioTagEditor.Domain.Tags;
global using Erdmier.TagStudioTagEditor.Presentation.Common;
global using Erdmier.TagStudioTagEditor.Presentation.Composition;
global using Erdmier.TagStudioTagEditor.Presentation.Controls;
global using Erdmier.TagStudioTagEditor.Presentation.Core.Views;
global using Erdmier.TagStudioTagEditor.Presentation.Models;
global using Erdmier.TagStudioTagEditor.Presentation.Resources;
global using Erdmier.TagStudioTagEditor.Presentation.ViewModels;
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

global using ErrorOr;

global using Mediator;

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
