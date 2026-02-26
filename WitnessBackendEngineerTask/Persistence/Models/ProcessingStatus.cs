namespace Persistence.Models;

/// <summary>
/// Represents the current state of lease data processing for a title number.
/// </summary>
public enum ProcessingStatus
{
    /// <summary>
    /// Processing has not been initiated for this title.
    /// </summary>
    NotStarted = 0,

    /// <summary>
    /// Parsing is currently in progress.
    /// </summary>
    Processing = 1,

    /// <summary>
    /// Parsing completed successfully and data is available.
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Parsing failed due to an error.
    /// </summary>
    Failed = 3
}
