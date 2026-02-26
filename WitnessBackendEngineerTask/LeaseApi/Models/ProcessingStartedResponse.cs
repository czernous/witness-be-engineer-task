namespace LeaseApi.Models
{
    public record ProcessingStartedResponse(
        string Status,
        string Message,
        string TitleNumber,
        string StatusEndpoint,
        string? Note);
}
