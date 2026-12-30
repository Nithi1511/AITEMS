namespace AITEMS.Domain.Common;

internal static class Guard
{
    public static string Required(string? value, string name, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed)) throw new DomainException($"{name} is required.");
        if (trimmed.Length > maxLength) throw new DomainException($"{name} must be at most {maxLength} characters.");
        return trimmed;
    }

    public static string? Optional(string? value, string name, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;
        if (trimmed.Length > maxLength) throw new DomainException($"{name} must be at most {maxLength} characters.");
        return trimmed;
    }
}
