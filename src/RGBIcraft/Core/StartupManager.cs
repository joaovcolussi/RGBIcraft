using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace RGBIcraft.Core;

/// <summary>
/// Cria uma tarefa agendada para abrir o app minimizado na bandeja junto com
/// o logon do usuário. A tarefa roda com privilégios elevados, então não pede
/// UAC toda vez que o Windows inicia.
/// </summary>
public static class StartupManager
{
    private const string TaskName = "RGBIcraft";

    public static bool IsEnabled()
    {
        try
        {
            var result = RunSchtasks($"/Query /TN \"{TaskName}\"");
            return result.ExitCode == 0;
        }
        catch (Exception error)
        {
            Log.Warn(Loc.T($"Não foi possível consultar a tarefa de inicialização: {error.Message}", $"Could not query the startup task: {error.Message}"));
            return false;
        }
    }

    public static bool SetEnabled(bool enabled, out string error)
    {
        error = string.Empty;
        try
        {
            if (!enabled)
            {
                var delete = RunSchtasks($"/Delete /TN \"{TaskName}\" /F");
                if (delete.ExitCode != 0 && IsEnabled())
                {
                    error = CleanOutput(delete.Output);
                    return false;
                }

                return true;
            }

            var exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
            {
                error = Loc.T("Não foi possível descobrir o caminho deste executável.", "Could not determine the path of this executable.");
                return false;
            }

            var userId = WindowsIdentity.GetCurrent().Name;
            var escapedExe = SecurityElement.Escape(exePath);
            var escapedUser = SecurityElement.Escape(userId);
            var description = Loc.T(
                "RGBIcraft - controle de iluminação da Intel Arc B580 iCraft",
                "RGBIcraft - lighting control for the Intel Arc B580 iCraft");
            var xml = $"""
                       <?xml version="1.0" encoding="UTF-16"?>
                       <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
                         <RegistrationInfo>
                           <Description>{description}</Description>
                         </RegistrationInfo>
                         <Triggers>
                           <LogonTrigger>
                             <Enabled>true</Enabled>
                             <UserId>{escapedUser}</UserId>
                             <Delay>PT8S</Delay>
                           </LogonTrigger>
                         </Triggers>
                         <Principals>
                           <Principal id="Author">
                             <UserId>{escapedUser}</UserId>
                             <LogonType>InteractiveToken</LogonType>
                             <RunLevel>HighestAvailable</RunLevel>
                           </Principal>
                         </Principals>
                         <Settings>
                           <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                           <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                           <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                           <AllowHardTerminate>true</AllowHardTerminate>
                           <StartWhenAvailable>false</StartWhenAvailable>
                           <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
                           <IdleSettings>
                             <StopOnIdleEnd>false</StopOnIdleEnd>
                             <RestartOnIdle>false</RestartOnIdle>
                           </IdleSettings>
                           <AllowStartOnDemand>true</AllowStartOnDemand>
                           <Enabled>true</Enabled>
                           <Hidden>false</Hidden>
                           <RunOnlyIfIdle>false</RunOnlyIfIdle>
                           <WakeToRun>false</WakeToRun>
                           <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                           <Priority>7</Priority>
                         </Settings>
                         <Actions Context="Author">
                           <Exec>
                             <Command>"{escapedExe}"</Command>
                             <Arguments>--tray</Arguments>
                           </Exec>
                         </Actions>
                       </Task>
                       """;

            var temp = AdminTemp.NewPath("task") + ".xml";
            try
            {
                File.WriteAllText(temp, xml, Encoding.Unicode);
                var create = RunSchtasks($"/Create /TN \"{TaskName}\" /XML \"{temp}\" /F");
                if (create.ExitCode != 0)
                {
                    error = CleanOutput(create.Output);
                    return false;
                }
            }
            finally
            {
                try
                {
                    File.Delete(temp);
                }
                catch
                {
                    // Temporário.
                }
            }

            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private static (int ExitCode, string Output) RunSchtasks(string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException(Loc.T("Não foi possível iniciar o schtasks.", "Could not start schtasks."));
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(15000))
        {
            try
            {
                process.Kill();
            }
            catch
            {
                // Ignora.
            }

            return (-1, Loc.T("Tempo esgotado ao configurar a tarefa agendada.", "Timed out while configuring the scheduled task."));
        }

        return (process.ExitCode, standardOutput.GetAwaiter().GetResult() + standardError.GetAwaiter().GetResult());
    }

    private static string CleanOutput(string output)
    {
        var text = output.Trim();
        if (text.Length == 0)
        {
            return Loc.T("O Windows recusou a configuração da tarefa agendada.", "Windows rejected the scheduled task configuration.");
        }

        return text.Length > 400 ? text[..400] : text;
    }
}
