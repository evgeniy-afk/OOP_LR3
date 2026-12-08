using ScheduleJsonCore.Services;

namespace ScheduleJsonCore.Models;

public sealed class Lesson
{
    public string Subject { get; set; } = "";
    public string Teacher { get; set; } = "";
    public string Faculty { get; set; } = "";
    public string Department { get; set; } = "";
    public string Group { get; set; } = "";
    public string Day { get; set; } = "";
    public string Time { get; set; } = "";
    public string Room { get; set; } = "";
    public string Type { get; set; } = "";
    public int Students { get; set; }
    public string Plan { get; set; } = "";

    public Lesson Clone() => (Lesson)MemberwiseClone();

    public void CopyFrom(Lesson other)
    {
        Subject = other.Subject;
        Teacher = other.Teacher;
        Faculty = other.Faculty;
        Department = other.Department;
        Group = other.Group;
        Day = other.Day;
        Time = other.Time;
        Room = other.Room;
        Type = other.Type;
        Students = other.Students;
        Plan = other.Plan;
    }

    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Subject)) return "Вкажіть дисципліну";
        if (string.IsNullOrWhiteSpace(Teacher)) return "Вкажіть викладача";
        if (!ScheduleRepository.Days.Contains(Day)) return "Виберіть день тижня";
        if (string.IsNullOrWhiteSpace(Group)) return "Вкажіть групу";
        if (Students < 0) return "Кількість студентів не може бути від'ємною";
        return null;
    }

    internal void Normalize()
    {
        Subject = (Subject ?? "").Trim();
        Teacher = (Teacher ?? "").Trim();
        Faculty = (Faculty ?? "").Trim();
        Department = (Department ?? "").Trim();
        Group = (Group ?? "").Trim();
        Day = (Day ?? "").Trim();
        Time = (Time ?? "").Trim();
        Room = (Room ?? "").Trim();
        Type = (Type ?? "").Trim();
        Plan = (Plan ?? "").Trim();
    }
}
