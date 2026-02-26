namespace LeaseApi.Models
{
    /// <summary>
    /// Response model when a title number is not found in the cache.
    /// </summary>
    public record StatusNotFoundResponse(
        string TitleNumber,
        string Message);
}
