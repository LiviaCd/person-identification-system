namespace PersonIdentificationDashboard.Presentation.Endpoints;

public sealed record ListPersonsRequest(int Page = 1, int PageSize = 20);
