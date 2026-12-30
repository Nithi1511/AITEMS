using AITEMS.Application.Emails;

namespace AITEMS.Tests.Application;

public class EmailTemplateTests
{
    [Fact]
    public void Welcome_email_carries_the_sign_in_details_and_link()
    {
        var email = PasswordEmails.Welcome("meena@example.com", "Meena", "meena@example.com", "Tmp#9kQ2xLp7", "https://ems.example.com/Account/Login");

        Assert.Equal("meena@example.com", email.To);
        Assert.Contains("Welcome, Meena!", email.HtmlBody);
        Assert.Contains("Tmp#9kQ2xLp7", email.HtmlBody);
        Assert.Contains("href=\"https://ems.example.com/Account/Login\"", email.HtmlBody);
    }

    [Fact]
    public void Reset_email_carries_the_code_and_how_long_it_lasts()
    {
        var email = PasswordEmails.ResetCode("meena@example.com", "Meena", "482915", 15);

        Assert.Contains("482915", email.HtmlBody);
        Assert.Contains("15 minutes", email.HtmlBody);
    }

    [Fact]
    public void Text_typed_by_people_cannot_inject_markup_into_an_email()
    {
        var email = PasswordEmails.Welcome("x@example.com", "<script>alert(1)</script>", "a\"b@example.com", "p<w>&d", "https://ems.example.com/?a=1&b=2");

        Assert.DoesNotContain("<script>", email.HtmlBody);
        Assert.Contains("&lt;script&gt;", email.HtmlBody);
        Assert.Contains("p&lt;w&gt;&amp;d", email.HtmlBody);
        Assert.Contains("href=\"https://ems.example.com/?a=1&amp;b=2\"", email.HtmlBody);
    }

    [Fact]
    public void Emails_use_only_inline_styles_so_mail_programs_show_them_properly()
    {
        var html = PasswordEmails.ResetCode("x@example.com", "Meena", "482915", 15).HtmlBody;

        Assert.DoesNotContain("<style", html);
        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("<img", html);
        Assert.Contains("bgcolor=\"#5b2a86\"", html); // plain colour behind the gradient header
    }
}
