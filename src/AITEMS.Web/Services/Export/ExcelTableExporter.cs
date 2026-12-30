using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace AITEMS.Web.Services.Export;

/// <summary>
/// Writes an Excel workbook (.xlsx) directly: a workbook is a zip of a few small XML files, so no library is needed.
/// Text is always written as text, never as a formula, so a reason beginning with "=" cannot run anything in Excel.
/// </summary>
public sealed class ExcelTableExporter(ExportBranding? branding = null) : ITableExporter
{
    private const int TitleStyle = 1, SubtitleStyle = 2, HeaderStyle = 3, TextStyle = 4, NumberStyle = 5;

    // Row 1 is kept free for the company banner; then title, details, a gap, and the headings.
    private const int TitleRow = 2, SubtitleRow = 3, HeaderRow = 5;
    private const int LogoHeightPixels = 40, EmuPerPixel = 9525;

    public string Format => "xlsx";
    public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public byte[] Write(ExportTable table)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var logo = branding?.Logo;
            Add(zip, "[Content_Types].xml", ContentTypes(logo is not null));
            Add(zip, "_rels/.rels", RootRelations);
            Add(zip, "xl/workbook.xml", Workbook);
            Add(zip, "xl/_rels/workbook.xml.rels", WorkbookRelations);
            Add(zip, "xl/styles.xml", Styles);
            Add(zip, "xl/worksheets/sheet1.xml", Sheet(table, logo is not null));
            if (logo is not null)
            {
                // A picture needs four parts: the image, a drawing that places it, and a link from each to the next.
                Add(zip, "xl/worksheets/_rels/sheet1.xml.rels", SheetRelations);
                Add(zip, "xl/drawings/drawing1.xml", Drawing(branding!));
                Add(zip, "xl/drawings/_rels/drawing1.xml.rels", DrawingRelations);
                using var image = zip.CreateEntry("xl/media/image1.png", CompressionLevel.NoCompression).Open();
                image.Write(logo);
            }
        }
        return buffer.ToArray();
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string Sheet(ExportTable table, bool withLogo)
    {
        var lastColumn = ColumnName(table.Columns.Count - 1);
        var lastRow = HeaderRow + table.Rows.Count;
        var xml = new StringBuilder();
        xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
           .Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">")
           // The heading row stays in view while the rows scroll.
           .Append($"<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"{HeaderRow}\" topLeftCell=\"A{HeaderRow + 1}\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>")
           .Append("<cols>");
        for (var i = 0; i < table.Columns.Count; i++)
            xml.Append(CultureInfo.InvariantCulture, $"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{Math.Round(table.Columns[i].Width * 14, 1)}\" customWidth=\"1\"/>");
        xml.Append("</cols><sheetData>");

        xml.Append("<row r=\"1\" ht=\"36\" customHeight=\"1\"/>"); // the banner sits over this row
        xml.Append($"<row r=\"{TitleRow}\" ht=\"24\" customHeight=\"1\">").Append(TextCell($"A{TitleRow}", table.Title, TitleStyle)).Append("</row>");
        xml.Append($"<row r=\"{SubtitleRow}\">").Append(TextCell($"A{SubtitleRow}", table.Subtitle, SubtitleStyle)).Append("</row>");

        xml.Append($"<row r=\"{HeaderRow}\" ht=\"20\" customHeight=\"1\">");
        for (var i = 0; i < table.Columns.Count; i++) xml.Append(TextCell($"{ColumnName(i)}{HeaderRow}", table.Columns[i].Header, HeaderStyle));
        xml.Append("</row>");

        for (var r = 0; r < table.Rows.Count; r++)
        {
            var number = HeaderRow + 1 + r;
            xml.Append($"<row r=\"{number}\">");
            for (var c = 0; c < table.Columns.Count; c++)
            {
                var cell = c < table.Rows[r].Length ? table.Rows[r][c] : null;
                var reference = $"{ColumnName(c)}{number}";
                xml.Append(cell is decimal or int or long or double
                    ? $"<c r=\"{reference}\" s=\"{NumberStyle}\"><v>{Convert.ToString(cell, CultureInfo.InvariantCulture)}</v></c>"
                    : TextCell(reference, ExportTable.CellText(cell), TextStyle));
            }
            xml.Append("</row>");
        }

        xml.Append("</sheetData>");
        if (table.Rows.Count > 0) xml.Append($"<autoFilter ref=\"A{HeaderRow}:{lastColumn}{lastRow}\"/>");
        xml.Append($"<mergeCells count=\"2\"><mergeCell ref=\"A{TitleRow}:{lastColumn}{TitleRow}\"/><mergeCell ref=\"A{SubtitleRow}:{lastColumn}{SubtitleRow}\"/></mergeCells>")
           .Append("<pageSetup orientation=\"landscape\" fitToHeight=\"0\"/>");
        if (withLogo) xml.Append("<drawing r:id=\"rId1\"/>");
        xml.Append("</worksheet>");
        return xml.ToString();
    }

    private static string TextCell(string reference, string text, int style) =>
        $"<c r=\"{reference}\" s=\"{style}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Escape(text)}</t></is></c>";

    /// <summary>XML-escapes the text and drops the control characters XML does not allow.</summary>
    private static string Escape(string text) =>
        SecurityElement.Escape(new string(text.Where(c => c >= ' ' || c is '\t' or '\n' or '\r').ToArray())) ?? string.Empty;

    /// <summary>0 is A, 25 is Z, 26 is AA.</summary>
    private static string ColumnName(int index)
    {
        var name = string.Empty;
        for (index++; index > 0; index = (index - 1) / 26) name = (char)('A' + (index - 1) % 26) + name;
        return name;
    }

    /// <summary>The banner, 40 pixels high, at the top-left corner of the sheet.</summary>
    private static string Drawing(ExportBranding logo)
    {
        long height = LogoHeightPixels * EmuPerPixel;
        var width = height * logo.LogoWidth / Math.Max(1, logo.LogoHeight);
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<xdr:wsDr xmlns:xdr=\"http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\">" +
            "<xdr:oneCellAnchor><xdr:from><xdr:col>0</xdr:col><xdr:colOff>38100</xdr:colOff><xdr:row>0</xdr:row><xdr:rowOff>38100</xdr:rowOff></xdr:from>" +
            $"<xdr:ext cx=\"{width}\" cy=\"{height}\"/>" +
            "<xdr:pic><xdr:nvPicPr><xdr:cNvPr id=\"2\" name=\"Company logo\" descr=\"App Innovation Technologies (P) Ltd\"/><xdr:cNvPicPr><a:picLocks noChangeAspect=\"1\"/></xdr:cNvPicPr></xdr:nvPicPr>" +
            "<xdr:blipFill><a:blip xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" r:embed=\"rId1\"/><a:stretch><a:fillRect/></a:stretch></xdr:blipFill>" +
            $"<xdr:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"{width}\" cy=\"{height}\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></xdr:spPr>" +
            "</xdr:pic><xdr:clientData/></xdr:oneCellAnchor></xdr:wsDr>";
    }

    private const string SheetRelations =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing\" Target=\"../drawings/drawing1.xml\"/></Relationships>";

    private const string DrawingRelations =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"../media/image1.png\"/></Relationships>";

    private static string ContentTypes(bool withLogo) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
        (withLogo ? "<Default Extension=\"png\" ContentType=\"image/png\"/><Override PartName=\"/xl/drawings/drawing1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawing+xml\"/>" : string.Empty) +
        "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
        "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
        "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>";

    private const string RootRelations =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>";

    private const string Workbook =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
        "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Export\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>";

    private const string WorkbookRelations =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
        "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>";

    // Style numbers above are positions in <cellXfs>. Colours are the AIT purple and its light tint.
    private const string Styles =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
        "<fonts count=\"4\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
        "<font><b/><sz val=\"15\"/><color rgb=\"FF5B2A86\"/><name val=\"Calibri\"/></font>" +
        "<font><sz val=\"10\"/><color rgb=\"FF757388\"/><name val=\"Calibri\"/></font>" +
        "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font></fonts>" +
        "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
        "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF5B2A86\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
        "<borders count=\"2\"><border><left/><right/><top/><bottom/><diagonal/></border>" +
        "<border><left/><right/><top/><bottom style=\"thin\"><color rgb=\"FFE4E1F0\"/></bottom><diagonal/></border></borders>" +
        "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
        "<cellXfs count=\"6\">" +
        "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
        "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
        "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
        "<xf numFmtId=\"0\" fontId=\"3\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\"><alignment vertical=\"center\"/></xf>" +
        "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment vertical=\"top\" wrapText=\"1\"/></xf>" +
        "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"top\"/></xf>" +
        "</cellXfs></styleSheet>";
}
