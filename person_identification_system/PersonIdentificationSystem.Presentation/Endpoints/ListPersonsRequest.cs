namespace PersonIdentificationSystem.Presentation.Endpoints;

public sealed record ListPersonsRequest(int Page = 1, int PageSize = 20, string? Search = null);
