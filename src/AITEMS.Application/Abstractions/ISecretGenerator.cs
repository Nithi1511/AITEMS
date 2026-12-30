namespace AITEMS.Application.Abstractions;

/// <summary>Cryptographically random secrets.</summary>
public interface ISecretGenerator
{
    /// <summary>A numeric one-time code of the given length, such as "048213".</summary>
    string NumericCode(int digits);

    /// <summary>A random password that satisfies <c>PasswordPolicy</c>.</summary>
    string Password();
}
