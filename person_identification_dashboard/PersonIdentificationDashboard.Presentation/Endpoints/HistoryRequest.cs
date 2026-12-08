namespace PersonIdentificationDashboard.Presentation.Endpoints;

public sealed record HistoryRequest(int Page = 1, int PageSize = 20);
