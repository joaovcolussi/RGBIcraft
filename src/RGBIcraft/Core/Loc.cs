using System.Globalization;

namespace RGBIcraft.Core;

public enum AppLanguage
{
    Portuguese = 0,
    English = 1,
}

/// <summary>Idioma do app. Os dois textos ficam lado a lado no ponto de uso.</summary>
public static class Loc
{
    private static event Action? Changed;

    public static AppLanguage Current { get; private set; } = FromCulture(CultureInfo.CurrentUICulture);

    /// <summary>Português para qualquer Windows em português; inglês para os demais.</summary>
    public static AppLanguage FromCulture(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName == "pt" ? AppLanguage.Portuguese : AppLanguage.English;

    /// <summary>Escolha do usuário, ou null para seguir o idioma do Windows.</summary>
    public static void Set(AppLanguage? choice)
    {
        Current = choice ?? FromCulture(CultureInfo.CurrentUICulture);
        Changed?.Invoke();
    }

    public static string T(string portuguese, string english) =>
        Current == AppLanguage.English ? english : portuguese;

    /// <summary>
    /// Aplica agora e de novo a cada troca de idioma. Só para objetos que vivem
    /// até o app fechar, porque nunca é desfeito.
    /// </summary>
    public static void Bind(Action apply)
    {
        apply();
        Changed += apply;
    }
}
