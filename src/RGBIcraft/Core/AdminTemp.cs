namespace RGBIcraft.Core;

/// <summary>
/// Caminhos temporários em %WINDIR%\Temp. O %TEMP% do usuário não serve: um
/// programa comum poderia trocar ali um arquivo que o app lê como administrador.
/// </summary>
internal static class AdminTemp
{
    /// <summary>Caminho único direto em %WINDIR%\Temp; uma subpasta fixa poderia ser criada antes por outro usuário.</summary>
    public static string NewPath(string label) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp", $"RGBIcraft-{label}-{Guid.NewGuid():N}");
}
