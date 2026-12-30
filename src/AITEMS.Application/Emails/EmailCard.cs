using System.Net;
using System.Text;

namespace AITEMS.Application.Emails;

/// <summary>
/// The one look every email shares: a white card with the AIT gradient header on a soft lavender background.
/// Built from tables and inline styles only, because mail programs ignore style sheets, scripts and most modern CSS.
/// Colours have a plain fallback wherever a gradient is used, for mail programs that do not draw gradients.
/// </summary>
/// <param name="product">The product name shown as the header title.</param>
/// <param name="brand">The short company name shown in the pill above the title.</param>
/// <param name="company">The full legal company name shown in the copyright line.</param>
public sealed class EmailCard(string product, string brand, string company)
{
    // The AIT palette (same values as the app's style sheet).
    private const string Magenta = "#c2187a", Purple = "#5b2a86", Indigo = "#4d4877", IndigoDeep = "#241f47";
    private const string Ink = "#2b2840", Muted = "#757388", Line = "#e4e1f0", Mist = "#f6f5fb", Page = "#efedf7";
    private const string Font = "'Segoe UI',Roboto,Helvetica,Arial,sans-serif";
    private const string Mono = "Consolas,'Courier New',monospace";
    private const string Gradient = $"linear-gradient(120deg,{Magenta} 0%,{Purple} 55%,{Indigo} 100%)";
    private const string Gloss = "linear-gradient(180deg,rgba(255,255,255,.28) 0%,rgba(255,255,255,0) 58%)";

    private readonly StringBuilder _content = new();
    private string _preview = string.Empty;

    private static string Text(string value) => WebUtility.HtmlEncode(value);

    /// <summary>The short line mail programs show next to the subject in the inbox list.</summary>
    public EmailCard Preview(string text)
    {
        _preview = text;
        return this;
    }

    public EmailCard Heading(string text)
    {
        _content.Append($"<h1 style=\"margin:0 0 14px;font-family:{Font};font-size:22px;line-height:1.3;font-weight:700;color:{IndigoDeep}\">{Text(text)}</h1>");
        return this;
    }

    public EmailCard Paragraph(string text)
    {
        _content.Append($"<p style=\"margin:0 0 16px;font-family:{Font};font-size:15px;line-height:1.6;color:{Ink}\">{Text(text)}</p>");
        return this;
    }

    /// <summary>A soft panel of label and value pairs, such as a user name and password.</summary>
    public EmailCard Details(params (string Label, string Value)[] rows)
    {
        _content.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:4px 0 22px;background:{Mist};border:1px solid {Line};border-radius:14px\">");
        for (var i = 0; i < rows.Length; i++)
        {
            var divider = i == 0 ? string.Empty : $"border-top:1px solid {Line};";
            _content.Append(
                $"<tr><td style=\"padding:14px 18px;{divider}\">" +
                $"<div style=\"font-family:{Font};font-size:11px;letter-spacing:1.2px;text-transform:uppercase;font-weight:600;color:{Muted}\">{Text(rows[i].Label)}</div>" +
                $"<div style=\"margin-top:4px;font-family:{Mono};font-size:17px;font-weight:700;color:{IndigoDeep};word-break:break-all\">{Text(rows[i].Value)}</div>" +
                "</td></tr>");
        }
        _content.Append("</table>");
        return this;
    }

    /// <summary>A one-time code in large spaced digits.</summary>
    public EmailCard Code(string code, string caption)
    {
        _content.Append(
            $"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:4px 0 22px\"><tr>" +
            $"<td align=\"center\" style=\"padding:22px 16px;background:{Mist};border:1px solid {Line};border-radius:14px\">" +
            $"<div style=\"font-family:{Mono};font-size:34px;line-height:1.2;font-weight:700;letter-spacing:10px;color:{Purple};padding-left:10px\">{Text(code)}</div>" +
            $"<div style=\"margin-top:8px;font-family:{Font};font-size:12px;color:{Muted}\">{Text(caption)}</div>" +
            "</td></tr></table>");
        return this;
    }

    /// <summary>The main action, as a gradient button with the plain link underneath in case the button is not drawn.</summary>
    public EmailCard Button(string label, string url)
    {
        var link = Text(url);
        _content.Append(
            "<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:2px 0 14px\"><tr>" +
            $"<td align=\"center\" bgcolor=\"{Purple}\" style=\"border-radius:12px;background:{Purple};background-image:{Gloss},{Gradient}\">" +
            $"<a href=\"{link}\" style=\"display:inline-block;padding:13px 30px;font-family:{Font};font-size:15px;font-weight:700;letter-spacing:.4px;color:#ffffff;text-decoration:none;border-radius:12px\">{Text(label)}</a>" +
            "</td></tr></table>" +
            $"<p style=\"margin:0 0 18px;font-family:{Font};font-size:12px;line-height:1.5;color:{Muted}\">Or open this address: <a href=\"{link}\" style=\"color:{Purple};word-break:break-all\">{link}</a></p>");
        return this;
    }

    /// <summary>Small print under the main content, such as what to do if the email was not expected.</summary>
    public EmailCard Note(string text)
    {
        _content.Append(
            $"<p style=\"margin:6px 0 0;padding-top:16px;border-top:1px solid {Line};font-family:{Font};font-size:13px;line-height:1.55;color:{Muted}\">{Text(text)}</p>");
        return this;
    }

    public string Render() =>
        "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
        $"<title>{Text(product)}</title></head>" +
        $"<body style=\"margin:0;padding:0;background:{Page}\">" +
        $"<div style=\"display:none;max-height:0;overflow:hidden;opacity:0;color:{Page}\">{Text(_preview)}</div>" +
        $"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" bgcolor=\"{Page}\" style=\"background:{Page}\"><tr><td align=\"center\" style=\"padding:32px 14px\">" +
        $"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:560px;background:#ffffff;border:1px solid {Line};border-radius:20px;overflow:hidden;box-shadow:0 18px 40px rgba(36,31,71,.14)\">" +
        Header() +
        $"<tr><td style=\"padding:30px 32px 28px\">{_content}</td></tr>" +
        Footer() +
        "</table>" +
        $"<p style=\"margin:16px 0 0;font-family:{Font};font-size:11px;color:{Muted}\">&copy; {Text(company)}</p>" +
        "</td></tr></table></body></html>";

    private string Header() =>
        $"<tr><td bgcolor=\"{Purple}\" style=\"padding:30px 32px 26px;background:{Purple};background-image:{Gloss},{Gradient}\">" +
        $"<div style=\"display:inline-block;padding:5px 12px;border:1px solid rgba(255,255,255,.45);border-radius:999px;font-family:{Font};font-size:10px;letter-spacing:2px;text-transform:uppercase;font-weight:600;color:#ffffff\">{Text(brand)}</div>" +
        $"<div style=\"margin-top:14px;font-family:{Font};font-size:24px;line-height:1.25;font-weight:300;color:#ffffff\">{Text(product)}</div>" +
        "</td></tr>";

    private string Footer() =>
        $"<tr><td style=\"padding:16px 32px 20px;background:{Mist};border-top:1px solid {Line}\">" +
        $"<p style=\"margin:0;font-family:{Font};font-size:12px;line-height:1.5;color:{Muted}\">This is an automatic message from the {Text(product)}. Please do not reply to it.</p>" +
        "</td></tr>";
}
