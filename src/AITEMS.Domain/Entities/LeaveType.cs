using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Entities;

public class LeaveType : BaseEntity
{
    public const int NameMaxLength = 48;

    private LeaveType() { }

    public LeaveType(string name, int daysAllowed, LeavePeriod period) => Update(name, daysAllowed, period);

    public string Name { get; private set; } = string.Empty;

    /// <summary>Days granted per <see cref="Period"/> (per year, or per month).</summary>
    public int DaysAllowed { get; private set; }

    public LeavePeriod Period { get; private set; }

    public void Update(string name, int daysAllowed, LeavePeriod period)
    {
        if (daysAllowed is < 0 or > 366) throw new DomainException("Number of days must be between 0 and 366.");
        if (!Enum.IsDefined(period)) throw new DomainException("Effective period is not valid.");
        Name = Guard.Required(name, "Leave type name", NameMaxLength);
        DaysAllowed = daysAllowed;
        Period = period;
    }
}
