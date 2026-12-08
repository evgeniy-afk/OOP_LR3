namespace ScheduleJsonApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell()) { Title = "Розклад (JSON) — Бражняк Є., К-18" };
        }
    }
}