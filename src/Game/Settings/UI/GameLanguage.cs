using Game.Game.Common.UI;
using Game.Game.Settings.Domain;
using Godot;

namespace Game.Game.Settings.UI;

/// <summary>
/// Switches the game language. Texts are written in English in code; Godot looks them up in
/// <c>locale/&lt;code&gt;.po</c> (registered in <c>project.godot</c>) and re-translates the
/// static texts of every control on the switch. An untranslated text stays English. Numbers built from then on
/// (<see cref="Localize"/>) take the language's decimal separator.
/// </summary>
public static class GameLanguage
{
    public static void Apply(Language language)
    {
        Localize.UseDecimalSeparator(language.DecimalSeparator);
        TranslationServer.SetLocale(language.Code);
    }
}
