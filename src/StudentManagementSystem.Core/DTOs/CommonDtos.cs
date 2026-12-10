namespace StudentManagementSystem.Core.DTOs;

public class LookupItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Extra { get; set; } = string.Empty;

    public LookupItem()
    {
    }

    public LookupItem(int id, string name, string extra = "")
    {
        Id = id;
        Name = name;
        Extra = extra;
    }

    public override string ToString() => Name;
}

public class CurrentUserInfo
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? StudentDbId { get; set; }
}

public class ChartItem
{
    public string Label { get; set; } = string.Empty;
    public int Value { get; set; }
}
