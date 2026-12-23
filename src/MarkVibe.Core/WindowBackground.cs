/* VBWR B
 * Project: MarkVibe | Creator: Umberto Giacobbi
 * Created with AI: OpenAI Codex; persistent window material and tint palette
 * Human guidance: provide named round swatches and discrete window tint opacity
 * Copyright (c) 2026 Umberto Giacobbi | License: MIT (see LICENSE)
 * VBWR E */
namespace MarkVibe.Core;

/// <summary>Defines one named window tint with shades for dark and light UI foregrounds.</summary>
public sealed record WindowTintOption(string Id, string Label, uint DarkRgb, uint LightRgb);

/// <summary>Defines the supported window materials, named tints and opacity steps.</summary>
public static class WindowBackground
{
    public const string ThemeMaterial = "theme";
    public const string MicaMaterial = "mica";
    public const string AcrylicMaterial = "acrylic";
    public const string NoMaterial = "none";
    public const string NoTint = "none";
    public const int DefaultOpacity = 100;

    public static IReadOnlyList<int> Opacities { get; } = [100, 75, 50, 25, 0];

    public static IReadOnlyList<WindowTintOption> Tints { get; } =
    [
        new("ivory", "Ivory", 0x514937, 0xF6EACF),
        new("gray", "Gray", 0x383C41, 0xDBDEE1),
        new("slate", "Slate", 0x354258, 0xCED9EB),
        new("blue", "Blue", 0x254E72, 0xBCDDF7),
        new("indigo", "Indigo", 0x394471, 0xC9D1F4),
        new("violet", "Violet", 0x4A3A74, 0xDDD0F5),
        new("purple", "Purple", 0x593D6E, 0xE6CDEF),
        new("pink", "Pink", 0x6A3B57, 0xF4C9DF),
        new("rose", "Rose", 0x653445, 0xF3C7D3),
        new("red", "Red", 0x673634, 0xF2C6C0),
        new("orange", "Orange", 0x6B432B, 0xF5CEAF),
        new("amber", "Amber", 0x674D2A, 0xF1D4A2),
        new("yellow", "Yellow", 0x5C542E, 0xF2E5A6),
        new("lime", "Lime", 0x48552B, 0xDCE9AB),
        new("green", "Green", 0x3A5638, 0xCDE8BD),
        new("emerald", "Emerald", 0x285347, 0xBBE4D3),
        new("teal", "Teal", 0x28525A, 0xBCE4E4),
        new("cyan", "Cyan", 0x295369, 0xBEE6F1)
    ];

    /// <summary>Falls back to the theme material when a saved value is unsupported.</summary>
    public static string NormalizeMaterial(string? material) =>
        material is MicaMaterial or AcrylicMaterial or NoMaterial ? material : ThemeMaterial;

    /// <summary>Returns a known tint ID or the uncolored choice.</summary>
    public static string NormalizeTint(string? id) => FindTint(id)?.Id ?? NoTint;

    /// <summary>Uses the default opacity when the saved value is outside the supported steps.</summary>
    public static int NormalizeOpacity(int opacity) => Opacities.Contains(opacity) ? opacity : DefaultOpacity;

    /// <summary>Returns the selected theme shade as 24-bit RGB, or null for no tint.</summary>
    public static uint? Tint(string? id, bool dark)
    {
        var color = FindTint(id);
        return color == null ? null : dark ? color.DarkRgb : color.LightRgb;
    }

    /// <summary>Determines whether the user has selected a custom material or a visible tint.</summary>
    public static bool IsCustomized(Preferences preferences) =>
        preferences.WindowMaterial != ThemeMaterial ||
        (preferences.WindowTintOpacity > 0 && preferences.WindowTint != NoTint);

    /// <summary>Resolves a saved tint ID against the current palette.</summary>
    private static WindowTintOption? FindTint(string? id) => Tints.FirstOrDefault(option => option.Id == id);
}
