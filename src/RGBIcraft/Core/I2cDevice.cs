using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace RGBIcraft.Core;

/// <summary>Resultado da leitura de identificação do MCU de iluminação.</summary>
public sealed record ProbeResult(bool Valid, byte[] Raw, string Signature, string FirmwareLabel)
{
    public static ProbeResult Parse(byte[] raw)
    {
        var valid = raw.Length >= 16
                    && raw[0] == (byte)'I' && raw[1] == (byte)'S' && raw[2] == (byte)'K'
                    && raw[13] == (byte)'A' && raw[14] == (byte)'P';

        var signature = raw.Length >= 7 ? Encoding.ASCII.GetString(raw, 0, 7).TrimEnd('\0') : string.Empty;
        var firmware = raw.Length >= 13 ? Encoding.ASCII.GetString(raw, 7, 6).TrimEnd('\0') : string.Empty;
        if (firmware.StartsWith("FW", StringComparison.Ordinal))
        {
            firmware = "FW " + firmware[2..];
        }

        return new ProbeResult(valid, raw, signature, firmware);
    }
}

/// <summary>
/// Acesso ao dispositivo I²C exposto pelo driver de ponte da Maxsun.
/// Cada operação abre uma sessão periférica, troca os dados e fecha, seguindo
/// o mesmo fluxo e os mesmos tempos do HAL oficial.
/// </summary>
public sealed class I2cDevice : ILightDevice, IDisposable
{
    public const string DevicePath = @"\\.\NF_I2C_BUS_00_0X0043";

    private const uint IoctlOpenPeripheral = 0x04001C00;
    private const uint IoctlClosePeripheral = 0x04001C04;
    private const int ProbeSize = 16;

    private readonly SafeFileHandle _handle;
    private bool _disposed;

    private I2cDevice(SafeFileHandle handle)
    {
        _handle = handle;
    }

    public static I2cDevice Open()
    {
        var handle = NativeMethods.CreateFileW(
            DevicePath,
            NativeMethods.GenericRead | NativeMethods.GenericWrite,
            0,
            IntPtr.Zero,
            NativeMethods.OpenExisting,
            NativeMethods.FileFlagOverlapped,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            var error = Marshal.GetLastWin32Error();
            handle.Dispose();
            throw new Win32Exception(error, Loc.T($"Não foi possível abrir {DevicePath}: {new Win32Exception(error).Message}", $"Could not open {DevicePath}: {new Win32Exception(error).Message}"));
        }

        return new I2cDevice(handle);
    }

    public static bool IsNotFound(Win32Exception error)
    {
        return error.NativeErrorCode is NativeMethods.ErrorFileNotFound or NativeMethods.ErrorPathNotFound;
    }

    public ProbeResult Probe()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using var session = Peripheral.Open(this);
        session.Write([0x00]);
        Thread.Sleep(100);
        var response = new byte[ProbeSize];
        session.Read(response);
        return ProbeResult.Parse(response);
    }

    public void WriteFrame(byte[] frame)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using var session = Peripheral.Open(this);
        session.Write(frame);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _handle.Dispose();
    }

    /// <summary>
    /// Sessão periférica. O Windows escreve no OVERLAPPED e no buffer depois que
    /// a chamada retorna, então ambos ficam em memória nativa: um objeto
    /// gerenciado poderia ser movido pelo coletor de lixo no meio da operação.
    /// </summary>
    private sealed class Peripheral : IDisposable
    {
        private const int BufferSize = 256;
        private const uint IoTimeoutMs = 3000;
        private const uint CancelTimeoutMs = 1000;

        private static int _closeFailureLogged;

        private readonly I2cDevice _device;
        private readonly SafeWaitHandle _event;
        private readonly IntPtr _overlapped;
        private readonly IntPtr _buffer;
        private bool _closed;
        private bool _ioStuck;

        private Peripheral(I2cDevice device, SafeWaitHandle waitHandle)
        {
            _device = device;
            _event = waitHandle;
            _overlapped = Marshal.AllocHGlobal(Marshal.SizeOf<NativeOverlapped>());
            _buffer = Marshal.AllocHGlobal(BufferSize);
        }

        public static Peripheral Open(I2cDevice device)
        {
            var rawEvent = NativeMethods.CreateEventW(IntPtr.Zero, true, false, null);
            if (rawEvent == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), Loc.T("Não foi possível criar o evento de E/S.", "Could not create the I/O event."));
            }

            var session = new Peripheral(device, new SafeWaitHandle(rawEvent, ownsHandle: true));
            try
            {
                session.Ioctl(IoctlOpenPeripheral);
                return session;
            }
            catch
            {
                // Envia o fechamento mesmo assim: a sessão anterior pode ter ficado aberta no driver.
                session.Dispose();
                throw;
            }
        }

        public void Write(byte[] data)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(data.Length, BufferSize);
            Marshal.Copy(data, 0, _buffer, data.Length);
            Prepare();
            var started = NativeMethods.WriteFile(_device._handle, _buffer, (uint)data.Length, out _, _overlapped);
            var error = started ? 0 : Marshal.GetLastWin32Error();

            // O HAL oficial aguarda 50 ms após iniciar a escrita para dar tempo
            // ao barramento SPB/I²C e ao MCU de consumirem o quadro completo.
            Thread.Sleep(50);

            var written = Await(started, error);
            if (written != (uint)data.Length)
            {
                throw new IOException(Loc.T($"Escrita incompleta no controlador: {written}/{data.Length} bytes.", $"Incomplete write to the controller: {written}/{data.Length} bytes."));
            }
        }

        public void Read(byte[] buffer)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(buffer.Length, BufferSize);
            Prepare();
            var started = NativeMethods.ReadFile(_device._handle, _buffer, (uint)buffer.Length, out _, _overlapped);
            var error = started ? 0 : Marshal.GetLastWin32Error();
            var read = Await(started, error);
            if (read != (uint)buffer.Length)
            {
                throw new IOException(Loc.T($"Leitura incompleta do controlador: {read}/{buffer.Length} bytes.", $"Incomplete read from the controller: {read}/{buffer.Length} bytes."));
            }

            Marshal.Copy(_buffer, buffer, 0, buffer.Length);
        }

        private void Ioctl(uint code)
        {
            Prepare();
            var started = NativeMethods.DeviceIoControl(
                _device._handle, code, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, _overlapped);
            var error = started ? 0 : Marshal.GetLastWin32Error();
            Await(started, error);
        }

        private void Prepare()
        {
            NativeMethods.ResetEvent(_event.DangerousGetHandle());
            Marshal.StructureToPtr(
                new NativeOverlapped { EventHandle = _event.DangerousGetHandle() }, _overlapped, fDeleteOld: false);
        }

        private uint Await(bool started, int immediateError)
        {
            if (!started)
            {
                if (immediateError != NativeMethods.ErrorIoPending)
                {
                    throw new Win32Exception(immediateError);
                }

                var rawEvent = _event.DangerousGetHandle();
                if (NativeMethods.WaitForSingleObject(rawEvent, IoTimeoutMs) != NativeMethods.WaitObject0)
                {
                    // Vale também se o cancelamento lançar, com o handle já descartado por outra thread.
                    _ioStuck = true;
                    NativeMethods.CancelIoEx(_device._handle, _overlapped);
                    _ioStuck = NativeMethods.WaitForSingleObject(rawEvent, CancelTimeoutMs) != NativeMethods.WaitObject0;
                    throw new TimeoutException(Loc.T("O controlador de luz não respondeu a tempo.", "The lighting controller did not respond in time."));
                }
            }

            if (!NativeMethods.GetOverlappedResult(_device._handle, _overlapped, out var transferred, true))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            return transferred;
        }

        public void Dispose()
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            try
            {
                if (!_ioStuck)
                {
                    Ioctl(IoctlClosePeripheral);
                }
            }
            catch (Exception error)
            {
                if (Interlocked.Exchange(ref _closeFailureLogged, 1) == 0)
                {
                    Log.Warn(Loc.T($"Falha ao fechar a sessão periférica: {error.Message}", $"Failed to close the peripheral session: {error.Message}"));
                }
            }
            finally
            {
                Release();
            }
        }

        private void Release()
        {
            // Se o cancelamento não terminou, o driver ainda pode escrever nesta
            // memória; perder alguns bytes é melhor do que corromper o processo.
            if (_ioStuck)
            {
                _event.SetHandleAsInvalid();
                return;
            }

            _event.Dispose();
            Marshal.FreeHGlobal(_buffer);
            Marshal.FreeHGlobal(_overlapped);
        }
    }
}
