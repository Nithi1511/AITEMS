using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using AITEMS.Web.Services.Export;

namespace AITEMS.Tests.Web;

public class TableExportTests
{
    private static readonly ExportTable Sample = new(
        "Leave approvals", "Status: All",
        [new("Employee", 1.5), new("Days", 0.6, AlignRight: true), new("Reason", 2)],
        [
            ["Meena Iyer", 2m, "Family function"],
            ["Karthik Raja", 0.5m, "=HYPERLINK(\"http://x\") <b>&"],
            ["Divya Nair", 1m, null],
        ]);

    private static XDocument SheetOf(byte[] workbook)
    {
        using var zip = new ZipArchive(new MemoryStream(workbook), ZipArchiveMode.Read);
        foreach (var entry in zip.Entries.Where(e => !e.FullName.EndsWith(".png"))) // every part must be well-formed XML, or Excel refuses the file
        {
            using var part = entry.Open();
            XDocument.Load(part);
        }
        using var sheet = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        return XDocument.Load(sheet);
    }

    [Fact]
    public void Excel_file_holds_the_title_the_headings_and_every_row()
    {
        var sheet = SheetOf(new ExcelTableExporter().Write(Sample));
        var text = string.Join("|", sheet.Descendants().Where(e => e.Name.LocalName == "t").Select(e => e.Value));

        Assert.Contains("Leave approvals|Status: All|Employee|Days|Reason|Meena Iyer|Family function", text);
        Assert.Contains("Divya Nair", text);
    }

    [Fact]
    public void Excel_keeps_numbers_as_numbers_and_never_writes_a_formula()
    {
        var sheet = SheetOf(new ExcelTableExporter().Write(Sample));

        var numbers = sheet.Descendants().Where(e => e.Name.LocalName == "v").Select(e => e.Value).ToList();
        Assert.Equal(["2", "0.5", "1"], numbers);
        Assert.DoesNotContain(sheet.Descendants(), e => e.Name.LocalName == "f"); // no formula cells at all
        Assert.Contains(sheet.Descendants().Where(e => e.Name.LocalName == "t"), e => e.Value == "=HYPERLINK(\"http://x\") <b>&");
    }

    [Fact]
    public void Pdf_file_is_a_pdf()
    {
        var pdf = new PdfTableExporter().Write(Sample);

        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        Assert.True(pdf.Length > 1000);
        // A4 on its side (842 x 595 points), so all the columns fit.
        Assert.Matches(@"/MediaBox\s*\[\s*0 0 841\.\d+ 595\.\d+\s*\]", Encoding.Latin1.GetString(pdf));
    }

    [Fact]
    public void An_empty_list_still_exports_in_both_formats()
    {
        var empty = Sample with { Rows = [] };

        SheetOf(new ExcelTableExporter().Write(empty));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(new PdfTableExporter().Write(empty), 0, 5));
    }

    // The smallest valid PNG: one transparent pixel.
    private static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    [Fact]
    public void With_a_logo_both_files_carry_the_company_banner()
    {
        var branding = new ExportBranding(TinyPng);
        Assert.Equal((1, 1), (branding.LogoWidth, branding.LogoHeight));

        var workbook = new ExcelTableExporter(branding).Write(Sample);
        SheetOf(workbook); // still well-formed
        using (var zip = new ZipArchive(new MemoryStream(workbook), ZipArchiveMode.Read))
        {
            Assert.NotNull(zip.GetEntry("xl/media/image1.png"));
            Assert.NotNull(zip.GetEntry("xl/drawings/drawing1.xml"));
        }

        var withLogo = new PdfTableExporter(branding).Write(Sample);
        Assert.Contains("/Subtype/Image", Encoding.Latin1.GetString(withLogo).Replace(" ", string.Empty));
    }

    [Fact]
    public void A_file_that_is_not_a_picture_is_ignored_as_a_logo()
    {
        Assert.Null(new ExportBranding(Encoding.ASCII.GetBytes("this is not a picture, just some text")).Logo);
        Assert.Null(new ExportBranding((byte[]?)null).Logo);
    }

    [Fact]
    public void Dates_keep_leave_that_touches_the_range_and_permissions_inside_it()
    {
        static AITEMS.Application.Leave.LeaveItem Leave(int from, int to) => new(Guid.NewGuid(), Guid.NewGuid(), "A", "E1", Guid.NewGuid(), "Casual",
            new DateOnly(2027, 1, from), AITEMS.Domain.Enums.DayPortion.FullDay, new DateOnly(2027, 1, to), AITEMS.Domain.Enums.DayPortion.FullDay, 1,
            null, AITEMS.Domain.Enums.RequestStatus.Pending, null, null, default, false);

        var leave = new[] { Leave(4, 5), Leave(9, 12), Leave(20, 20) };
        var found = leave.Between(new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 15)).ToList();

        Assert.Same(leave[1], Assert.Single(found)); // 9 to 12 reaches into 10 to 15
        Assert.Equal(2, leave.Between(new DateOnly(2027, 1, 6), null).Count());
        Assert.Equal(3, leave.Between(null, null).Count());
        Assert.Equal(" · 10 Jan 2027 to 15 Jan 2027", RequestExports.DatesText(new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 15)));
        Assert.Equal(string.Empty, RequestExports.DatesText(null, null));
    }

    [Fact]
    public void Search_keeps_only_the_matching_rows_whatever_the_letter_case()
    {
        var found = Sample.Search("  karthik ");

        Assert.Equal("Karthik Raja", Assert.Single(found.Rows)[0]);
        Assert.Contains("search: \"karthik\"", found.Subtitle);
        Assert.Same(Sample, Sample.Search(" "));
    }

    [Fact]
    public void The_format_is_found_by_name_and_an_unknown_one_is_not()
    {
        var exporters = new TableExporters([new ExcelTableExporter(), new PdfTableExporter()]);

        Assert.IsType<ExcelTableExporter>(exporters.Find("XLSX"));
        Assert.IsType<PdfTableExporter>(exporters.Find("pdf"));
        Assert.Null(exporters.Find("exe"));
    }
}
