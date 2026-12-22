using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A one-line label that shrinks its font until the text fits its width (down to a minimum size, then it ends with
/// "…"). Its minimum width is zero, so the container decides the width (an expanding cell of a row) — the text
/// adapts instead of wrapping or pushing the layout. It fits the text as shown — translated (<see cref="Node.Atr"/>),
/// again when the language changes.
/// </summary>
public partial class FitLabel : Label
{
    private readonly int _maxSize;
    private readonly int _minSize;

    private int _size;

    public FitLabel(string text, Color color, int maxSize, int minSize)
    {
        _maxSize = maxSize;
        _minSize = minSize;
        Text = text;
        MouseFilter = MouseFilterEnum.Ignore;
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        AddThemeColorOverride("font_color", color);
        SetFontSize(maxSize);
        Resized += Fit;
    }

    // A new text, fitted at once (a changed text doesn't resize the label).
    public void ShowText(string text)
    {
        if (Text == text)
        {
            return;
        }

        Text = text;
        Fit();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationTranslationChanged)
        {
            Fit();
        }
    }

    // The largest size, from the maximum down, at which the text fits the current width.
    private void Fit()
    {
        var font = GetThemeFont("font");
        var text = Atr(Text);
        var size = _maxSize;

        while (size > _minSize && font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X > Size.X)
        {
            size--;
        }

        SetFontSize(size);
    }

    private void SetFontSize(int size)
    {
        if (_size == size)
        {
            return;
        }

        _size = size;
        AddThemeFontSizeOverride("font_size", size);
    }
}
