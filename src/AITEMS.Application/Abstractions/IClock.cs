namespace AITEMS.Application.Abstractions;

/// <summary>The current date and time in the company's time zone.</summary>
public interface IClock
{
    DateTime Now { get; }
    DateOnly Today { get; }
}
