global using System.Globalization;
global using System.IO.Abstractions;
global using System.Runtime.ExceptionServices;
global using System.Text;
global using System.Text.Json;

global using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;
global using Erdmier.TagStudioTagEditor.Application.Common.Extensions;
global using Erdmier.TagStudioTagEditor.Application.Common.Graphs;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.LoadDemoGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.OpenGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveRecoveryCopy;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.CreateTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.DeleteTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.UpdateTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Layout.ArrangeGraph;
global using Erdmier.TagStudioTagEditor.Domain.Layout;
global using Erdmier.TagStudioTagEditor.Domain.Tags;
global using Erdmier.TagStudioTagEditor.Infrastructure.Common.Extensions;
global using Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;
global using Erdmier.TagStudioTagEditor.Infrastructure.Storage;
global using Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.Common;

global using ErrorOr;

global using FluentValidation;

global using Mediator;

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
