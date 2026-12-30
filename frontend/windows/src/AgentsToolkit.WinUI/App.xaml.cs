using AgentsToolkit.Client;
using AgentsToolkit.Core.Logging;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Common.Shell;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Platform.Shell;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Serilog.Extensions.Logging;

namespace AgentsToolkit.WinUI;

/// <summary>
///     The tray app: logs to the app's rolling files, connects to the backend (its own process, started beside the CLI
///     when it is not running) and runs the <see cref="TrayController" />. No window opens until the tray icon is
///     clicked.
/// </summary>
public partial class App : Application
{
    /// <summary>How long the tray's exit waits for the backend to confirm its own.</summary>
    public static readonly TimeSpan ShutdownWait = TimeSpan.FromSeconds(1);

    private readonly ILoggerFactory _loggers;
    private readonly ILogger _logger;
    private TrayController? _controller;

    public App()
    {
        InitializeComponent();
        var serilog = AppLogging.Create(AppPaths.Default().LogDir, "app");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => serilog.Dispose();
        _loggers = new SerilogLoggerFactory(serilog);
        _logger = _loggers.CreateLogger<App>();
        UnhandledException += (_, e) =>
        {
            // The tray app must stay up; the error goes to the log with its stack and WinRT's own description (a XAML
            // parse error names the resource or the property there).
            _logger.LogError(e.Exception, "unhandled exception: {Description}",
                e.Exception.Data["RestrictedDescription"] ?? e.Message);
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            _logger.LogError(e.ExceptionObject as Exception, "unhandled exception");
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            _logger.LogError(e.Exception, "unobserved task exception");
            e.SetObserved();
        };
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        var windows = new WindowsShell(_loggers);
        IPlatformShell shell = windows;
        IDialogs dialogs = new ContentDialogs();
#if AGENTS_TOOLKIT_TEST_ENGINE
        // A test build started by the e2e harness: the engine drives the shell and the dialogs.
        var engine = TestEngine.EngineHost.TryStart(shell, dialogs, _loggers,
            Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
        if (engine is not null) (shell, dialogs) = (engine.Shell, engine.Dialogs);
#endif
        RemoteBackend backend;
        try
        {
            backend = await RemoteBackend.ConnectAsync(BackendOptions(shell.BackendPath, shell.CliPath,
                Startup.Options.IsScreenshotRun), _loggers.CreateLogger<RemoteBackend>());
        }
        catch (BackendException error)
        {
            // Nothing works without the backend; the log says why.
            _logger.LogError(error, "backend: could not connect");
            shell.Dispose();
            Startup.Release();
            Exit();
            return;
        }

        ThemeResources.ApplyFonts(Resources);
        _controller = new TrayController(shell, windows.TrayArea, backend, dialogs, _loggers, Exit);
#if AGENTS_TOOLKIT_TEST_ENGINE
        engine?.Attach(_controller);
#endif
        _controller.Start();
    }

    /// <summary>
    ///     The backend in the data folder's <c>backend</c> folder, started from <paramref name="executable" /> and told where
    ///     the CLI is; for screenshots a made-up one in a folder of its own, so a running tray's backend is left alone.
    /// </summary>
    public static BackendClientOptions BackendOptions(string executable, string cliPath, bool screenshots)
    {
        if (!screenshots)
            return new BackendClientOptions(Path.Combine(AppPaths.Default().DataDir, BackendProtocol.InstanceFolder),
                "agents-toolkit", executable, ["--cli", cliPath]);

        var folder = Path.Combine(Path.GetTempPath(), "AgentsToolkit-demo-" + Environment.ProcessId);
        return new BackendClientOptions(folder, "agents-toolkit --screenshots", executable,
            ["--demo", "--instance", folder, "--cli", cliPath]);
    }
}
