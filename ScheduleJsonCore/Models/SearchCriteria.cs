namespace ScheduleJsonCore.Models;

public sealed class SearchCriteria
{
    public string Teacher { get; set; } = "";
    public string? Day { get; set; }
    public string? Group { get; set; }
    public int? MinStudents { get; set; }

    public bool IsEmpty =>
        string.IsNullOrWhiteSpace(Teacher) && Day is null && Group is null && MinStudents is null;
}
