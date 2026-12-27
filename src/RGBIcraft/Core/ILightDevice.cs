namespace RGBIcraft.Core;

/// <summary>Destino dos quadros de LED; separado do hardware para permitir testes.</summary>
public interface ILightDevice
{
    void WriteFrame(byte[] frame);
}
