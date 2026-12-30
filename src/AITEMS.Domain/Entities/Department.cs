using AITEMS.Domain.Common;

namespace AITEMS.Domain.Entities;

public class Department : BaseEntity
{
    public const int NameMaxLength = 48;

    private Department() { }

    public Department(string name) => Rename(name);

    public string Name { get; private set; } = string.Empty;

    public void Rename(string name) => Name = Guard.Required(name, "Department name", NameMaxLength);
}
