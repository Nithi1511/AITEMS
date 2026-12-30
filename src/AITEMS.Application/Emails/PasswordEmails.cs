using AITEMS.Application.Abstractions;

namespace AITEMS.Application.Emails;

/// <summary>Builds the two password emails the system sends. Their look comes from <see cref="EmailCard"/>.</summary>
public static class PasswordEmails
{
    private const string Product = "AIT Employee Management System";
    private const string Brand = "App Innovation Technologies";
    private const string Company = "App Innovation Technologies (P) Ltd";

    public static EmailMessage ResetCode(string to, string firstName, string code, int validMinutes) => new(
        to,
        $"{Product}: your password reset code",
        new EmailCard(Product, Brand, Company)
            .Preview($"Your password reset code is valid for {validMinutes} minutes.")
            .Heading($"Hello {firstName},")
            .Paragraph("Use this code to reset your password.")
            .Code(code, $"Valid for {validMinutes} minutes and can be used once")
            .Paragraph("Enter it on the Reset password page together with your new password.")
            .Note("If you did not ask for this, you can ignore this email; your password has not changed.")
            .Render());

    public static EmailMessage Welcome(string to, string firstName, string userName, string temporaryPassword, string signInUrl) => new(
        to,
        $"Welcome to the {Product}",
        new EmailCard(Product, Brand, Company)
            .Preview("Your account is ready. Here are your sign-in details.")
            .Heading($"Welcome, {firstName}!")
            .Paragraph("An account has been created for you. Use these details to sign in for the first time.")
            .Details(("User name", userName), ("Temporary password", temporaryPassword))
            .Button("Sign in", signInUrl)
            .Note("For your safety, change this temporary password after you sign in: open the menu under your name and choose Change password.")
            .Render());
}
