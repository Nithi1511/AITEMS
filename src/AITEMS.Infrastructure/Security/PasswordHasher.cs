using AITEMS.Application.Abstractions;
using AITEMS.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace AITEMS.Infrastructure.Security;

/// <summary>Salted PBKDF2 password hashing, using the ASP.NET Core Identity implementation.</summary>
public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<UserAccount> _inner = new();

    public string Hash(string password) => _inner.HashPassword(null!, password);

    public bool Verify(string hash, string password) =>
        _inner.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
}
