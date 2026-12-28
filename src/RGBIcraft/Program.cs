using RGBIcraft.Core;
using RGBIcraft.UI;

namespace RGBIcraft;

internal static class Program
{
    private const string InstanceMutexName = @"Local\RGBIcraft-Instance";
    private const string QuitEventName = @"Local\RGBIcraft-Quit";
    private const string ShowEventName = @"Local\RGBIcraft-Show";

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Any(arg => arg.Equals("--quit", StringComparison.OrdinalIgnoreCase)))
        {
            SignalRunningInstance(QuitEventName);
            return;
        }

        if (args.Any(arg => arg.Equals("--show", StringComparison.OrdinalIgnoreCase)))
        {
            SignalRunningInstance(ShowEventName);
            return;
        }

        var startHidden = args.Any(arg => arg.Equals("--tray", StringComparison.OrdinalIgnoreCase));

        using var instanceMutex = new Mutex(true, InstanceMutexName, out var createdNew);
        if (!createdNew)
        {
            // Se o app já está rodando (inclusive oculto na bandeja), abrir o
            // executável de novo traz a janela existente para frente.
            if (!startHidden)
            {
                SignalRunningInstance(ShowEventName);
            }

            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Log.Error(Loc.T("Exceção não tratada: ", "Unhandled exception: ") + e.ExceptionObject);
        };

        MainForm? form = null;
        try
        {
            form = new MainForm(startHidden);
            Application.Run(form);
        }
        catch (Exception error)
        {
            Log.Error(Loc.T("Erro fatal: ", "Fatal error: ") + error);
            form?.ForceCleanup();
            try
            {
                MessageBox.Show(
                    Loc.T("O RGBIcraft encontrou um erro inesperado e precisou fechar.\n\n", "RGBIcraft ran into an unexpected error and had to close.\n\n") +
                    error.Message +
                    Loc.T("\n\nDetalhes em: ", "\n\nDetails in: ") + Log.DirectoryPath,
                    "RGBIcraft",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
                // Sem interface para mostrar o erro.
            }
        }
    }

    private static void SignalRunningInstance(string eventName)
    {
        try
        {
            using var signal = EventWaitHandle.OpenExisting(eventName);
            signal.Set();
        }
        catch
        {
            // Nenhuma instância em execução.
        }
    }
}
