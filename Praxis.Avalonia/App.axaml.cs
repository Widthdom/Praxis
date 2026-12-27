using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Praxis.Avalonia.Services;
using Praxis.Avalonia.ViewModels;
using Praxis.Avalonia.Views;
using Praxis.Core.Models;
using Praxis.Data.Repositories;

namespace Praxis.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        MacDockIconService.ApplyIfNeeded();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = CreateMainWindowViewModel();

            // Restore the theme before the window exists, so it never appears in the wrong theme.
            // Task.Run keeps the awaits off the UI thread, which is blocked here.
            Task.Run(viewModel.LoadThemeAsync).GetAwaiter().GetResult();
            RequestedThemeVariant = ToThemeVariant(viewModel.SelectedTheme);
            viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainWindowViewModel.SelectedTheme))
                {
                    RequestedThemeVariant = ToThemeVariant(viewModel.SelectedTheme);
                }
            };

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel,
            };
            Dispatcher.UIThread.Post(async () => await viewModel.InitializeAsync());
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static ThemeVariant ToThemeVariant(ThemeMode mode)
        => mode switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };

    private static MainWindowViewModel CreateMainWindowViewModel()
    {
        var syncNotifier = new FileStateSyncNotifier();
        var model = new MainModel(
            new DesktopLauncherExecutionService(),
            new SqliteLauncherButtonRepository(),
            syncNotifier);
        return new MainWindowViewModel(model, syncNotifier);
    }
}
