namespace Booknova.Application.Reports.Queries.GetClientRetentionReport;

public sealed record ClientRetentionReportDto(
    int TotalActiveClients,
    int NewClientsThisMonth,
    int ReturnedClientsThisMonth,
    int ChurnedClients,
    decimal RetentionRate,
    IReadOnlyList<ClientSegmentDto> Segments
);

public sealed record ClientSegmentDto(string Segment, int Count);
