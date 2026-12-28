using System.Text;

namespace RGBIcraft.Core;

/// <summary>Log simples em arquivo para diagnóstico; nunca interrompe o app.</summary>
public static class Log
{
    private static readonly object Gate = new();
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RGBIcraft");
    private static readonly string LogPath = Path.Combine(LogDirectory, "rgbicraft.log");

    public static string DirectoryPath => LogDirectory;

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write(Loc.T("AVISO", "WARN"), message);

    public static void Error(string message) => Write(Loc.T("ERRO", "ERROR"), message);

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                System.IO.Directory.CreateDirectory(LogDirectory);
                var info = new FileInfo(LogPath);
                if (info.Exists && info.Length > 512 * 1024)
                {
                    File.Delete(LogPath);
                }

                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";
                File.AppendAllText(LogPath, line, Encoding.UTF8);
            }
        }
        catch
        {
            // Log é apenas um extra de diagnóstico.
        }
    }
}
