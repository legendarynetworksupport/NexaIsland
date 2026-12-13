using System.Threading;
using System.Windows;
using MessageBox = System.Windows.MessageBox;

namespace NexaIsland;

public partial class App : System.Windows.Application
{
    private const string MutexName = "Local\\NexaIsland.SingleInstance";
    private const string ActivationEventName = "Local\\NexaIsland.Activate";
    private Mutex? _instanceMutex;
    private EventWaitHandle? _activationEvent;
    private CancellationTokenSource? _activationCancellation;
    private bool _ownsMutex;
    private int _fatalDialogShown;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RegisterExceptionHandlers();
        Services.CrashLogger.Write("Startup", null, $"Process started. Args: {string.Join(" ", e.Args)}");

        try
        {
            try
            {
                _activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);
            }
            catch (Exception ex)
            {
                Services.CrashLogger.Write("SingleInstance", ex, "Could not create the activation event; continuing in recovery mode.");
            }

            var createdNew = true;
            try
            {
                _instanceMutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out createdNew);
                _ownsMutex = createdNew;
            }
            catch (Exception ex)
            {
                Services.CrashLogger.Write("SingleInstance", ex, "Could not create the single-instance mutex; continuing in degraded mode.");
            }

            if (_instanceMutex is not null && !createdNew)
            {
                if (_activationEvent is not null)
                {
                    try
                    {
                        _activationEvent.Set();
                        Services.CrashLogger.Write("SingleInstance", null, "A second launch signalled the existing Nexa instance.");
                        Shutdown();
                        return;
                    }
                    catch (Exception ex)
                    {
                        Services.CrashLogger.Write("SingleInstance", ex, "Could not signal the existing instance.");
                    }
                }

                // Do not silently exit if the primary instance cannot be signalled.
                _instanceMutex.Dispose();
                _instanceMutex = null;
                _ownsMutex = false;
            }

            var safeMode = HasArgument(e.Args, "--safe-mode");
            var startAtLogin = HasArgument(e.Args, "--startup") && !safeMode;
            var resetSettings = HasArgument(e.Args, "--reset-settings");
            var window = new MainWindow
            {
                StartHidden = startAtLogin,
                StartSafeMode = safeMode,
                ResetSettingsOnLaunch = resetSettings,
                ShowActivated = !startAtLogin,
                Opacity = startAtLogin ? 0 : 1
            };
            MainWindow = window;

            if (!startAtLogin)
                window.ContentRendered += (_, _) => window.ShowFromActivation();

            window.Show();
            if (!startAtLogin)
                window.Activate();

            if (_activationEvent is not null)
            {
                _activationCancellation = new CancellationTokenSource();
                var activationEvent = _activationEvent;
                var token = _activationCancellation.Token;
                _ = Task.Run(() => WaitForActivationAsync(activationEvent, token));
            }
        }
        catch (Exception ex)
        {
            Services.CrashLogger.Write("Startup", ex, "Nexa Island could not create its main window.");
            ShowFatalErrorOnce();
            Shutdown(-1);
        }
    }

    private static bool HasArgument(IEnumerable<string> args, string value)
        => args.Any(argument => string.Equals(argument, value, StringComparison.OrdinalIgnoreCase));

    private void RegisterExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            Services.CrashLogger.Write("Dispatcher", args.Exception, "Unhandled WPF dispatcher exception.");
            if (MainWindow is MainWindow window) window.PrepareForShutdown();
            args.Handled = true;
            ShowFatalErrorOnce();
            Dispatcher.BeginInvoke(new Action(() => Shutdown(-1)));
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var exception = args.ExceptionObject as Exception;
            Services.CrashLogger.Write("AppDomain", exception,
                args.IsTerminating ? "Fatal unhandled exception; process is terminating." : "Unhandled AppDomain exception.");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Services.CrashLogger.Write("TaskScheduler", args.Exception, "Unobserved background task exception.");
            args.SetObserved();
        };
    }

    private async Task WaitForActivationAsync(EventWaitHandle activationEvent, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (activationEvent.WaitOne(TimeSpan.FromMilliseconds(500)))
                {
                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (MainWindow is MainWindow window)
                            window.ShowFromActivation();
                    });
                }
            }
            catch (ObjectDisposedException) { return; }
            catch (Exception ex) { Services.CrashLogger.Write("Activation", ex, "Existing instance activation failed."); }
        }
    }

    private void ShowFatalErrorOnce()
    {
        if (Interlocked.Exchange(ref _fatalDialogShown, 1) != 0) return;
        try
        {
            MessageBox.Show(
                $"Nexa Island gặp lỗi nghiêm trọng và sẽ đóng để tránh tiếp tục chạy ở trạng thái không an toàn. Chi tiết được lưu tại:\n{Services.CrashLogger.CurrentLogPath}",
                "Nexa Island", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            Services.CrashLogger.Write("Startup", ex, "Could not display the fatal error dialog.");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _activationCancellation?.Cancel(); }
        catch (Exception ex) { Services.CrashLogger.Write("SingleInstance", ex, "Could not cancel activation listener."); }
        try { _activationEvent?.Set(); }
        catch (Exception ex) { Services.CrashLogger.Write("SingleInstance", ex, "Could not signal activation listener during shutdown."); }
        try { _activationEvent?.Dispose(); }
        catch (Exception ex) { Services.CrashLogger.Write("SingleInstance", ex, "Could not dispose activation event."); }
        try { _activationCancellation?.Dispose(); }
        catch (Exception ex) { Services.CrashLogger.Write("SingleInstance", ex, "Could not dispose activation cancellation source."); }

        if (_instanceMutex is not null)
        {
            if (_ownsMutex)
            {
                try { _instanceMutex.ReleaseMutex(); }
                catch (ApplicationException ex) { Services.CrashLogger.Write("SingleInstance", ex, "The process no longer owns the instance mutex."); }
                catch (Exception ex) { Services.CrashLogger.Write("SingleInstance", ex, "Could not release the instance mutex."); }
            }
            try { _instanceMutex.Dispose(); }
            catch (Exception ex) { Services.CrashLogger.Write("SingleInstance", ex, "Could not dispose instance mutex."); }
        }
        base.OnExit(e);
    }
}
