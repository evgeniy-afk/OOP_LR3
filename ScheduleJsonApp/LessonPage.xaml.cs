using ScheduleJsonCore.Models;
using ScheduleJsonCore.Services;

namespace ScheduleJsonApp;

public partial class LessonPage : ContentPage
{
    private readonly Lesson _lesson;
    private readonly TaskCompletionSource<Lesson?> _result = new();

    public Task<Lesson?> Result => _result.Task;

    public LessonPage(Lesson lesson, string title)
    {
        InitializeComponent();
        _lesson = lesson;
        Title = title;
        TitleLabel.Text = title;

        DayPicker.ItemsSource = ScheduleRepository.Days.ToList();
        DayPicker.SelectedItem = ScheduleRepository.Days.Contains(lesson.Day) ? lesson.Day : null;

        SubjectEntry.Text = lesson.Subject;
        TeacherEntry.Text = lesson.Teacher;
        GroupEntry.Text = lesson.Group;
        TimeEntry.Text = lesson.Time;
        RoomEntry.Text = lesson.Room;
        TypeEntry.Text = lesson.Type;
        StudentsEntry.Text = lesson.Students.ToString();
        FacultyEntry.Text = lesson.Faculty;
        DepartmentEntry.Text = lesson.Department;
        PlanEntry.Text = lesson.Plan;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        string studentsText = (StudentsEntry.Text ?? "").Trim();
        int students = 0;
        if (studentsText.Length > 0 && !int.TryParse(studentsText, out students))
        {
            await DisplayAlert("Помилка", "Кількість студентів має бути цілим числом", "OK");
            return;
        }

        _lesson.Subject = SubjectEntry.Text ?? "";
        _lesson.Teacher = TeacherEntry.Text ?? "";
        _lesson.Group = GroupEntry.Text ?? "";
        _lesson.Day = DayPicker.SelectedItem as string ?? "";
        _lesson.Time = TimeEntry.Text ?? "";
        _lesson.Room = RoomEntry.Text ?? "";
        _lesson.Type = TypeEntry.Text ?? "";
        _lesson.Students = students;
        _lesson.Faculty = FacultyEntry.Text ?? "";
        _lesson.Department = DepartmentEntry.Text ?? "";
        _lesson.Plan = PlanEntry.Text ?? "";

        string? error = _lesson.Validate();
        if (error is not null)
        {
            await DisplayAlert("Помилка", error, "OK");
            return;
        }

        _result.TrySetResult(_lesson);
        await Navigation.PopModalAsync();
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        _result.TrySetResult(null);
        await Navigation.PopModalAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        _result.TrySetResult(null);
        return base.OnBackButtonPressed();
    }
}
