using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// A picture behind a whole screen: it covers its rect keeping its aspect (a rect of another ratio crops its edges),
/// dimmed and blurred on the GPU so whatever stands on it reads. The blur is a fixed mipmap level of the picture (the
/// texture must be imported with mipmaps): the picture looks alike at 720p and at 4K, as soft relative to itself; the
/// dim multiplies its color. It ignores the mouse.
/// </summary>
public partial class Backdrop : TextureRect
{
    private const string ShaderCode = """
        shader_type canvas_item;

        uniform float blur = 0.0;
        uniform float dim = 1.0;

        void fragment() {
            COLOR = vec4(textureLod(TEXTURE, UV, blur).rgb * dim, 1.0);
        }
        """;

    // dim: the share of the picture's brightness kept (1 as it is); blur: the mipmap level shown (0 the picture as it
    // is, 1 half its size, 2 a quarter…).
    public Backdrop(Texture2D texture, float dim, float blur)
    {
        Texture = texture;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCovered;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Ignore;
        var material = new ShaderMaterial { Shader = new Shader { Code = ShaderCode } };
        material.SetShaderParameter("blur", blur);
        material.SetShaderParameter("dim", dim);
        Material = material;
    }
}
