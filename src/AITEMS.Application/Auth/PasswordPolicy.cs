using AITEMS.Domain.Common;

namespace AITEMS.Application.Auth;

/// <summary>What a password must look like. One place, used by the server checks and shown on the forms.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 64;
    public const string SpecialCharacters = "!@#$%^&*()-_=+[]{};:,.?/";

    public const string Description =
        "8 to 64 characters, with at least one upper-case letter, one lower-case letter, one number and one special character.";

    public static bool IsSatisfiedBy(string? password) =>
        password is { Length: >= MinLength and <= MaxLength }
        && password.Any(char.IsAsciiLetterUpper)
        && password.Any(char.IsAsciiLetterLower)
        && password.Any(char.IsAsciiDigit)
        && password.Any(SpecialCharacters.Contains);

    public static void Ensure(string? password)
    {
        if (!IsSatisfiedBy(password)) throw new DomainException($"The password must be {Description}");
    }
}
