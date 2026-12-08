using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>A whole review as one workbook (R8): the headline figures, then one sheet for each list. It holds exactly what the caller's own page holds. Pure.</summary>
public static class ReviewWorkbook
{
    public static IReadOnlyList<XlsxWriter.Sheet> Sheets(ReviewData review)
    {
        IReadOnlyList<string> head = [$"{review.Title}. As of {review.AsOfDate:yyyy-MM-dd}.", "Synthetic demonstration data.", review.Basis];
        var figures = review.Figures.Select(f => (IReadOnlyList<object?>)[f.Label, f.Value, f.Unit, f.Note]).ToList();
        var sheets = new List<XlsxWriter.Sheet> { new("Figures", head, ["Figure", "Value", "Unit", "Note"], figures) };
        foreach (var list in review.Lists)
        {
            IReadOnlyList<string> comments = list.TotalRows > list.Rows.Count ? [.. head, $"The first {list.Rows.Count} of {list.TotalRows} rows, as on the page."] : head;
            var rows = list.Rows.Select(r => (IReadOnlyList<object?>)list.Columns.Select(c => r.Cells.GetValueOrDefault(c.Key)).ToList()).ToList();
            sheets.Add(new XlsxWriter.Sheet(list.Title, comments, list.Columns.Select(c => c.Label).ToList(), rows));
        }
        return sheets;
    }
}
