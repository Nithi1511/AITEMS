namespace AITEMS.Infrastructure.Email;

public class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>SMTP server. When empty, messages are written to <see cref="PickupFolder"/> instead of being sent.</summary>
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "no-reply@aitems.local";
    public string FromName { get; set; } = "AIT Employee Management System";

    /// <summary>Folder (relative to the app) where unsent messages are saved during development.</summary>
    public string PickupFolder { get; set; } = "App_Data/outbox";
}
