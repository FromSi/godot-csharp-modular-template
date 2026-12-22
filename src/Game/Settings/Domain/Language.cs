namespace Game.Game.Settings.Domain;

/// <summary>
/// A game language: the locale code (<c>en</c>, <c>ru</c>), its name in that language and the decimal separator its
/// numbers use ("0.5" / "0,5").
/// </summary>
public record Language(string Code, string Name, string DecimalSeparator)
{
    public override string ToString()
    {
        return Name;
    }
}
