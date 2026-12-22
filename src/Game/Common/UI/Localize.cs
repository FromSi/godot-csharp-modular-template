using Game.Game.Common.Domain;
using System;
using System.Globalization;
using System.Linq;
using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// Translates player-facing texts written in English (msgids of <c>locale/*.po</c>). A plain
/// <c>Text = "..."</c> on a control needs none of this — Godot translates it itself; use these
/// for texts with values and outside a control. String values are translated too (item names), a
/// <see cref="GameText"/> value is formatted itself; a decimal number is shown with the language's separator
/// (<see cref="Number"/>); others (whole numbers, dates) have no msgid and stay as they are.
/// </summary>
public static class Localize
{
    private static CultureInfo _culture = CultureInfo.InvariantCulture;

    // The language's number format: its decimal separator ("." / ","); set by the language switch with the locale.
    // A negative number takes the minus sign "−" the game's texts use.
    public static void UseDecimalSeparator(string separator)
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NumberDecimalSeparator = separator;
        culture.NumberFormat.NegativeSign = "−";
        _culture = culture;
    }

    // "" is the .po header's msgid, never a text: it stays "".
    public static string Text(string text)
    {
        return text == "" ? "" : TranslationServer.Translate(text);
    }

    public static string Format(string template, params object[] values)
    {
        var shown = values.Select(Shown).ToArray();

        return string.Format(_culture, Text(template), shown);
    }

    // A text a Domain / Service built: its template with its values.
    public static string Format(GameText text)
    {
        return text.IsEmpty ? "" : Format(text.Template, text.Args);
    }

    // A decimal number as the player reads it: up to two decimals, the language's separator ("0.5" / "0,5").
    public static string Number(double value)
    {
        return value.ToString(DecimalNumber.Default, _culture);
    }

    private static object Shown(object value)
    {
        return value switch
        {
            string text => Text(text),
            GameText text => Format(text),
            double number => new DecimalNumber(number),
            float number => new DecimalNumber(number),
            _ => value,
        };
    }

    // A decimal value of a template: "{0}" shows it like Number, "{0:0.0}" keeps its own format.
    private sealed record DecimalNumber(double Value) : IFormattable
    {
        public const string Default = "0.##";

        public string ToString(string? format, IFormatProvider? provider)
        {
            return Value.ToString(string.IsNullOrEmpty(format) ? Default : format, provider);
        }
    }
}
