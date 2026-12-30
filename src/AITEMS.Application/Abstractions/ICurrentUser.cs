namespace AITEMS.Application.Abstractions;

/// <summary>The signed-in employee making the current request.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The employee id, or null when nobody is signed in (for example during seeding).</summary>
    Guid? EmployeeId { get; }

    bool IsAdmin { get; }
    bool IsManager { get; }
}
