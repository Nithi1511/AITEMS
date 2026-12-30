using AITEMS.Domain.Common;

namespace AITEMS.Domain.Entities;

public class Designation : BaseEntity
{
    public const int NameMaxLength = 48;

    private Designation() { }

    public Designation(string name, Guid departmentId) => Update(name, departmentId);

    public string Name { get; private set; } = string.Empty;
    public Guid DepartmentId { get; private set; }
    public Department? Department { get; private set; }

    public void Update(string name, Guid departmentId)
    {
        if (departmentId == Guid.Empty) throw new DomainException("Department is required.");
        Name = Guard.Required(name, "Designation name", NameMaxLength);
        DepartmentId = departmentId;
    }
}
