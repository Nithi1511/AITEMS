using AITEMS.Application.Abstractions;
using AITEMS.Application.Emails;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AITEMS.Application.Auth;

public class AuthService(
    IAppDbContext db,
    IPasswordHasher hasher,
    IClock clock,
    ISecretGenerator secrets,
    IEmailSender emailSender,
    IOptions<PasswordResetOptions> resetOptions) : IAuthService
{
    private const string InvalidCodeMessage = "The reset code is wrong or has expired. Request a new code and try again.";

    public async Task<SignedInUser?> SignInAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        var account = await FindAccountAsync(userName, cancellationToken);
        if (account is null || !IsActive(account) || !hasher.Verify(account.PasswordHash, password)) return null;

        account.RecordLogin(clock.Now);
        await db.SaveChangesAsync(cancellationToken);
        return ToSignedInUser(account);
    }

    public async Task<SignedInUser?> FindActiveUserAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var account = await db.UserAccounts.AsNoTracking().Include(a => a.Employee)
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId, cancellationToken);
        return account is not null && IsActive(account) ? ToSignedInUser(account) : null;
    }

    public async Task ChangePasswordAsync(Guid employeeId, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var account = await db.UserAccounts.Include(a => a.PasswordHistory)
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId, cancellationToken)
            ?? throw new DomainException("Your account was not found.");

        if (!hasher.Verify(account.PasswordHash, currentPassword))
            throw new DomainException("The current password is not correct.");

        SetNewPassword(account, newPassword);
        await db.SaveChangesAsync(cancellationToken);
    }

    public const string UnknownUserMessage = "This user name is not registered in the application. Check it and try again, or contact your administrator.";

    public async Task RequestPasswordResetAsync(string userName, CancellationToken cancellationToken = default)
    {
        var account = await FindAccountAsync(userName, cancellationToken);
        // Only people who can sign in to this application get a code; anyone else is told so and nothing is sent.
        if (account is null || !IsActive(account)) throw new DomainException(UnknownUserMessage);

        var options = resetOptions.Value;
        var code = secrets.NumericCode(options.CodeLength);
        await ExpireOpenCodesAsync(account.Id, cancellationToken);
        db.PasswordResetCodes.Add(new PasswordResetCode(account.Id, hasher.Hash(code), clock.Now.AddMinutes(options.CodeLifetimeMinutes)));
        await db.SaveChangesAsync(cancellationToken);

        await emailSender.SendAsync(
            PasswordEmails.ResetCode(account.Employee!.Email, account.Employee.FirstName, code, options.CodeLifetimeMinutes),
            cancellationToken);
    }

    public async Task ResetPasswordAsync(string userName, string code, string newPassword, CancellationToken cancellationToken = default)
    {
        var account = await FindAccountAsync(userName, cancellationToken, includeHistory: true);
        if (account is null || !IsActive(account)) throw new DomainException(InvalidCodeMessage);

        var now = clock.Now;
        var resetCode = await db.PasswordResetCodes
            .Where(c => c.UserAccountId == account.Id && c.UsedAt == null)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (resetCode is null || !resetCode.IsUsable(now)) throw new DomainException(InvalidCodeMessage);

        if (!hasher.Verify(resetCode.CodeHash, code.Trim()))
        {
            resetCode.RecordFailedAttempt();
            await db.SaveChangesAsync(cancellationToken);
            throw new DomainException(InvalidCodeMessage);
        }

        SetNewPassword(account, newPassword);
        resetCode.MarkUsed(now);
        await db.SaveChangesAsync(cancellationToken);
    }

    private void SetNewPassword(UserAccount account, string newPassword)
    {
        PasswordPolicy.Ensure(newPassword);
        if (account.RecentPasswordHashes().Any(old => hasher.Verify(old, newPassword)))
            throw new DomainException($"The new password must be different from your last {UserAccount.PasswordHistoryDepth} passwords.");
        account.SetPasswordHash(hasher.Hash(newPassword));
    }

    private async Task ExpireOpenCodesAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var open = await db.PasswordResetCodes.Where(c => c.UserAccountId == accountId && c.UsedAt == null).ToListAsync(cancellationToken);
        foreach (var code in open) code.MarkUsed(clock.Now);
    }

    private Task<UserAccount?> FindAccountAsync(string? userName, CancellationToken cancellationToken, bool includeHistory = false)
    {
        var normalised = (userName ?? string.Empty).Trim().ToLowerInvariant();
        IQueryable<UserAccount> query = db.UserAccounts.Include(a => a.Employee);
        if (includeHistory) query = query.Include(a => a.PasswordHistory);
        return query.FirstOrDefaultAsync(a => a.UserName == normalised, cancellationToken);
    }

    private static bool IsActive(UserAccount account) => account.Employee is { Status: EmployeeStatus.Active, IsDeleted: false };

    private static SignedInUser ToSignedInUser(UserAccount account)
    {
        var employee = account.Employee!;
        return new SignedInUser(employee.Id, account.UserName, employee.FullName, employee.IsAdmin, employee.IsManager, employee.PhotoPath);
    }
}
