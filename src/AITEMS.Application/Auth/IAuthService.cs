namespace AITEMS.Application.Auth;

public interface IAuthService
{
    /// <summary>Checks the credentials. Returns null when they are wrong or the employee is not active.</summary>
    Task<SignedInUser?> SignInAsync(string userName, string password, CancellationToken cancellationToken = default);

    /// <summary>The current sign-in details of an employee, or null if they may no longer use the app.</summary>
    Task<SignedInUser?> FindActiveUserAsync(Guid employeeId, CancellationToken cancellationToken = default);

    /// <summary>Changes the password of a signed-in employee after checking the current one.</summary>
    Task ChangePasswordAsync(Guid employeeId, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>Emails a one-time reset code if the user name exists. Never reveals whether it does.</summary>
    Task RequestPasswordResetAsync(string userName, CancellationToken cancellationToken = default);

    /// <summary>Sets a new password using the emailed code.</summary>
    Task ResetPasswordAsync(string userName, string code, string newPassword, CancellationToken cancellationToken = default);
}
