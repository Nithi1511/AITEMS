namespace AITEMS.Web.Services.Export;

/// <summary>One column of an exported list.</summary>
/// <param name="Width">Relative width: a column of 2 is twice as wide as a column of 1.</param>
/// <param name="AlignRight">True for numbers.</param>
public sealed record ExportColumn(string Header, double Width = 1, bool AlignRight = false);

/// <summary>A list ready to be written as a file. A cell holding a number stays a number in Excel.</summary>
public sealed record ExportTable(string Title, string Subtitle, IReadOnlyList<ExportColumn> Columns, IReadOnlyList<object?[]> Rows)
{
    /// <summary>Keeps the rows in which any cell contains the text, the same way the search box on the page works.</summary>
    public ExportTable Search(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return this;
        var wanted = text.Trim();
        var rows = Rows.Where(row => row.Any(cell => CellText(cell).Contains(wanted, StringComparison.OrdinalIgnoreCase))).ToList();
        return this with { Rows = rows, Subtitle = $"{Subtitle} · search: \"{wanted}\"" };
    }

    public static string CellText(object? cell) => cell switch
    {
        null => string.Empty,
        decimal number => number.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
        IFormattable value => value.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => cell.ToString() ?? string.Empty,
    };
}

/// <summary>Writes an <see cref="ExportTable"/> in one file format.</summary>
public interface ITableExporter
{
    /// <summary>The name used in the address, such as "xlsx" or "pdf".</summary>
    string Format { get; }
    string ContentType { get; }
    byte[] Write(ExportTable table);
}

/// <summary>Picks the writer for a requested format.</summary>
public sealed class TableExporters(IEnumerable<ITableExporter> exporters)
{
    public ITableExporter? Find(string? format) =>
        exporters.FirstOrDefault(e => string.Equals(e.Format, format, StringComparison.OrdinalIgnoreCase));
}
