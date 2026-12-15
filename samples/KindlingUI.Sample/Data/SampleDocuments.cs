namespace KindlingUI.Sample.Data;

/// <summary>What the sample's documents hold before anyone has edited them.</summary>
public static class SampleDocuments
{
    public static byte[] Budget()
    {
        var workbook = new Workbook();
        workbook.AddSheet("Budget",
        [
            ["Department", "Q1", "Q2", "Q3", "Q4", "Year"],
            ["Engineering", 182000, 191500, 204000, 210500, "=SUM(B2:E2)"],
            ["Design", 64000, 66500, 66500, 71000, "=SUM(B3:E3)"],
            ["Marketing", 88000, 120500, 97000, 134000, "=SUM(B4:E4)"],
            ["Support", 51000, 52500, 55000, 58500, "=SUM(B5:E5)"],
            ["Total", "=SUM(B2:B5)", "=SUM(C2:C5)", "=SUM(D2:D5)", "=SUM(E2:E5)", "=SUM(F2:F5)"],
            ["Largest share", "=ROUND(MAX(B2:B5)/B6,3)", "=ROUND(MAX(C2:C5)/C6,3)", "=ROUND(MAX(D2:D5)/D6,3)", "=ROUND(MAX(E2:E5)/E6,3)", "=ROUND(MAX(F2:F5)/F6,3)"],
        ], columns: 12);
        workbook.AddSheet("Assumptions",
        [
            ["Headcount growth", 0.08],
            ["Salary increase", 0.035],
            ["Next year, total", "=Budget!F6*(1+B1)*(1+B2)"],
        ], columns: 12);
        return workbook.ToArray();
    }

    public static byte[] SmallSheet()
    {
        var workbook = new Workbook();
        workbook.AddSheet("First", Enumerable.Range(1, 20).Select(i => new object?[] { $"Item {i}", i, $"=B{i}*2" }), columns: 8);
        workbook.AddSheet("Second", [["Only row"]], columns: 8);
        return workbook.ToArray();
    }
}
