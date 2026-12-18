using System.Windows;

namespace LinkPeek.App;

/// <summary>
/// Application entry point for LinkPeek.
/// </summary>
public partial class App : Application
{
    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        string? initialUrl = e.Args.Length > 0 ? e.Args[0] : null;
        MainWindow window = new(initialUrl);
        MainWindow = window;
        window.Show();
    }
}
