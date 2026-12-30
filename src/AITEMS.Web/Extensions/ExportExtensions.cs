using AITEMS.Application.Abstractions;
using AITEMS.Web.Services.Export;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Extensions;

public static class ExportExtensions
{
    /// <summary>
    /// Sends a list as a downloaded file in the asked format ("xlsx" or "pdf"), keeping only the rows that match
    /// the page's search text. An unknown format is "not found".
    /// </summary>
    public static IActionResult ExportFile(this Controller controller, string? format, string? search, ExportTable table, string fileName)
    {
        var services = controller.HttpContext.RequestServices;
        var exporter = services.GetRequiredService<TableExporters>().Find(format);
        if (exporter is null) return controller.NotFound();

        var now = services.GetRequiredService<IClock>().Now;
        var found = table.Search(search);
        var rows = found.Rows.Count == 1 ? "1 row" : $"{found.Rows.Count} rows";
        found = found with { Subtitle = $"{found.Subtitle} · {rows} · exported {now:dd MMM yyyy, hh:mm tt}" };

        return controller.File(exporter.Write(found), exporter.ContentType, $"{fileName}-{now:yyyy-MM-dd}.{exporter.Format}");
    }
}
