namespace CampusInsights.Api.Data;

// Contracts and purchasing: what the review reads.

public sealed class ContractRow
{
    public string ContractCode { get; set; } = "";
    public string VendorName { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public decimal AnnualValue { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly InsuranceExpiryDate { get; set; }
}

public sealed class SpendRow
{
    public string CategoryCode { get; set; } = "";
    public decimal Budget { get; set; }
    public decimal Invoiced { get; set; }
    public decimal Committed { get; set; }
}

public sealed class InvoiceRow
{
    public string InvoiceCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string VendorName { get; set; } = "";
    public DateOnly ReceivedDate { get; set; }
    public decimal Amount { get; set; }
    public bool HasOrder { get; set; }
    public bool SharedReference { get; set; }
}

public sealed class VendorTotalRow
{
    public string VendorName { get; set; } = "";
    public decimal Spend { get; set; }
}

/// <summary>One purchase order of the year: what was ordered, from whom, and what has been invoiced against it.</summary>
public sealed class OrderRow
{
    public string CategoryCode { get; set; } = "";
    public string VendorName { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Invoiced { get; set; }
}

/// <summary>Days from receipt to payment, summed over the invoices paid in one month.</summary>
public sealed class PaymentMonthRow
{
    public DateOnly MonthStartDate { get; set; }
    public int Days { get; set; }
    public int Invoices { get; set; }
}

/// <summary>One vendor's year at one property: what the scorecard is read from.</summary>
public sealed class VendorScoreRow
{
    public string VendorCode { get; set; } = "";
    public string VendorName { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public decimal Spend { get; set; }
    public int Invoices { get; set; }
    public int ToCheck { get; set; }
    public int PaidDays { get; set; }
    public int Paid { get; set; }
}

public sealed record ContractFacts(IReadOnlyList<ContractRow> Contracts, IReadOnlyList<SpendRow> Spend, IReadOnlyList<InvoiceRow> Invoices, IReadOnlyList<VendorTotalRow> Vendors,
    IReadOnlyList<PaymentMonthRow> Payments, IReadOnlyList<VendorScoreRow> Scores,
    IReadOnlyList<OrderRow>? Orders = null);

public sealed partial class DapperReviewStore
{
    public async Task<ContractFacts> ContractsAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var contracts = await Query<ContractRow>(Scoped + """
            SELECT k.ContractCode, v.VendorName, sp.PropertyCode, k.CategoryCode, k.AnnualValue, k.StartDate, k.EndDate, k.InsuranceExpiryDate
            FROM dw.FactVendorContract k JOIN sp ON sp.PropertyKey = k.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = k.VendorKey
            """, args, ct);
        var spend = await Query<SpendRow>(Scoped + """
            SELECT x.CategoryCode, SUM(x.Budget) AS Budget, SUM(x.Invoiced) AS Invoiced, SUM(x.Committed) AS Committed
            FROM(SELECT b.CategoryCode, b.BudgetAmount AS Budget, CAST(0 AS DECIMAL(19,4)) AS Invoiced, CAST(0 AS DECIMAL(19,4)) AS Committed
                 FROM dw.FactCategoryBudget b JOIN sp ON sp.PropertyKey = b.PropertyKey WHERE b.FiscalYear = YEAR(@AsOf)
                 UNION ALL
                 SELECT o.CategoryCode, 0, i.Amount, 0 FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey
                 JOIN dw.FactPurchaseOrder o ON o.PurchaseOrderKey = i.PurchaseOrderKey WHERE i.ReceivedDate BETWEEN @YearStart AND @AsOf
                 UNION ALL
                 SELECT o.CategoryCode, 0, 0, o.Amount FROM dw.FactPurchaseOrder o JOIN sp ON sp.PropertyKey = o.PropertyKey
                 WHERE o.OrderDate BETWEEN @YearStart AND @AsOf
                   AND NOT EXISTS(SELECT 1 FROM dw.FactVendorInvoice i WHERE i.PurchaseOrderKey = o.PurchaseOrderKey AND i.ReceivedDate <= @AsOf)) x
            GROUP BY x.CategoryCode ORDER BY x.CategoryCode
            """, args, ct);
        var invoices = await Query<InvoiceRow>(Scoped + """
            SELECT i.InvoiceCode, sp.PropertyCode, v.VendorName, i.ReceivedDate, i.Amount,
                   CAST(CASE WHEN i.PurchaseOrderKey IS NULL THEN 0 ELSE 1 END AS BIT) AS HasOrder, CAST(d.Shared AS BIT) AS SharedReference
            FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = i.VendorKey
            CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM dw.FactVendorInvoice o WHERE o.VendorKey = i.VendorKey AND o.VendorReference = i.VendorReference
                                                  AND o.VendorInvoiceKey <> i.VendorInvoiceKey AND o.ReceivedDate <= @AsOf) THEN 1 ELSE 0 END AS Shared) d
            WHERE i.ReceivedDate <= @AsOf AND (i.PurchaseOrderKey IS NULL OR d.Shared = 1)
            """, args, ct);
        var vendors = await Query<VendorTotalRow>(Scoped + """
            SELECT v.VendorName, SUM(i.Amount) AS Spend FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = i.VendorKey
            WHERE i.PurchaseOrderKey IS NOT NULL AND i.ReceivedDate BETWEEN @YearStart AND @AsOf GROUP BY v.VendorName
            """, args, ct);
        var payments = await Query<PaymentMonthRow>(Scoped + """
            SELECT DATEFROMPARTS(YEAR(i.PaidDate), MONTH(i.PaidDate), 1) AS MonthStartDate, SUM(DATEDIFF(DAY, i.ReceivedDate, i.PaidDate)) AS Days, COUNT(*) AS Invoices
            FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey
            WHERE i.PaidDate BETWEEN @YearStart AND @AsOf GROUP BY DATEFROMPARTS(YEAR(i.PaidDate), MONTH(i.PaidDate), 1)
            """, args, ct);
        var scores = await Query<VendorScoreRow>(Scoped + """
            SELECT v.VendorCode, v.VendorName, sp.PropertyCode, SUM(i.Amount) AS Spend, COUNT(*) AS Invoices,
                   SUM(CASE WHEN i.PurchaseOrderKey IS NULL THEN 1 ELSE 0 END) AS ToCheck,
                   SUM(CASE WHEN i.PaidDate <= @AsOf THEN DATEDIFF(DAY, i.ReceivedDate, i.PaidDate) ELSE 0 END) AS PaidDays,
                   SUM(CASE WHEN i.PaidDate <= @AsOf THEN 1 ELSE 0 END) AS Paid
            FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = i.VendorKey
            WHERE i.ReceivedDate BETWEEN @YearStart AND @AsOf GROUP BY v.VendorCode, v.VendorName, sp.PropertyCode
            """, args, ct);
        var orders = await Query<OrderRow>(Scoped + """
            SELECT o.CategoryCode, v.VendorName, o.Amount,
                   COALESCE((SELECT SUM(i.Amount) FROM dw.FactVendorInvoice i WHERE i.PurchaseOrderKey = o.PurchaseOrderKey AND i.ReceivedDate <= @AsOf), 0) AS Invoiced
            FROM dw.FactPurchaseOrder o JOIN sp ON sp.PropertyKey = o.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = o.VendorKey
            WHERE o.OrderDate BETWEEN @YearStart AND @AsOf
            """, args, ct);
        return new ContractFacts(contracts, spend, invoices, vendors, payments, scores, orders);
    }
}
