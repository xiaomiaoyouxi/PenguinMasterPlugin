using Avalonia;
using Avalonia.Controls;
using ToolTip = Avalonia.Controls.ToolTip;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using PenguinMaster.Services;

namespace PenguinMaster.Controls;

/// <summary>
/// ClassIsland 官方图标选择器：显示真实图标、支持按名称搜索、可选企鹅默认图标或本地图片。
/// 图标字体与字形均来自 ClassIsland.Core 的图标接口（AppBase.FluentIconsFontFamily /
/// ClassIsland.Core.Icons.FluentIcons）。
/// </summary>
public sealed class IconPickerWindow : Window
{
    private readonly WrapPanel _grid = new() { Margin = new Thickness(8) };
    private readonly TextBlock _count = new() { FontSize = 12, Foreground = Brushes.Gray, Margin = new Thickness(8, 2) };
    private readonly Action<IconChoice> _onPicked;

    public IconPickerWindow(IconChoice current, Action<IconChoice> onPicked)
    {
        _onPicked = onPicked;
        Title = "选择 ClassIsland 图标";
        Width = 600;
        Height = 560;
        MinWidth = 420;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var search = new TextBox { Watermark = "搜索图标名称，例如 Alert / Clock / 设置…", Margin = new Thickness(8, 8, 8, 4) };
        search.TextChanged += (_, _) => Render(search.Text ?? string.Empty);

        var cancel = new Button { Content = "取消", Width = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(8) };
        cancel.Click += (_, _) => Close();

        var dock = new DockPanel { LastChildFill = true };
        dock.Children.Add(cancel);
        DockPanel.SetDock(cancel, Dock.Bottom);
        dock.Children.Add(_count);
        DockPanel.SetDock(_count, Dock.Bottom);
        dock.Children.Add(search);
        DockPanel.SetDock(search, Dock.Top);
        dock.Children.Add(new ScrollViewer { Content = _grid });
        Content = dock;

        Render(string.Empty);
    }

    private void Render(string query)
    {
        _grid.Children.Clear();
        var q = query.Trim();

        _grid.Children.Add(MakeTile("企鹅大师", "\uE079", ClassIslandIconCatalog.FluentFont, "默认企鹅图标", IconChoice.DefaultPenguin));
        _grid.Children.Add(MakeTile("本地图片", "\uE723", ClassIslandIconCatalog.FluentFont, "从本机选择图片", IconChoice.LocalImage));

        var entries = ClassIslandIconCatalog.Entries;
        var matched = string.IsNullOrWhiteSpace(q)
            ? entries
            : entries.Where(e => e.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                                 e.Source.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(e.Glyph, q, StringComparison.Ordinal)).ToList();

        _count.Text = $"共 {matched.Count} 个图标" + (matched.Count > 400 ? "（仅显示前 400 个，请输入关键词缩小范围）" : "");
        foreach (var e in matched.Take(400))
        {
            _grid.Children.Add(MakeTile(e.Name, e.Glyph, e.FontFamily, e.Name, new IconChoice(e.Glyph), e.Source));
        }
    }

    private Button MakeTile(string label, string glyph, FontFamily font, string tip, IconChoice choice, string? source = null)
    {
        var text = new TextBlock
        {
            Text = glyph,
            FontFamily = font,
            FontSize = 22,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var btn = new Button
        {
            Width = 52,
            Height = 52,
            Margin = new Thickness(2),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = text,
            Tag = label
        };
        ToolTip.SetTip(btn, source is null ? tip : $"{label} · {source}");
        btn.Click += async (_, _) =>
        {
            if (choice == IconChoice.LocalImage)
            {
                var picked = await PickLocalIconAsync(this);
                if (picked is null) return;
                _onPicked(picked);
                Close();
                return;
            }
            _onPicked(choice);
            Close();
        };
        return btn;
    }

    /// <summary>弹出本地图片选择框。</summary>
    public static async Task<IconChoice?> PickLocalIconAsync(Control owner)
    {
        try
        {
            var top = TopLevel.GetTopLevel(owner);
            if (top?.StorageProvider is null) return null;
            var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "选择本地图标",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("图片")
                    {
                        Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.gif" }
                    }
                }
            });
            if (files.Count == 0) return null;
            return new IconChoice(string.Empty, files[0].TryGetLocalPath() ?? string.Empty);
        }
        catch
        {
            return null;
        }
    }
}

/// <summary>可复用的图标选择按钮，显示当前图标及名称，点击打开官方图标选择器。</summary>
public sealed class IconPickerButton : Button
{
    private readonly TextBlock _glyph = new()
    {
        Width = 24,
        FontSize = 18,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBlock _label = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly StackPanel _content = new() { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };

    public IconChoice Choice { get; private set; } = IconChoice.DefaultPenguin;
    public event Action<IconChoice>? ChoiceChanged;

    public IconPickerButton()
    {
        Width = 260;
        _content.Children.Add(_glyph);
        _content.Children.Add(_label);
        Content = _content;
        SetChoice(IconChoice.DefaultPenguin);
        Click += async (_, _) =>
        {
            var owner = TopLevel.GetTopLevel(this) as Window;
            var window = new IconPickerWindow(Choice, c =>
            {
                SetChoice(c);
                ChoiceChanged?.Invoke(c);
            });
            if (owner is not null)
                await window.ShowDialog(owner);
            else
                window.Show();
        };
    }

    public void SetChoice(IconChoice choice)
    {
        Choice = choice;
        if (!string.IsNullOrWhiteSpace(choice.FilePath))
        {
            _glyph.Text = "\uE723";
            _glyph.FontFamily = ClassIslandIconCatalog.FluentFont;
            _label.Text = Path.GetFileName(choice.FilePath);
            ToolTip.SetTip(this, choice.FilePath);
            return;
        }
        var glyph = string.IsNullOrEmpty(choice.Glyph) ? "default" : choice.Glyph;
        if (glyph == "default")
        {
            _glyph.Text = "\uE079";
            _glyph.FontFamily = ClassIslandIconCatalog.FluentFont;
            _label.Text = "企鹅大师";
        }
        else if (glyph == "__local__")
        {
            _glyph.Text = "\uE723";
            _glyph.FontFamily = ClassIslandIconCatalog.FluentFont;
            _label.Text = "本地图片…";
        }
        else
        {
            _glyph.Text = glyph;
            _glyph.FontFamily = ClassIslandIconCatalog.FontFor(glyph);
            _label.Text = ClassIslandIconCatalog.NameOf(glyph);
        }
        ToolTip.SetTip(this, _label.Text);
    }
}
