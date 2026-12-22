using System;
using System.Globalization;
using System.Linq;

namespace Game.Game.Common.Domain;

/// <summary>
/// A text for the player built where Godot isn't (a <c>Domain</c> / <c>Service</c>): the English template — an msgid
/// of <c>locale/*.po</c> — and the values for its <c>{0}</c>, <c>{1}</c>. The UI shows it with
/// <c>Localize.Format(text)</c>, which translates the template and the string values (a value may be a
/// <see cref="GameText"/> too). A text without values is a template alone; <see cref="Empty"/> is "nothing to show".
/// For handing texts to the UI only — not for saved state (JSON would read the values back as raw elements).
/// </summary>
public sealed record GameText(string Template, params object[] Args)
{
    public static readonly GameText Empty = new("");

    // A null passed as the only value binds to the array itself: no values then.
    public object[] Args { get; init; } = Args ?? [];

    public bool IsEmpty => Template == "";

    // Value equality over the values too (a record compares an array by reference), so tests can compare texts.
    public bool Equals(GameText? other)
    {
        return other is not null && Template == other.Template && Args.SequenceEqual(other.Args);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Template, Args.Length);
    }

    // The English text with its values, for logs and test messages; the player sees the UI's translation.
    public override string ToString()
    {
        return Args.Length == 0 ? Template : string.Format(CultureInfo.InvariantCulture, Template, Args);
    }
}
