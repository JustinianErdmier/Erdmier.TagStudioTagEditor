global using System.Globalization;
global using System.IO.Abstractions;
global using System.IO.Abstractions.TestingHelpers;
global using System.Runtime.ExceptionServices;

global using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;
global using Erdmier.TagStudioTagEditor.Application.Common.Behaviours;
global using Erdmier.TagStudioTagEditor.Application.Common.Graphs;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.LoadDemoGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.OpenGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveGraph;
global using Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveRecoveryCopy;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.CreateTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.DeleteTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Editing.UpdateTag;
global using Erdmier.TagStudioTagEditor.Application.Features.Layout.ArrangeGraph;
global using Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common;
global using Erdmier.TagStudioTagEditor.Domain.Layout;
global using Erdmier.TagStudioTagEditor.Domain.Tags;

global using ErrorOr;

global using FluentValidation;

global using Mediator;

global using Microsoft.Extensions.Logging;
