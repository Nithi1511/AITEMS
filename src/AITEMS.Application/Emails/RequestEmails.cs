using AITEMS.Application.Abstractions;

namespace AITEMS.Application.Emails;

/// <summary>Builds the email sent to approvers when an employee applies for leave or a permission.</summary>
public static class RequestEmails
{
    private const string Product = "AIT Employee Management System";
    private const string Brand = "App Innovation Technologies";
    private const string Company = "App Innovation Technologies (P) Ltd";

    /// <summary>Tells an employee that their request was approved or declined.</summary>
    /// <param name="summary">One sentence saying what was decided, the same as the bell notification.</param>
    public static EmailMessage Decision(string to, string firstName, string what, bool approved, string summary, string? declineReason, string? myRequestsUrl)
    {
        var outcome = approved ? "approved" : "declined";
        var card = new EmailCard(Product, Brand, Company)
            .Preview(summary)
            .Heading($"Hello {firstName},")
            .Paragraph($"Your {what} request was {outcome}.");

        if (approved || string.IsNullOrWhiteSpace(declineReason)) card.Details(("Request", summary));
        else card.Details(("Request", summary), ("Reason for declining", declineReason.Trim()));

        if (!string.IsNullOrEmpty(myRequestsUrl)) card.Button(what == "permission" ? "View my permissions" : "View my leave", myRequestsUrl);

        return new EmailMessage(
            to,
            $"{Product}: your {what} request was {outcome}",
            card.Note(approved ? "No further action is needed." : "If you have questions about this decision, please speak to your manager.").Render());
    }

    /// <param name="what">"leave" or "permission".</param>
    /// <param name="summary">One sentence saying who asked for what, the same as the bell notification.</param>
    public static EmailMessage NewRequest(string to, string firstName, string what, string employeeName, string summary, string? reason, string? approvalsUrl)
    {
        var card = new EmailCard(Product, Brand, Company)
            .Preview(summary)
            .Heading($"Hello {firstName},")
            .Paragraph($"A new {what} request is waiting for a decision.")
            .Details(("Request", summary), ("Reason", string.IsNullOrWhiteSpace(reason) ? "Not given" : reason.Trim()));

        if (!string.IsNullOrEmpty(approvalsUrl)) card.Button("Review request", approvalsUrl);

        return new EmailMessage(
            to,
            $"{Product}: new {what} request from {employeeName}",
            card.Note("You are receiving this because you can approve this employee's requests.").Render());
    }
}
