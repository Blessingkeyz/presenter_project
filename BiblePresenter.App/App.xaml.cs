using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using BiblePresenter.App.Services;
using BiblePresenter.App.ViewModels;
using BiblePresenter.App.Views;

namespace BiblePresenter.App;

public partial class App : System.Windows.Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // A crash mid-service is the worst case for a presentation app - better to log it and keep the
        // show running than to take the whole app down over one bad operation (a locked settings file,
        // a corrupted song, a disk-full save). See AppCrashLog for where this goes.
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // DispatcherUnhandledException only covers the UI thread. An exception on any other thread
        // (a background Task, a native callback) can't be kept non-fatal - .NET terminates the
        // process either way - but this at least leaves a log entry explaining why, instead of the
        // app just vanishing with no trace to go on.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                AppCrashLog.Record(ex);
        };

        var splash = new SplashWindow();
        splash.Show();

        var monitorService = new MonitorService();
        var songLibrary = new SongLibraryService(new SongImportService());
        var translationStore = new TranslationStore();
        var importService = new BibleImportService();

        // Scan the whole song library (titles + lyrics) now, off the UI thread, so the first time
        // someone searches - especially "By Lyrics" - it's instant instead of freezing the app for
        // however long a few thousand files take to read.
        await Task.Run(() => songLibrary.WarmUp());

        // First run: import every bundled Bible under Resources/Bibles (full Bibles, ~31,000 verses
        // each - parsing and re-saving them is the one piece of startup work big enough to notice, so
        // it's done here, off the UI thread, before MainViewModel exists). Every run after that just
        // reads the small cached JSON instead, which MainViewModel's own constructor already does fast
        // on the UI thread. If this fails for any reason, MainViewModel.TryImportBundledDefaultBible()
        // retries the same import synchronously as a fallback, so first run still gets a Bible either way.
        await Task.Run(() =>
        {
            var biblesDir = Path.Combine(AppContext.BaseDirectory, "Resources", "Bibles");
            if (!Directory.Exists(biblesDir))
                return;

            var existingNames = new HashSet<string>(translationStore.LoadAll().Select(t => t.Name), StringComparer.OrdinalIgnoreCase);
            foreach (var bundledPath in Directory.EnumerateFiles(biblesDir).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileNameWithoutExtension(bundledPath);
                if (existingNames.Contains(name))
                    continue;

                try
                {
                    var translation = importService.Import(bundledPath);
                    translationStore.Save(translation);
                    existingNames.Add(translation.Name);
                }
                catch (Exception ex) when (ex is BibleImportException or IOException or UnauthorizedAccessException)
                {
                }
            }
        });

        var viewModel = new MainViewModel(
            importService,
            translationStore,
            new MediaLibraryService(),
            new SearchIndexService(),
            monitorService,
            new SettingsStore(),
            new SetXmlStore(songLibrary),
            songLibrary);

        var mainWindow = new MainWindow(viewModel, monitorService);
        MainWindow = mainWindow;
        mainWindow.Show();

        splash.Close();
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppCrashLog.Record(e.Exception);
        System.Windows.MessageBox.Show(
            "Something went wrong, but Beacon Worship is staying open so the service isn't interrupted.\n\n" +
            $"What happened: {e.Exception.Message}\n\nDetails were saved to a log file if this keeps happening.",
            "Beacon Worship", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
