using NotchMuse.Core;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace NotchMuse.App;

public partial class App : System.Windows.Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        base.OnStartup(e);

        var auditIndex = Array.IndexOf(e.Args, "--audit-screenshots");
        if (auditIndex >= 0 && auditIndex + 1 < e.Args.Length)
        {
            var outputDir = e.Args[auditIndex + 1];
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                await AuditSnapshotRunner.RunAsync(outputDir);
                Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                Shutdown(1);
            }
            return;
        }

        if (!e.Args.Any(arg => arg.StartsWith("--", StringComparison.Ordinal)) &&
            !AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == "testhost"))
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NotchMuse", "pending-crash.json");
            var startupSettings = AppSettings.Load();
            _ = Task.Run(() => CrashReporter.FlushPendingAsync(path, startupSettings.AnonymousAnalyticsEnabled,
                isTestOrAuditMode: false));

            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception exception) RecordCrash(exception, "uncaught_exception");
            };
            DispatcherUnhandledException += (_, args) => RecordCrash(args.Exception, "uncaught_exception");
            TaskScheduler.UnobservedTaskException += (_, args) =>
                RecordCrash(args.Exception.GetBaseException(), "unobserved_task");

            void RecordCrash(Exception exception, string kind)
            {
                var settings = AppSettings.Load();
                if (!settings.AnonymousAnalyticsEnabled) return;
                var distinctId = settings.AnonymousAnalyticsId is { } id && id != Guid.Empty ? $"win_{id:D}" : null;
                // Runtime exception messages can contain user input. The stack and type are sufficient for grouping.
                var payload = CrashReporter.BuildPayload(exception, kind, UpdateService.CurrentVersion,
                    Environment.OSVersion.Version.ToString(), RuntimeInformation.ProcessArchitecture.ToString(),
                    distinctId, includeMessage: false);
                CrashReporter.WritePendingCrash(path, payload);
            }
        }

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
    }
}
