namespace StudentManagementSystem.Core.Entities;

public class Faculty
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Department> Departments { get; set; } = new List<Department>();
}
