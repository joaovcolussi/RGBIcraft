using System.Globalization;
using System.Text.Json;
using RGBIcraft.Core;
using Xunit;

namespace RGBIcraft.Tests;

public class LocTests
{
    [Theory]
    [InlineData("pt-BR", AppLanguage.Portuguese)]
    [InlineData("pt-PT", AppLanguage.Portuguese)]
    [InlineData("en-US", AppLanguage.English)]
    [InlineData("es-ES", AppLanguage.English)]
    public void FollowsTheWindowsLanguage(string culture, AppLanguage expected) =>
        Assert.Equal(expected, Loc.FromCulture(new CultureInfo(culture)));

    [Fact]
    public void ChangingTheLanguageReappliesBoundTexts()
    {
        try
        {
            Loc.Set(AppLanguage.Portuguese);
            var text = string.Empty;
            Loc.Bind(() => text = EffectCatalog.Name(EffectMode.Rainbow));
            Assert.Equal("Arco-íris", text);

            Loc.Set(AppLanguage.English);
            Assert.Equal("Rainbow", text);
        }
        finally
        {
            Loc.Set(null);
        }
    }

    [Fact]
    public void LanguageIsSavedAndMissingOrInvalidValuesFollowWindows()
    {
        var saved = JsonSerializer.Serialize(new LightingSettings { Language = AppLanguage.English }.Clone());
        Assert.Equal(AppLanguage.English, JsonSerializer.Deserialize<LightingSettings>(saved)!.Language);

        // settings.json das versões anteriores não tem o campo.
        Assert.Null(JsonSerializer.Deserialize<LightingSettings>("{}")!.Language);

        var invalid = new LightingSettings { Language = (AppLanguage)9 };
        invalid.Normalize();
        Assert.Null(invalid.Language);
    }
}
