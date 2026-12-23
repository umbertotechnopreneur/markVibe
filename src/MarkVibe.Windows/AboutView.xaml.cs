/* VBWR B
 * Project: MarkVibe | Creator: Umberto Giacobbi
 * Created with AI: OpenAI Codex; localized product, author and diagnostic actions
 * Copyright (c) 2026 Umberto Giacobbi | License: MIT (see LICENSE)
 * VBWR E */
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Tools.Widgets;
using Windows.ApplicationModel.DataTransfer;
using static MarkVibe.Core.UiStrings;

namespace MarkVibe.Windows;

/// <summary>Displays product information, publication links and optional support actions.</summary>
public sealed partial class AboutView : UserControl
{
    private readonly Button _create = new();
    private readonly Button _draft = new();
    private readonly string _version = WindowsPublication.Version();
    private VibeWareDiagnostics.SupportPreview? _preview;
    private string? _archive;

    /// <summary>Uses the host's diagnostic policy and the current display language.</summary>
    internal AboutView(bool allowDiagnostics)
    {
        InitializeComponent();
        var package = WindowsPublication.PackageVersion();
        VersionLabel.Text = package is not null && package != _version
            ? T("App version") + " " + _version + "\n" + T("Package version") + " " + package
            : T("Version") + " " + _version;
        CopyVersionButton.Content = T("Copy version");
        AutomationProperties.SetName(CopyVersionButton, T("Copy version") + " " + _version);
        CopyVersionButton.IsEnabled = _version != T("Development");
        Purpose.Text = T("I built MarkVibe to read local Markdown, explore links between documents, and make the workspace my own.");
        Responsibility.Text = T("I created this software with AI assistance. I define its purpose, guide the implementation, and take responsibility for checking functionality, performance, and security.");
        Details.SizeChanged += ArrangeDetails;
        SupportTitle.Text = T("Support diagnostics");
        SupportDescription.Text = T("Preview a sample from each filtered log before saving up to seven days of diagnostics.");
        PreviewButton.Content = T("Preview logs");
        PreviewButton.IsEnabled = allowDiagnostics;
        Support.Visibility = allowDiagnostics ? Visibility.Visible : Visibility.Collapsed;
        if (!allowDiagnostics) Grid.SetColumnSpan(ProductDetails, 2);
        _create.Content = T("Create log ZIP");
        _draft.Content = T("Open email draft…");
        AutomationProperties.SetAutomationId(_create, "AboutSaveZip");
        AutomationProperties.SetAutomationId(_draft, "AboutOpenDraft");
        _create.IsEnabled = _draft.IsEnabled = false;
        _create.Click += PrepareDiagnostics;
        _draft.Click += PrepareDiagnostics;
        var actions = new NativeWrapPanel { Spacing = 8 };
        actions.Children.Add(_create);
        actions.Children.Add(_draft);
        SupportActions.Children.Add(actions);
        Status.Text = T("The log ZIP is not sent automatically.");

        Motto.Text = T("Human intent, AI execution, and plenty of tokens");
        ManifestoBadge.NavigateUri = new Uri(WindowsPublication.Manifesto);
        var manifesto = T("Participates in VibeWare. Read the manifesto");
        AutomationProperties.SetName(ManifestoBadge, manifesto);
        ToolTipService.SetToolTip(ManifestoBadge, manifesto);
        var links = new NativeWrapPanel { Spacing = 6 };
        links.Children.Add(Link("umbertogiacobbi.biz", WindowsPublication.Author));
        links.Children.Add(Link(T("MarkVibe on GitHub"), WindowsPublication.Repository));
        links.Children.Add(Link("VibeKit", WindowsPublication.SuiteRepository));
        links.Children.Add(Link(T("VibeWare on GitHub"), WindowsPublication.Initiative));
        links.Children.Add(Link(T("MIT license"), WindowsPublication.Repository + "/blob/main/LICENSE"));
        links.Children.Add(Link(T("Terms"), WindowsPublication.Author + "/terms/"));
        links.Children.Add(Link(T("Privacy"), WindowsPublication.Author + "/privacy/"));
        PublicationLinks.Children.Add(links);
    }

    /// <summary>Keeps support below the product when the dialog is narrow.</summary>
    private void ArrangeDetails(object sender, SizeChangedEventArgs args)
    {
        var compact = args.NewSize.Width < 620;
        if (compact == (Grid.GetRow(Support) == 1))
        {
            return;
        }
        Details.ColumnDefinitions[1].Width = compact ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        Details.ColumnSpacing = compact ? 0 : 22;
        Details.RowSpacing = compact ? 16 : 0;
        Grid.SetColumn(Support, compact ? 0 : 1);
        Grid.SetRow(Support, compact ? 1 : 0);
        Support.BorderThickness = compact ? new Thickness(0, 1, 0, 0) : new Thickness(1, 0, 0, 0);
    }

    /// <summary>Copies only the build number. Keep a selectable fallback if the clipboard is unavailable.</summary>
    private void CopyVersion(object sender, RoutedEventArgs args)
    {
        CopyStatus.Visibility = Visibility.Visible;
        try
        {
            var data = new DataPackage();
            data.SetText(_version);
            Clipboard.SetContent(data);
            Clipboard.Flush();
            CopyStatus.Text = T("Version copied.");
        }
        catch (Exception error)
        {
            DesktopLog.Error("about.clipboard", error);
            CopyStatus.Text = T("Copy manually") + "  " + _version;
        }
    }

    /// <summary>Separates the in-memory preview, explicit save and optional draft.</summary>
    private async void PrepareDiagnostics(object sender, RoutedEventArgs args)
    {
        if (!PreviewButton.IsEnabled) return;
        PreviewButton.IsEnabled = _create.IsEnabled = _draft.IsEnabled = false;
        try
        {
            if (ReferenceEquals(sender, PreviewButton))
            {
                _archive = null;
                _preview = null;
                PreviewText.Visibility = Visibility.Collapsed;
                Status.Text = T("Preview") + "…";
                var snapshot = await Task.Run(DesktopLog.PreviewSupportArchive);
                if (!IsLoaded) return;
                _preview = snapshot;
                PreviewText.Text = snapshot.Sample;
                PreviewText.Visibility = Visibility.Visible;
                Status.Text = snapshot.Path + "\n" + T("The log ZIP is not sent automatically.");
                return;
            }
            if (ReferenceEquals(sender, _create) && _preview is { } reviewed)
            {
                Status.Text = T("Creating log ZIP…");
                var saved = await Task.Run(() => VibeWareDiagnostics.SaveSupportArchive(reviewed));
                if (!IsLoaded) return;
                _preview = null;
                _archive = saved;
                Status.Text = saved;
                VibeWareDiagnostics.RevealArchive(saved);
                return;
            }
            if (!ReferenceEquals(sender, _draft) || _archive is not { } path || !System.IO.File.Exists(path))
            {
                _archive = null;
                Status.Text = T("Could not prepare diagnostics.");
                return;
            }
            var result = await Task.Run(() => VibeWareDiagnostics.OpenEmailDraft("MarkVibe", path));
            if (!IsLoaded)
            {
                return;
            }
            Status.Text = result switch
            {
                SupportEmailResult.ManualAttachment => T("Attach this ZIP to the draft.") + "\n" + path,
                SupportEmailResult.NoEmailApp => T("No email app opened.") + "\n" + path,
                _ => path
            };
        }
        catch (Exception error)
        {
            DesktopLog.Error("about.diagnostics", error);
            if (IsLoaded)
            {
                Status.Text = T("Could not prepare diagnostics.") + "\n" + _archive;
            }
        }
        finally
        {
            if (IsLoaded)
            {
                PreviewButton.IsEnabled = true;
                _create.IsEnabled = _preview is not null;
                _draft.IsEnabled = _archive is not null;
            }
        }
    }

    /// <summary>Creates a keyboard-accessible link with a wrapping label.</summary>
    private static HyperlinkButton Link(string text, string url) => new()
    {
        Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = WindowsThemeResources.Size("UiTextSize13") },
        Padding = new Thickness(2, 4, 2, 4),
        NavigateUri = new Uri(url)
    };
}
