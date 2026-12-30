using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace AITEMS.Web.Services.Export;

/// <summary>Writes a landscape A4 PDF with the list as a table in the AIT colours (PDFsharp/MigraDoc, MIT licence).</summary>
public sealed class PdfTableExporter(ExportBranding? branding = null) : ITableExporter
{
    private static readonly Color Purple = new(0x5b, 0x2a, 0x86), Ink = new(0x2b, 0x28, 0x40), Muted = new(0x75, 0x73, 0x88),
        Line = new(0xe4, 0xe1, 0xf0), Mist = new(0xf6, 0xf5, 0xfb);
    private const string FontName = "Arial";
    private const double PageWidthCm = 29.7, MarginCm = 1.5;

    static PdfTableExporter()
    {
        // On Windows the fonts installed with Windows are used. On another system this setting does nothing
        // and a font resolver has to be registered instead (see the README, "Deploying").
        if (OperatingSystem.IsWindows() && GlobalFontSettings.FontResolver is null) GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public string Format => "pdf";
    public string ContentType => "application/pdf";

    public byte[] Write(ExportTable table)
    {
        var document = new Document();
        document.Info.Title = table.Title;
        document.Styles[StyleNames.Normal]!.Font = new Font(FontName, 9) { Color = Ink };

        var section = document.AddSection();
        section.PageSetup = document.DefaultPageSetup.Clone();
        // A4 on its side. The size is given outright: asking for "landscape" alone leaves the page upright.
        section.PageSetup.PageWidth = Unit.FromCentimeter(PageWidthCm);
        section.PageSetup.PageHeight = Unit.FromCentimeter(21.0);
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(MarginCm);
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.6);

        if (branding?.Logo is { } logo)
        {
            // The company banner: the logo with the company name beside it.
            var banner = section.AddParagraph();
            banner.Format.SpaceAfter = Unit.FromPoint(8);
            var image = banner.AddImage("base64:" + Convert.ToBase64String(logo));
            image.LockAspectRatio = true;
            image.Height = Unit.FromCentimeter(1.1);
        }

        var title = section.AddParagraph(table.Title);
        title.Format.Font = new Font(FontName, 16) { Bold = true, Color = Purple };
        var subtitle = section.AddParagraph(table.Subtitle);
        subtitle.Format.Font = new Font(FontName, 9) { Color = Muted };
        subtitle.Format.SpaceAfter = Unit.FromPoint(10);

        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font = new Font(FontName, 8) { Color = Muted };
        footer.Format.Alignment = ParagraphAlignment.Right;
        footer.AddText("App Innovation Technologies (P) Ltd · page ");
        footer.AddPageField();
        footer.AddText(" of ");
        footer.AddNumPagesField();

        if (table.Rows.Count == 0)
        {
            section.AddParagraph("There is nothing to show for this selection.").Format.Font.Color = Muted;
        }
        else
        {
            AddTable(section, table);
        }

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var buffer = new MemoryStream();
        renderer.PdfDocument.Save(buffer, closeStream: false);
        return buffer.ToArray();
    }

    private static void AddTable(Section section, ExportTable source)
    {
        // The columns share the width the margins leave.
        var usable = PageWidthCm - 2 * MarginCm;
        var totalWidth = source.Columns.Sum(c => c.Width);

        var table = section.AddTable();
        table.Borders.Visible = false;
        table.TopPadding = table.BottomPadding = Unit.FromPoint(4);
        table.LeftPadding = table.RightPadding = Unit.FromPoint(5);

        foreach (var column in source.Columns)
        {
            var added = table.AddColumn(Unit.FromCentimeter(usable * column.Width / totalWidth));
            added.Format.Alignment = column.AlignRight ? ParagraphAlignment.Right : ParagraphAlignment.Left;
        }

        var header = table.AddRow();
        header.HeadingFormat = true; // repeated at the top of every page
        header.Shading.Color = Purple;
        header.Format.Font = new Font(FontName, 9) { Bold = true, Color = Colors.White };
        header.VerticalAlignment = VerticalAlignment.Center;
        for (var c = 0; c < source.Columns.Count; c++) header.Cells[c].AddParagraph(source.Columns[c].Header);

        for (var r = 0; r < source.Rows.Count; r++)
        {
            var row = table.AddRow();
            if (r % 2 == 1) row.Shading.Color = Mist;
            row.Borders.Bottom = new Border { Width = Unit.FromPoint(0.5), Color = Line };
            for (var c = 0; c < source.Columns.Count; c++)
                row.Cells[c].AddParagraph(c < source.Rows[r].Length ? ExportTable.CellText(source.Rows[r][c]) : string.Empty);
        }
    }
}
