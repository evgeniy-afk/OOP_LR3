using ScheduleJsonCore.Models;
using ScheduleJsonCore.Services;

namespace ScheduleJsonApp;

public partial class MainPage : ContentPage
{
    private const string AnyValue = "(будь-яке)";
    private const string SampleFileName = "schedule.json";

    private readonly ScheduleRepository _repository = new();
    private SearchCriteria _criteria = new();

    public MainPage()
    {
        InitializeComponent();
        FillPickers();
        Refresh();
    }

    private void FillPickers()
    {
        var days = new List<string> { AnyValue };
        days.AddRange(ScheduleRepository.Days);
        DayPicker.ItemsSource = days;
        DayPicker.SelectedIndex = 0;

        var groups = new List<string> { AnyValue };
        groups.AddRange(_repository.Groups());
        GroupPicker.ItemsSource = groups;
        GroupPicker.SelectedIndex = 0;
    }

    private void Refresh()
    {
        var items = _repository.Search(_criteria);
        LessonsView.ItemsSource = null;
        LessonsView.ItemsSource = items;

        string file = _repository.FilePath is null ? "новий список" : Path.GetFileName(_repository.FilePath);
        string filter = _criteria.IsEmpty ? "" : $", знайдено: {items.Count}";
        string dirty = _repository.IsDirty ? " (є незбережені зміни)" : "";
        StatusLabel.Text = $"{file}: записів {_repository.Items.Count}{filter}{dirty}";
    }

    private async void OnOpenClicked(object? sender, EventArgs e)
    {
        if (!await ConfirmDiscardChanges()) return;
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Виберіть JSON-файл розкладу",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".json" } },
                    { DevicePlatform.MacCatalyst, new[] { "public.json" } },
                    { DevicePlatform.Android, new[] { "application/json" } },
                    { DevicePlatform.iOS, new[] { "public.json" } },
                }),
            });
            if (file is null) return;

            await using var stream = await file.OpenReadAsync();
            LoadFrom(stream, file.FullPath);
        }
        catch (InvalidDataException ex)
        {
            await ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            await ShowError($"Не вдалося відкрити файл: {ex.Message}");
        }
    }

    private async void OnOpenSampleClicked(object? sender, EventArgs e)
    {
        if (!await ConfirmDiscardChanges()) return;
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(SampleFileName);
            LoadFrom(stream, null);
        }
        catch (Exception ex)
        {
            await ShowError($"Не вдалося відкрити приклад: {ex.Message}");
        }
    }

    private void LoadFrom(Stream stream, string? path)
    {
        _repository.Load(stream, path);
        _criteria = new SearchCriteria();
        ResetSearchFields();
        FillPickers();
        Refresh();
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (_repository.FilePath is null)
        {
            OnSaveAsClicked(sender, e);
            return;
        }
        await SaveToAsync(_repository.FilePath);
    }

    private async void OnSaveAsClicked(object? sender, EventArgs e)
    {
        string? path = await PickSavePathAsync();
        if (path is not null) await SaveToAsync(path);
    }

    private async Task SaveToAsync(string path)
    {
        try
        {
            await using (var stream = File.Create(path))
                _repository.Save(stream);
            _repository.MarkSaved(path);
            Refresh();
        }
        catch (Exception ex)
        {
            await ShowError($"Не вдалося зберегти файл: {ex.Message}");
        }
    }

    private static async Task<string?> PickSavePathAsync()
    {
#if WINDOWS
        var picker = new Windows.Storage.Pickers.FileSavePicker
        {
            SuggestedFileName = "розклад",
            SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary,
        };
        picker.FileTypeChoices.Add("JSON-файл", new List<string> { ".json" });

        var window = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as MauiWinUIWindow;
        if (window is null) return null;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, window.WindowHandle);

        var file = await picker.PickSaveFileAsync();
        return file?.Path;
#else
        await Task.CompletedTask;
        return Path.Combine(FileSystem.AppDataDirectory, "розклад.json");
#endif
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        var form = new LessonPage(new Lesson(), "Нове заняття");
        await Navigation.PushModalAsync(form);
        var result = await form.Result;
        if (result is null) return;

        _repository.Add(result);
        FillPickersKeepSelection();
        Refresh();
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if (LessonsView.SelectedItem is not Lesson selected)
        {
            await ShowError("Виберіть заняття в таблиці");
            return;
        }

        var form = new LessonPage(selected.Clone(), "Редагування заняття");
        await Navigation.PushModalAsync(form);
        var result = await form.Result;
        if (result is null) return;

        _repository.Update(selected, result);
        FillPickersKeepSelection();
        Refresh();
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (LessonsView.SelectedItem is not Lesson selected)
        {
            await ShowError("Виберіть заняття в таблиці");
            return;
        }

        if (!await DisplayAlert("Видалення", $"Видалити заняття «{selected.Subject}» ({selected.Day}, {selected.Time})?", "Так", "Ні"))
            return;

        _repository.Remove(selected);
        FillPickersKeepSelection();
        Refresh();
    }

    private void FillPickersKeepSelection()
    {
        string? group = GroupPicker.SelectedItem as string;
        var groups = new List<string> { AnyValue };
        groups.AddRange(_repository.Groups());
        GroupPicker.ItemsSource = groups;
        GroupPicker.SelectedIndex = Math.Max(0, groups.IndexOf(group ?? AnyValue));
    }

    private async void OnSearchClicked(object? sender, EventArgs e)
    {
        int? min = null;
        string minText = (MinStudentsEntry.Text ?? "").Trim();
        if (minText.Length > 0)
        {
            if (!int.TryParse(minText, out int value) || value < 0)
            {
                await ShowError("«Студентів від» має бути невід'ємним цілим числом");
                return;
            }
            min = value;
        }

        _criteria = new SearchCriteria
        {
            Teacher = TeacherEntry.Text ?? "",
            Day = DayPicker.SelectedItem is string d && d != AnyValue ? d : null,
            Group = GroupPicker.SelectedItem is string g && g != AnyValue ? g : null,
            MinStudents = min,
        };
        Refresh();
    }

    private void OnResetClicked(object? sender, EventArgs e)
    {
        ResetSearchFields();
        _criteria = new SearchCriteria();
        Refresh();
    }

    private void ResetSearchFields()
    {
        TeacherEntry.Text = "";
        MinStudentsEntry.Text = "";
        DayPicker.SelectedIndex = 0;
        GroupPicker.SelectedIndex = 0;
    }

    private async void OnAboutClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new AboutPage());

    private async void OnExitClicked(object? sender, EventArgs e)
    {
        if (await DisplayAlert("Вихід", "Чи дійсно ви хочете завершити роботу з програмою?", "Так", "Ні")
            && await ConfirmDiscardChanges())
            Application.Current?.Quit();
    }

    private async Task<bool> ConfirmDiscardChanges() =>
        !_repository.IsDirty || await DisplayAlert("Незбережені зміни",
            "Список змінено, але не збережено. Продовжити без збереження?", "Так", "Ні");

    private Task ShowError(string message) => DisplayAlert("Помилка", message, "OK");
}
