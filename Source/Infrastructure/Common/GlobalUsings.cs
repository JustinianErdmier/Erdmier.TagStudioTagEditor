global using System.Globalization;
global using System.IO.Abstractions;
global using System.Text.Encodings.Web;
global using System.Text.Json;
global using System.Text.Json.Serialization;

global using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;
global using Erdmier.TagStudioTagEditor.Application.Common.Graphs;
global using Erdmier.TagStudioTagEditor.Domain.Layout;
global using Erdmier.TagStudioTagEditor.Domain.Tags;
global using Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;
global using Erdmier.TagStudioTagEditor.Infrastructure.Logging;
global using Erdmier.TagStudioTagEditor.Infrastructure.Storage;

global using ErrorOr;

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;

global using Serilog;
global using Serilog.Core;
global using Serilog.Events;
