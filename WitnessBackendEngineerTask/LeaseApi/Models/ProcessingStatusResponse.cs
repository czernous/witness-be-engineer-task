namespace LeaseApi.Models
{
    /// <summary>
    /// Response model for processing status information.
    /// </summary>
    public record ProcessingStatusResponse(
        string TitleNumber,
        string Status,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        string? ErrorMessage);
}
