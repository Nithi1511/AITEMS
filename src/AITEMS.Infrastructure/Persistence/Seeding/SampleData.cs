using AITEMS.Domain.Enums;

namespace AITEMS.Infrastructure.Persistence.Seeding;

/// <summary>What happens to a sample request after it is created.</summary>
public enum SampleOutcome
{
    /// <summary>Entered by the admin on the employee's behalf, so approved at once. Used for past dates.</summary>
    EnteredByAdmin,
    Pending,
    Approved,
    Declined,
    Cancelled
}

public sealed record SampleDepartment(string Name, params string[] Designations);

public sealed record SampleLeaveType(string Name, int DaysAllowed, LeavePeriod Period);

/// <param name="ManagerCode">Employee code of the manager, or null when the admins approve this person's requests.</param>
/// <param name="JoinedDaysAgo">Joining date, counted back from today so the data stays sensible whenever it is created.</param>
public sealed record SamplePerson(
    string Code, string FirstName, string LastName, string Department, string Designation,
    string? ManagerCode, bool IsManager, int JoinedDaysAgo, string Phone, Gender Gender, DateOnly DateOfBirth)
{
    public string Email => $"{FirstName}.{LastName}@aitems.local".ToLowerInvariant();
}

/// <param name="DayOffset">Start date as days from today (negative = past). Moved forward to the next working day.</param>
public sealed record SampleLeave(
    string EmployeeCode, string LeaveType, int DayOffset, int WorkingDays, string Reason,
    SampleOutcome Outcome = SampleOutcome.EnteredByAdmin, string? DeclineReason = null);

public sealed record SamplePermission(
    string EmployeeCode, int DayOffset, string From, string To, string Reason,
    SampleOutcome Outcome = SampleOutcome.EnteredByAdmin, string? DeclineReason = null);

/// <summary>
/// The sample company created when "Seed:SampleData:Enabled" is true. Plain data only: edit these lists to change
/// what is created. <see cref="SampleDataSeeder"/> turns them into records through the application's own rules.
/// </summary>
public static class SampleData
{
    private const string Casual = "Casual Leave", Sick = "Sick Leave", LossOfPay = "Loss of Pay";

    public static readonly SampleDepartment[] Departments =
    [
        new("Engineering", "Team Lead", "Senior Developer", "Developer", "QA Engineer"),
        new("Human Resources", "HR Manager", "HR Executive"),
        new("Sales", "Sales Manager", "Sales Executive"),
    ];

    public static readonly SampleLeaveType[] LeaveTypes =
    [
        new(Casual, 12, LeavePeriod.Yearly),
        new(Sick, 1, LeavePeriod.Monthly),
        new(LossOfPay, 0, LeavePeriod.Yearly), // 0 days = no limit
    ];

    /// <summary>Managers come first, so the people who report to them can be linked.</summary>
    public static readonly SamplePerson[] People =
    [
        new("EMP101", "Meena", "Iyer", "Engineering", "Team Lead", null, true, 940, "9840011101", Gender.Female, new(1988, 4, 12)),
        new("EMP102", "Suresh", "Kumar", "Sales", "Sales Manager", null, true, 690, "9840011102", Gender.Male, new(1985, 9, 23)),
        new("EMP103", "Karthik", "Raja", "Engineering", "Senior Developer", "EMP101", false, 500, "9840011103", Gender.Male, new(1993, 1, 30)),
        new("EMP104", "Divya", "Nair", "Engineering", "Developer", "EMP101", false, 360, "9840011104", Gender.Female, new(1997, 7, 8)),
        new("EMP105", "Arun", "Prakash", "Engineering", "QA Engineer", "EMP101", false, 270, "9840011105", Gender.Male, new(1996, 11, 15)),
        new("EMP106", "Priya", "Sharma", "Sales", "Sales Executive", "EMP102", false, 330, "9840011106", Gender.Female, new(1998, 3, 19)),
        new("EMP107", "Lakshmi", "Menon", "Human Resources", "HR Executive", null, false, 420, "9840011107", Gender.Female, new(1994, 6, 27)),
    ];

    public static readonly SampleLeave[] Leaves =
    [
        // Past leave, entered by the admin.
        new("EMP101", Casual, -230, 2, "Family function"),
        new("EMP101", Casual, -75, 1, "Personal work"),
        new("EMP102", Casual, -290, 2, "House shifting"),
        new("EMP102", Sick, -140, 1, "Fever"),
        new("EMP103", Casual, -320, 2, "Sister's wedding"),
        new("EMP103", Casual, -180, 3, "Vacation"),
        new("EMP103", Sick, -45, 1, "Dental appointment"),
        new("EMP104", Casual, -250, 2, "Temple festival at home town"),
        new("EMP104", Sick, -190, 1, "Migraine"),
        new("EMP104", Casual, -70, 2, "Festival travel"),
        new("EMP105", Casual, -125, 2, "Friend's wedding"),
        new("EMP105", LossOfPay, -20, 2, "Extended personal leave"),
        new("EMP106", Casual, -200, 2, "Family function"),
        new("EMP106", Sick, -85, 1, "Cold and fever"),
        new("EMP106", Casual, -1, 3, "Travel"),                 // on leave today
        new("EMP107", Casual, -110, 3, "Festival at home"),
        new("EMP107", Casual, 0, 1, "Bank and passport work"),  // on leave today

        // New requests from the employees, in every state.
        new("EMP103", Casual, 9, 2, "Travel to home town", SampleOutcome.Approved),
        new("EMP103", Casual, 37, 1, "Family function", SampleOutcome.Pending),
        new("EMP104", Casual, 6, 1, "Eye check-up", SampleOutcome.Approved),
        new("EMP104", Casual, 14, 2, "Festival at home", SampleOutcome.Pending),
        new("EMP105", Casual, 16, 2, "Brother's engagement", SampleOutcome.Declined, "Release week for the client project. Please pick another date."),
        new("EMP105", Casual, 30, 1, "Personal work", SampleOutcome.Cancelled),
        new("EMP106", Casual, 21, 2, "Cousin's wedding", SampleOutcome.Pending),
        new("EMP107", Casual, 17, 2, "House warming", SampleOutcome.Pending),
        new("EMP101", Casual, 19, 1, "School annual day", SampleOutcome.Pending),
    ];

    public static readonly SamplePermission[] Permissions =
    [
        new("EMP103", -160, "16:00", "18:00", "Parent-teacher meeting"),
        new("EMP103", -100, "10:00", "11:00", "Bank work"),
        new("EMP104", -210, "10:00", "11:30", "Doctor visit"),
        new("EMP104", -55, "17:00", "18:00", "Train to catch"),
        new("EMP105", -150, "10:00", "12:00", "Vehicle registration"),
        new("EMP106", -130, "15:00", "16:30", "Bank work"),
        new("EMP107", -80, "10:00", "10:45", "School admission"),
        new("EMP101", -15, "16:30", "18:00", "Clinic"),
        new("EMP102", -9, "10:00", "11:00", "RTO office"),

        new("EMP103", 3, "10:00", "11:00", "Passport office", SampleOutcome.Approved),
        new("EMP104", 4, "16:30", "18:00", "Evening flight", SampleOutcome.Pending),
        new("EMP105", 8, "10:00", "10:45", "Bank KYC", SampleOutcome.Declined, "Sprint demo is at that time."),
        new("EMP106", 3, "15:00", "16:00", "Dentist", SampleOutcome.Pending),
        new("EMP107", 7, "10:00", "11:30", "Gas connection", SampleOutcome.Pending),
    ];
}
