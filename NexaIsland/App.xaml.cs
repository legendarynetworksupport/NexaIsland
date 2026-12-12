using System.Threading;
using System.Windows;
using MessageBox = System.Windows.MessageBox;
using System.Windows.Threading;

namespace NexaIsland;

public partial class App : System.Windows.Application
{
    private const string MutexName = "Local\\NexaIsland.SingleInstance";
    private const string ActivationEventName = "Local\\NexaIsland.Activate";
    private Mutex? _instanceMutex;
    private EventWaitHandle? _activationEvent;
    private CancellationTokenSource? _activationCancellation;
    private int _fatalDialogShown;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RegisterExceptionHandlers();

        try
        {
            // Create the activation event before acquiring the mutex. This closes the small
            // race where a second launch could observe the mutex before the primary event existed.
            _activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);
            var ownsMutex = false;
            _instanceMutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out ownsMutex);
            if (!ownsMutex)
            {
                try { _activationEvent.Set(); }
                catch (ObjectDisposedException ex) { Services.CrashLogger.Write("SingleInstance", ex, "Activation event was closed before it could be signalled."); }
                _activationEvent.Dispose();
                _activationEvent = null;
                _instanceMutex.Dispose();
                _instanceMutex = null;
                Shutdown();
                return;
            }

            var startAtLogin = e.Args.Any(arg => string.Equals(arg, "--startup", StringComparison.OrdinalIgnoreCase));
            var window = new MainWindow
            {
                StartHidden = startAtLogin,
                ShowActivated = !startAtLogin,
                Opacity = startAtLogin ? 0 : 1
            };
            MainWindow = window;

            // A normal interactive launch must leave a visible island after WPF has rendered.
            // Login startup intentionally stays hidden to avoid interrupting the desktop.
            if (!startAtLogin)
                window.ContentRendered += (_, _) => window.ShowFromActivation();

            window.Show();
            if (!startAtLogin)
                window.Activate();

            // Start listening after the first window has entered the WPF visual tree. The
            // auto-reset event preserves a signal received during this short startup window.
            _activationCancellation = new CancellationTokenSource();
            var activationToken = _activationCancellation.Token;
            _ = Task.Run(() => WaitForActivationAsync(activationToken));
        }
        catch (Exception ex)
        {
            Services.CrashLogger.Write("Startup", ex, "Nexa Island could not create its main window.");
            ShowFatalErrorOnce();
            Shutdown(-1);
        }
    }

    private void RegisterExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            Services.CrashLogger.Write("Dispatcher", args.Exception);
            if (MainWindow is MainWindow window) window.PrepareForShutdown();
            args.Handled = true;
            ShowFatalErrorOnce();
            Dispatcher.BeginInvoke(new Action(() => Shutdown(-1)));
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var exception = args.ExceptionObject as Exception;
            Services.CrashLogger.Write("AppDomain", exception,
                args.IsTerminating ? "Fatal unhandled exception; process is terminating." : null);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Services.CrashLogger.Write("TaskScheduler", args.Exception);
            args.SetObserved();
        };
    }

    private async Task WaitForActivationAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (_activationEvent?.WaitOne(TimeSpan.FromMilliseconds(500)) == true)
                {
                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (MainWindow is MainWindow window)
                            window.ShowFromActivation();
                    });
                }
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (Exception ex)
            {
                Services.CrashLogger.Write("Activation", ex);
            }
        }
    }

    private void ShowFatalErrorOnce()
    {
        if (Interlocked.Exchange(ref _fatalDialogShown, 1) != 0)
            return;

        MessageBox.Show(
            $"Nexa Island gặp lỗi nghiêm trọng và sẽ đóng để tránh tiếp tục chạy ở trạng thái không an toàn. Chi tiết được lưu tại:\n{Services.CrashLogger.CurrentLogPath}",
            "Nexa Island", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _activationCancellation?.Cancel();
        _activationEvent?.Set();
        _activationEvent?.Dispose();
        _activationCancellation?.Dispose();
        if (_instanceMutex is not null)
        {
            try { _instanceMutex.ReleaseMutex(); }
            catch (ApplicationException ex) { Services.CrashLogger.Write("SingleInstance", ex, "The current process no longer owns the instance mutex."); }
            _instanceMutex.Dispose();
        }
        base.OnExit(e);
    }
}
