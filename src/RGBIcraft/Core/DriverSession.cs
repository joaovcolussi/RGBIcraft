using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace RGBIcraft.Core;

/// <summary>
/// Sessão com o driver oficial de ponte I²C da Maxsun. O pacote embutido é
/// publicado no Driver Store, vinculado ao dispositivo filho da GPU e removido
/// por completo ao final da sessão.
/// </summary>
public sealed class DriverSession
{
    private const string InfResource = "Driver.inf";
    private const string SysResource = "Driver.sys";
    private const string CatResource = "Driver.cat";

    private const string InfName = "IntelXeGraphicI2cDeviceDriver.inf";
    private const string SysName = "IntelXeGraphicI2cDeviceDriver.sys";
    private const string CatName = "IntelXeGraphicI2cDeviceDriver.cat";

    private const string ExpectedInfSha256 = "9DEB9A88F15031025A947413D4954EFB6938B6DB71D26ECFBE75B6CB3DF12CD7";
    private const string ExpectedSysSha256 = "B3E9B76DA94FA1B6D3DBD19593238D0C841F191E628776B41A8754019CCBC6AC";
    private const string ExpectedCatSha256 = "440EF8D11BFC4B03096F029BD37527A5955F93BBE4D6970B6A42D9AC29AB3995";

    private static readonly string[] HardwareIds =
    [
        @"{5CDD8C40-2EC8-4363-9629-C43D92197B68}\NF_I2C_Compat",
        @"{5CDD8C40-2EC8-4363-9629-C43D92197B68}\ADR_0X0010",
        @"{5CDD8C40-2EC8-4363-9629-C43D92197B68}\ADR_0X0011",
        @"{5CDD8C40-2EC8-4363-9629-C43D92197B68}\ADR_0X0012",
        @"{5CDD8C40-2EC8-4363-9629-C43D92197B68}\ADR_0X0013",
    ];

    private readonly string _tempDir;
    private readonly string _sourceInf;
    private FileStream? _lockStream;
    private I2cDevice? _device;
    private string? _publishedInf;
    private bool _cleaned;

    public ProbeResult Probe { get; private set; } = ProbeResult.Parse(new byte[16]);

    public I2cDevice Device => _device ?? throw new InvalidOperationException(Loc.T("A sessão com o controlador de luz não está ativa.", "The lighting controller session is not active."));

    private DriverSession(string tempDir, string sourceInf, FileStream lockStream, string publishedInf)
    {
        _tempDir = tempDir;
        _sourceInf = sourceInf;
        _lockStream = lockStream;
        _publishedInf = publishedInf;
    }

    /// <summary>
    /// Prepara o driver temporário, conecta ao MCU e valida a assinatura de
    /// identificação antes de permitir qualquer escrita de cores.
    /// </summary>
    public static DriverSession Acquire(Action<string>? progress = null)
    {
        FileStream? lockStream = null;
        string? tempDir = null;
        string? publishedInf = null;

        try
        {
            progress?.Invoke(Loc.T("Reservando o acesso ao controlador de luz…", "Reserving access to the lighting controller…"));
            lockStream = AcquireLock();

            progress?.Invoke(Loc.T("Extraindo o driver temporário…", "Extracting the temporary driver…"));
            var assembly = Assembly.GetExecutingAssembly();
            var infBytes = ReadDriverFile(assembly, InfResource, InfName, ExpectedInfSha256, "INF");
            var sysBytes = ReadDriverFile(assembly, SysResource, SysName, ExpectedSysSha256, "SYS");
            var catBytes = ReadDriverFile(assembly, CatResource, CatName, ExpectedCatSha256, "CAT");

            tempDir = AdminTemp.NewPath("driver");
            Directory.CreateDirectory(tempDir);
            var sourceInf = Path.Combine(tempDir, InfName);
            File.WriteAllBytes(sourceInf, infBytes);
            File.WriteAllBytes(Path.Combine(tempDir, SysName), sysBytes);
            File.WriteAllBytes(Path.Combine(tempDir, CatName), catBytes);

            progress?.Invoke(Loc.T("Publicando o driver oficial de ponte I²C…", "Staging the official I²C bridge driver…"));
            publishedInf = StageDriver(sourceInf);
            Log.Info(Loc.T($"Pacote de driver publicado: {publishedInf}", $"Driver package staged: {publishedInf}"));

            var session = new DriverSession(tempDir, sourceInf, lockStream, publishedInf);
            lockStream = null;
            tempDir = null;
            publishedInf = null;

            try
            {
                progress?.Invoke(Loc.T("Conectando ao controlador de luz…", "Connecting to the lighting controller…"));
                I2cDevice device;
                try
                {
                    device = I2cDevice.Open();
                }
                catch (Win32Exception error) when (I2cDevice.IsNotFound(error))
                {
                    progress?.Invoke(Loc.T("Vinculando o driver à placa…", "Binding the driver to the card…"));
                    BindDriver(session._sourceInf);
                    device = WaitForDevice(TimeSpan.FromSeconds(8))
                             ?? throw new InvalidOperationException(
                                 Loc.T(
                                     "O driver foi carregado, mas o dispositivo de luz não apareceu. " +
                                     "Feche outros programas de RGB e tente novamente.",
                                     "The driver was loaded, but the lighting device did not appear. " +
                                     "Close other RGB programs and try again."));
                }
                catch (Win32Exception error) when (error.NativeErrorCode == 5)
                {
                    throw new InvalidOperationException(
                        Loc.T("Acesso negado ao controlador de luz. Feche outros programas de RGB e tente novamente.", "Access to the lighting controller was denied. Close other RGB programs and try again."), error);
                }

                session._device = device;
                session.Probe = device.Probe();
                if (!session.Probe.Valid)
                {
                    throw new InvalidOperationException(
                        Loc.T(
                            "O dispositivo respondeu, mas não parece ser o controlador de luz da Arc B580 iCraft. " +
                            "Nenhuma cor foi enviada.",
                            "The device responded, but it does not look like the Arc B580 iCraft lighting controller. " +
                            "No color was sent."));
                }

                Log.Info(Loc.T($"Controlador detectado: assinatura={session.Probe.Signature}, firmware={session.Probe.FirmwareLabel}", $"Controller detected: signature={session.Probe.Signature}, firmware={session.Probe.FirmwareLabel}"));
                return session;
            }
            catch
            {
                session.Cleanup();
                throw;
            }
        }
        catch
        {
            if (lockStream is not null)
            {
                lockStream.Dispose();
            }

            if (publishedInf is not null)
            {
                TryUninstall(publishedInf);
            }

            if (tempDir is not null)
            {
                TryDeleteDirectory(tempDir);
            }

            throw;
        }
    }

    /// <summary>
    /// Encerra o dispositivo, remove o pacote de driver do Driver Store e
    /// libera a trava. Retorna uma mensagem de aviso ou null em caso de sucesso.
    /// Com <paramref name="quick"/> não espera o dispositivo sumir, porque o
    /// Windows dá poucos segundos ao app durante o desligamento.
    /// </summary>
    public string? Cleanup(bool quick = false)
    {
        if (_cleaned)
        {
            return null;
        }

        _cleaned = true;
        var warnings = new List<string>();

        _device?.Dispose();
        _device = null;

        if (_publishedInf is not null)
        {
            if (!TryUninstall(_publishedInf, out var uninstallError))
            {
                warnings.Add(uninstallError!);
            }
            else if (!quick && !WaitForDeviceAbsent(TimeSpan.FromSeconds(8)))
            {
                warnings.Add(Loc.T("o dispositivo de luz ainda estava acessível após remover o driver", "the lighting device was still accessible after removing the driver"));
            }

            if (warnings.Count == 0)
            {
                Log.Info(Loc.T($"Pacote de driver removido: {_publishedInf}", $"Driver package removed: {_publishedInf}"));
            }

            _publishedInf = null;
        }

        TryDeleteDirectory(_tempDir);

        try
        {
            _lockStream?.Dispose();
        }
        catch
        {
            // A trava é um arquivo com DeleteOnClose; o Windows a remove de qualquer forma.
        }

        _lockStream = null;
        return warnings.Count == 0 ? null : string.Join("; ", warnings);
    }

    private static FileStream AcquireLock()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RGBIcraft");
        Directory.CreateDirectory(directory);
        var lockPath = Path.Combine(directory, "driver.lock");

        try
        {
            return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (IOException error)
        {
            throw new InvalidOperationException(
                Loc.T(
                    "Outro programa está usando o controlador de luz agora. " +
                    "Feche outros utilitários de RGB e tente novamente.",
                    "Another program is using the lighting controller right now. " +
                    "Close other RGB utilities and try again."), error);
        }
        catch (UnauthorizedAccessException error)
        {
            throw new InvalidOperationException(
                Loc.T("Sem permissão para reservar o acesso ao controlador de luz. Execute como administrador.", "No permission to reserve access to the lighting controller. Run as administrator."), error);
        }
    }

    /// <summary>
    /// Lê o driver embutido no executável ou, na versão instalada, da pasta
    /// Driver ao lado dele. O hash é conferido nos dois casos.
    /// </summary>
    private static byte[] ReadDriverFile(Assembly assembly, string resource, string fileName, string expectedSha256, string label)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Driver", fileName);
        using var stream = assembly.GetManifestResourceStream(resource)
                           ?? (File.Exists(path) ? File.OpenRead(path) : null)
                           ?? throw new InvalidOperationException(Loc.T(
                               $"Arquivo do driver ausente ({label}). Instale o RGBIcraft novamente.",
                               $"Driver file missing ({label}). Install RGBIcraft again."));
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var bytes = memory.ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        if (!hash.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(Loc.T($"A verificação de integridade do driver ({label}) falhou.", $"The driver integrity check ({label}) failed."));
        }

        return bytes;
    }

    private static string StageDriver(string sourceInf)
    {
        var destination = new char[32768];
        var ok = NativeMethods.SetupCopyOEMInfW(
            sourceInf,
            null,
            NativeMethods.SpostPath,
            NativeMethods.SpCopyNoOverwrite,
            destination,
            (uint)destination.Length,
            out _,
            out _);

        var error = ok ? 0 : Marshal.GetLastWin32Error();
        if (!ok && error != NativeMethods.ErrorFileExists)
        {
            throw new Win32Exception(error, Loc.T($"Não foi possível publicar o driver temporário: {new Win32Exception(error).Message}", $"Could not stage the temporary driver: {new Win32Exception(error).Message}"));
        }

        var length = Array.IndexOf(destination, '\0');
        if (length <= 0)
        {
            length = destination.Length;
        }

        if (length == 0 || new string(destination, 0, length).Trim().Length == 0)
        {
            throw new InvalidOperationException(Loc.T("O Windows não retornou o caminho do driver publicado.", "Windows did not return the path of the staged driver."));
        }

        return new string(destination, 0, length);
    }

    private static void BindDriver(string sourceInf)
    {
        var matches = 0;
        Win32Exception? lastError = null;

        foreach (var hardwareId in HardwareIds)
        {
            var ok = NativeMethods.UpdateDriverForPlugAndPlayDevicesW(
                IntPtr.Zero,
                hardwareId,
                sourceInf,
                NativeMethods.InstallFlagForce | NativeMethods.InstallFlagNonInteractive,
                out var rebootRequired);

            if (ok)
            {
                matches++;
                if (rebootRequired != 0)
                {
                    throw new InvalidOperationException(Loc.T("O Windows pediu uma reinicialização ao vincular o driver.", "Windows requested a restart while binding the driver."));
                }
            }
            else
            {
                var code = Marshal.GetLastWin32Error();
                if (code != NativeMethods.ErrorNoSuchDevInst)
                {
                    lastError = new Win32Exception(code);
                }
            }
        }

        if (matches == 0)
        {
            var detail = lastError is not null ? $": {lastError.Message}" : ".";
            throw new InvalidOperationException(
                Loc.T(
                    "Nenhum dispositivo I²C compatível com o controlador de luz da Arc B580 iCraft foi encontrado",
                    "No I²C device compatible with the Arc B580 iCraft lighting controller was found") + detail);
        }
    }

    private static I2cDevice? WaitForDevice(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (true)
        {
            try
            {
                return I2cDevice.Open();
            }
            catch (Win32Exception error) when (I2cDevice.IsNotFound(error))
            {
                if (DateTime.UtcNow >= deadline)
                {
                    return null;
                }

                Thread.Sleep(100);
            }
            catch (Win32Exception error) when (error.NativeErrorCode == 5)
            {
                if (DateTime.UtcNow >= deadline)
                {
                    throw new InvalidOperationException(
                        Loc.T("O dispositivo apareceu, mas o acesso foi negado. Feche outros programas de RGB e tente novamente.", "The device appeared, but access was denied. Close other RGB programs and try again."), error);
                }

                Thread.Sleep(100);
            }
        }
    }

    private static bool WaitForDeviceAbsent(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (true)
        {
            try
            {
                using var device = I2cDevice.Open();
            }
            catch (Win32Exception)
            {
                return true;
            }

            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            Thread.Sleep(100);
        }
    }

    private static bool TryUninstall(string publishedInf)
    {
        return TryUninstall(publishedInf, out _);
    }

    private static bool TryUninstall(string publishedInf, out string? error)
    {
        error = null;
        var ok = NativeMethods.DiUninstallDriverW(IntPtr.Zero, publishedInf, 0, out var rebootRequired);
        if (!ok)
        {
            var code = Marshal.GetLastWin32Error();
            if (code != NativeMethods.ErrorFileNotFound)
            {
                error = Loc.T($"não foi possível remover o driver: {new Win32Exception(code).Message}", $"could not remove the driver: {new Win32Exception(code).Message}");
                Log.Warn(Loc.T($"DiUninstallDriverW falhou ({code}): {new Win32Exception(code).Message}", $"DiUninstallDriverW failed ({code}): {new Win32Exception(code).Message}"));
                return false;
            }
        }

        if (rebootRequired != 0)
        {
            error = Loc.T("o Windows pediu uma reinicialização para concluir a remoção do driver", "Windows requested a restart to finish removing the driver");
            return false;
        }

        return true;
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }
        catch
        {
            // Uma pasta temporária remanescente não afeta o funcionamento.
        }
    }
}
