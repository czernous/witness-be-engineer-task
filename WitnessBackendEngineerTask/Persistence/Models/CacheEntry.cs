using Contracts;
using System.ComponentModel.DataAnnotations;

namespace Persistence.Models;

/// <summary>
/// Represents a cache entry containing lease data along with processing metadata.
/// </summary>
public class CacheEntry
{
    /// <summary>
    /// Gets or sets the title number (primary key).
    /// </summary>
    [Key]
    [Required]
    [MaxLength(200)]
    public string TitleNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current processing status.
    /// </summary>
    public ProcessingStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the serialized lease result entry JSON (null if not yet completed).
    /// </summary>
    public string? DataJson { get; set; }

    /// <summary>
    /// Gets or sets the error message if processing failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when the entry was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the timestamp when the entry was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
