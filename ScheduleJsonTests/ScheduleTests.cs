using System.Text;
using ScheduleJsonCore.Models;
using ScheduleJsonCore.Services;
using Xunit;

namespace ScheduleJsonTests;

public class ScheduleTests
{
    private static readonly string JsonPath = Path.Combine(AppContext.BaseDirectory, "Data", "schedule.json");

    private static ScheduleRepository LoadSample()
    {
        var repo = new ScheduleRepository();
        using var stream = File.OpenRead(JsonPath);
        repo.Load(stream, JsonPath);
        return repo;
    }

    private static Lesson NewLesson() => new()
    {
        Subject = "Бази даних",
        Teacher = "Сидоренко Ольга Іванівна",
        Group = "К-18",
        Day = "Середа",
        Time = "16:00",
        Students = 20,
    };

    [Fact]
    public void LoadsSampleFile()
    {
        var repo = LoadSample();
        Assert.Equal(11, repo.Items.Count);
        Assert.Equal("Об'єктно-орієнтоване програмування", repo.Items[0].Subject);
        Assert.False(repo.IsDirty);
    }

    [Fact]
    public void SaveAndLoadKeepsData()
    {
        var repo = LoadSample();
        repo.Add(NewLesson());

        using var ms = new MemoryStream();
        repo.Save(ms);
        string json = Encoding.UTF8.GetString(ms.ToArray());
        Assert.Contains("Сидоренко", json);

        ms.Position = 0;
        var loaded = new ScheduleRepository();
        loaded.Load(ms, null);
        Assert.Equal(12, loaded.Items.Count);
        Assert.Equal(20, loaded.Items[^1].Students);
    }

    [Fact]
    public void BadJsonGivesClearError()
    {
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes("{ це не json"));
        Assert.Throws<InvalidDataException>(() => new ScheduleRepository().Load(ms, null));
    }

    [Theory]
    [InlineData("коваленко", null, null, null, 2)]
    [InlineData("", "Понеділок", null, null, 2)]
    [InlineData("", null, "К-18", null, 5)]
    [InlineData("", null, null, 46, 4)]
    [InlineData("", null, "К-18", 40, 3)]
    [InlineData("Шевченко", "П'ятниця", "К-18", null, 1)]
    [InlineData("", "Неділя", null, null, 0)]
    [InlineData("", null, null, null, 11)]
    public void SearchByCriteria(string teacher, string? day, string? group, int? min, int expected)
    {
        var repo = LoadSample();
        var result = repo.Search(new SearchCriteria { Teacher = teacher, Day = day, Group = group, MinStudents = min });
        Assert.Equal(expected, result.Count);
    }

    [Fact]
    public void AddEditRemove()
    {
        var repo = LoadSample();
        var lesson = NewLesson();
        repo.Add(lesson);
        Assert.True(repo.IsDirty);
        Assert.Equal(12, repo.Items.Count);

        var changed = lesson.Clone();
        changed.Room = "101";
        repo.Update(lesson, changed);
        Assert.Equal("101", repo.Items[^1].Room);

        Assert.True(repo.Remove(lesson));
        Assert.Equal(11, repo.Items.Count);
    }

    [Fact]
    public void InvalidLessonIsRejected()
    {
        var repo = new ScheduleRepository();
        var lesson = NewLesson();
        lesson.Teacher = "";
        Assert.Throws<ArgumentException>(() => repo.Add(lesson));

        lesson = NewLesson();
        lesson.Day = "Неділя";
        Assert.Throws<ArgumentException>(() => repo.Add(lesson));
    }

    [Fact]
    public void GroupsAreDistinct()
    {
        var repo = LoadSample();
        Assert.Equal(new[] { "К-17", "К-18", "М-21" }, repo.Groups());
    }
}
