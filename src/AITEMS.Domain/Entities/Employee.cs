using System.Net.Mail;
using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Entities;

public class Employee : BaseEntity
{
    public const int CodeMaxLength = 12;
    public const int NameMaxLength = 48;
    public const int EmailMaxLength = 100;
    public const int PhoneLength = 10;
    public const int AddressMaxLength = 500;

    private Employee() { }

    public Employee(EmployeeDetails details) => Apply(details);

    public string EmployeeCode { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Address { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public DateOnly DateOfJoining { get; private set; }
    public Gender? Gender { get; private set; }
    public MaritalStatus? MaritalStatus { get; private set; }
    public Guid DepartmentId { get; private set; }
    public Department? Department { get; private set; }
    public Guid DesignationId { get; private set; }
    public Designation? Designation { get; private set; }
    public Guid? ManagerId { get; private set; }
    public Employee? Manager { get; private set; }
    public bool IsAdmin { get; private set; }
    public bool IsManager { get; private set; }
    public EmployeeStatus Status { get; private set; }

    /// <summary>Site-relative path of the profile photo, if one was uploaded.</summary>
    public string? PhotoPath { get; private set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
    public bool IsActive => Status == EmployeeStatus.Active && !IsDeleted;

    public void Update(EmployeeDetails details) => Apply(details);

    /// <summary>What an employee may change about themselves from the profile popup.</summary>
    public void UpdateContact(string? phone, string? address)
    {
        Phone = ValidatePhone(phone);
        Address = Guard.Optional(address, "Address", AddressMaxLength);
    }

    public void SetPhoto(string? photoPath) => PhotoPath = photoPath;

    private void Apply(EmployeeDetails d)
    {
        if (d.DepartmentId == Guid.Empty) throw new DomainException("Department is required.");
        if (d.DesignationId == Guid.Empty) throw new DomainException("Designation is required.");
        if (d.ManagerId == Id) throw new DomainException("An employee cannot be their own manager.");
        if (d.DateOfBirth is { } dob && dob >= d.DateOfJoining)
            throw new DomainException("Date of joining must be after the date of birth.");
        if (!Enum.IsDefined(d.Status)) throw new DomainException("Status is not valid.");

        EmployeeCode = Guard.Required(d.EmployeeCode, "Employee code", CodeMaxLength);
        FirstName = Guard.Required(d.FirstName, "First name", NameMaxLength);
        LastName = Guard.Required(d.LastName, "Last name", NameMaxLength);
        Email = ValidateEmail(d.Email);
        Phone = ValidatePhone(d.Phone);
        Address = Guard.Optional(d.Address, "Address", AddressMaxLength);
        DateOfBirth = d.DateOfBirth;
        DateOfJoining = d.DateOfJoining;
        Gender = d.Gender;
        MaritalStatus = d.MaritalStatus;
        DepartmentId = d.DepartmentId;
        DesignationId = d.DesignationId;
        ManagerId = d.ManagerId;
        IsAdmin = d.IsAdmin;
        IsManager = d.IsManager;
        Status = d.Status;
    }

    private static string ValidateEmail(string? email)
    {
        var value = Guard.Required(email, "Email", EmailMaxLength).ToLowerInvariant();
        if (!MailAddress.TryCreate(value, out var parsed) || parsed.Address != value)
            throw new DomainException("Email is not valid.");
        return value;
    }

    private static string? ValidatePhone(string? phone)
    {
        var value = phone?.Trim();
        if (string.IsNullOrEmpty(value)) return null;
        if (value.Length != PhoneLength || !value.All(char.IsAsciiDigit))
            throw new DomainException($"Phone number must be {PhoneLength} digits.");
        return value;
    }
}
