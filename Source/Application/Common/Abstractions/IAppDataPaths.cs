namespace Erdmier.TagStudioTagEditor.Application.Common.Abstractions;

/// <summary>The per-user locations TagStudio Tag Editor writes under <c>%LOCALAPPDATA%\TagStudioTagEditor\</c> (SDD §4.7).</summary>
public interface IAppDataPaths
{
    /// <summary>The folder that holds the rolling log files, <c>Logs\</c> under <see cref="RootDirectory" />.</summary>
    string LogDirectory { get; }

    /// <summary>The folder that holds graphs rescued from an unexpected failure, <c>Recovery\</c> under <see cref="RootDirectory" />.</summary>
    string RecoveryDirectory { get; }

    /// <summary>The per-user data root, <c>%LOCALAPPDATA%\TagStudioTagEditor\</c>.</summary>
    string RootDirectory { get; }
}
