using System.Text.Encodings.Web;
using System.Text.Json;
using ScheduleJsonCore.Models;

namespace ScheduleJsonCore.Services;

public sealed class ScheduleRepository
{
    public static readonly IReadOnlyList<string> Days =
        new[] { "Понеділок", "Вівторок", "Середа", "Четвер", "П'ятниця", "Субота" };

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly List<Lesson> _items = new();

    public IReadOnlyList<Lesson> Items => _items;
    public string? FilePath { get; private set; }
    public bool IsDirty { get; private set; }

    public void Load(Stream stream, string? filePath)
    {
        List<Lesson>? lessons;
        try
        {
            lessons = JsonSerializer.Deserialize<List<Lesson>>(stream, Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Файл не є коректним JSON-розкладом: {ex.Message}");
        }

        _items.Clear();
        foreach (var lesson in lessons ?? new List<Lesson>())
        {
            if (lesson is null) continue;
            lesson.Normalize();
            _items.Add(lesson);
        }
        FilePath = filePath;
        IsDirty = false;
    }

    public void Save(Stream stream)
    {
        JsonSerializer.Serialize(stream, _items, Options);
    }

    public void MarkSaved(string filePath)
    {
        FilePath = filePath;
        IsDirty = false;
    }

    public void Clear()
    {
        _items.Clear();
        FilePath = null;
        IsDirty = false;
    }

    public void Add(Lesson lesson)
    {
        EnsureValid(lesson);
        _items.Add(lesson);
        IsDirty = true;
    }

    public void Update(Lesson original, Lesson changed)
    {
        if (!_items.Contains(original)) throw new ArgumentException("Заняття не знайдено у списку");
        EnsureValid(changed);
        original.CopyFrom(changed);
        IsDirty = true;
    }

    public bool Remove(Lesson lesson)
    {
        bool removed = _items.Remove(lesson);
        if (removed) IsDirty = true;
        return removed;
    }

    public IReadOnlyList<Lesson> Search(SearchCriteria criteria)
    {
        IEnumerable<Lesson> query = _items;

        if (!string.IsNullOrWhiteSpace(criteria.Teacher))
        {
            string part = criteria.Teacher.Trim();
            query = query.Where(l => l.Teacher.Contains(part, StringComparison.CurrentCultureIgnoreCase));
        }
        if (criteria.Day is not null)
            query = query.Where(l => l.Day == criteria.Day);
        if (criteria.Group is not null)
            query = query.Where(l => l.Group == criteria.Group);
        if (criteria.MinStudents is int min)
            query = query.Where(l => l.Students >= min);

        return query.OrderBy(l => DayIndex(l.Day)).ThenBy(l => l.Time).ToList();
    }

    public IReadOnlyList<string> Groups() =>
        _items.Select(l => l.Group).Where(g => g.Length > 0).Distinct().OrderBy(g => g).ToList();

    private static int DayIndex(string day)
    {
        int i = Days.ToList().IndexOf(day);
        return i < 0 ? int.MaxValue : i;
    }

    private static void EnsureValid(Lesson lesson)
    {
        lesson.Normalize();
        string? error = lesson.Validate();
        if (error is not null) throw new ArgumentException(error);
    }
}
