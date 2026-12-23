/* VBWR B
 * Project: MarkVibe | Creator: Umberto Giacobbi
 * Created with AI: OpenAI Codex; native single-choice palette for window tints
 * Human guidance: use individually named circular color swatches
 * Copyright (c) 2026 Umberto Giacobbi | License: MIT (see LICENSE)
 * VBWR E */
using MarkVibe.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;
using static MarkVibe.Core.UiStrings;

namespace MarkVibe.Windows;

/// <summary>Displays the tint palette with native selection and theme-specific color samples.</summary>
internal sealed class WindowsWindowTintPicker : GridView
{
    private readonly Dictionary<string, GridViewItem> _items = new(StringComparer.Ordinal);
    private readonly List<(string Id, SolidColorBrush Fill)> _swatches = [];
    private readonly SolidColorBrush _outline = new();

    /// <summary>Creates a single-choice gallery with an explicit uncolored option.</summary>
    public WindowsWindowTintPicker(string current)
    {
        SelectionMode = ListViewSelectionMode.Single;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        ScrollViewer.SetVerticalScrollMode(this, ScrollMode.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(this, ScrollBarVisibility.Disabled);
        AutomationProperties.SetName(this, T("Background color"));
        AutomationProperties.SetAutomationId(this, "WindowTintPalette");
        AddSwatch(WindowBackground.NoTint, "No tint");
        foreach (var option in WindowBackground.Tints)
        {
            AddSwatch(option.Id, option.Label);
        }
        SelectTint(current);
        ActualThemeChanged += OnThemeChanged;
        ApplyColors();
    }

    /// <summary>Projects the persisted selection or reset value onto its native item.</summary>
    public void SelectTint(string id) => SelectedItem = _items[WindowBackground.NormalizeTint(id)];

    /// <summary>Adds a named circular sample with its visible caption and accessible selection target.</summary>
    private void AddSwatch(string id, string label)
    {
        var name = T(label);
        var fill = new SolidColorBrush();
        var sample = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        sample.Children.Add(new Ellipse
        {
            Width = 23, Height = 23, Fill = fill, Stroke = _outline, StrokeThickness = 1,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        sample.Children.Add(new TextBlock
        {
            Text = name, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
            FontSize = (double)Application.Current.Resources["UiTextSize11"]
        });
        var item = new GridViewItem
        {
            Content = sample, Tag = id, Width = 64, MinHeight = 48, Padding = new Thickness(3),
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        AutomationProperties.SetName(item, name);
        AutomationProperties.SetAutomationId(item, $"WindowTint-{id}");
        ToolTipService.SetToolTip(item, name);
        Items.Add(item);
        _items.Add(id, item);
        _swatches.Add((id, fill));
    }

    /// <summary>Updates the samples when the window resolves to a different theme.</summary>
    private void OnThemeChanged(FrameworkElement sender, object args) => ApplyColors();

    /// <summary>Shows the shades that the application currently uses and keeps the clear sample outlined.</summary>
    private void ApplyColors()
    {
        var dark = ActualTheme == ElementTheme.Dark;
        var edge = dark ? (byte)255 : (byte)0;
        _outline.Color = Color.FromArgb(100, edge, edge, edge);
        foreach (var (id, fill) in _swatches)
        {
            fill.Color = WindowBackground.Tint(id, dark) is uint rgb
                ? Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)
                : Microsoft.UI.Colors.Transparent;
        }
    }
}
