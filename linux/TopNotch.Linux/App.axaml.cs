using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch
{
    public class App : Application
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            Dispatcher.UIThread.UnhandledException += (_, e) => { Log.Error("UI", e.Exception); e.Handled = true; };
            Directory.CreateDirectory(Path.GetDirectoryName(Paths.Settings));
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) desktop.MainWindow = new NotchWindow(new AppServices(Settings.Load(Paths.Settings)));
            base.OnFrameworkInitializationCompleted();
        }
    }
}
