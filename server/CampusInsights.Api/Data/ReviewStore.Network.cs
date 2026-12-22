namespace CampusInsights.Api.Data;

// Internet and building technology (E23): the promise, the daily samples of the past year and the tickets opened by the as-of date.

public sealed class NetworkServiceRow
{
    public string PropertyCode { get; set; } = "";
    public string ProviderName { get; set; } = "";
    public decimal UptimeTarget { get; set; }
    public int PromisedMbps { get; set; }
    public decimal CreditPerDay { get; set; }
}

public sealed class NetworkDayRow
{
    public string PropertyCode { get; set; } = "";
    public string BuildingName { get; set; } = "";
    public DateOnly ServiceDate { get; set; }
    public decimal UptimeShare { get; set; }
    public int SampleMbps { get; set; }
    public int DeviceCount { get; set; }
}

public sealed class NetworkTicketRow
{
    public string TicketCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string CauseCode { get; set; } = "";
    public DateOnly OpenedDate { get; set; }
    public DateOnly? ClosedDate { get; set; }
}

public sealed class BedCountRow
{
    public string PropertyCode { get; set; } = "";
    public int Beds { get; set; }
}

public sealed record NetworkFacts(IReadOnlyList<NetworkServiceRow> Services, IReadOnlyList<NetworkDayRow> Days, IReadOnlyList<NetworkTicketRow> Tickets, IReadOnlyList<BedCountRow> Beds);

public sealed partial class DapperReviewStore
{
    public async Task<NetworkFacts> NetworkAsync(ReviewScope scope, CancellationToken ct)
    {
        var services = await Query<NetworkServiceRow>(Scoped + """
            SELECT sp.PropertyCode, s.ProviderName, s.UptimeTarget, s.PromisedMbps, s.CreditPerDay FROM dw.FactNetworkService s JOIN sp ON sp.PropertyKey = s.PropertyKey
            """, Args(scope), ct);
        var days = await Query<NetworkDayRow>(Scoped + """
            SELECT sp.PropertyCode, b.BuildingName, d.ServiceDate, d.UptimeShare, d.SampleMbps, d.DeviceCount
            FROM dw.FactNetworkDay d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN dw.DimBuilding b ON b.BuildingKey = d.BuildingKey
            WHERE d.ServiceDate <= @AsOf AND d.ServiceDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        var tickets = await Query<NetworkTicketRow>(Scoped + """
            SELECT t.TicketCode, sp.PropertyCode, t.CauseCode, t.OpenedDate, CASE WHEN t.ClosedDate <= @AsOf THEN t.ClosedDate END AS ClosedDate
            FROM dw.FactNetworkTicket t JOIN sp ON sp.PropertyKey = t.PropertyKey
            WHERE t.OpenedDate <= @AsOf AND t.OpenedDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        var beds = await Query<BedCountRow>(Scoped + "SELECT sp.PropertyCode, sp.TotalBedCapacity AS Beds FROM sp", Args(scope), ct);
        return new NetworkFacts(services, days, tickets, beds);
    }
}
