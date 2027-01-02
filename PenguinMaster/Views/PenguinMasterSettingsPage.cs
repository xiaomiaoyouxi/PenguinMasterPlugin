using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using PenguinMaster.Controls;
using PenguinMaster.Services;
using PenguinMaster.Settings;

namespace PenguinMaster.Views;

/// <summary>
/// 企鹅大师设置页：默认值、插件介绍、更新公告（可切换版本）、使用教程、联系作者。
/// </summary>
[SettingsPageInfo("penguinmaster.settings.main", "企鹅大师", "\uE079", "\uE079")]
public class PenguinMasterSettingsPage : SettingsPageBase
{
    private readonly PluginSettings _settings;
    private ComboBox _versionCombo = null!;
    private StackPanel _changelogPanel = null!;
    private int _lastAnimUnit = -1;

    // 更新公告数据（版本从新到旧，日期为对应版本的发布日期）
    private static readonly (string Version, string Date, string[] Items)[] Changelog =
    {
        ("1.2.11", "2027-01-02", new[]
        {
            "修复更新公告无法滚动的问题，并修正版本下拉快速定位到对应版本标题。"
        }),
        ("1.2.10", "2026-12-30", new[]
        {
            "设置页顶部宣传栏文案调整为「今日推荐」。"
        }),
        ("1.2.9", "2026-12-29", new[]
        {
            "设置页顶部新增官网宣传栏，提供「进入官网」与「立即下载」按钮。",
            "关闭应用与息屏改为插件原生执行，不再依赖 mshta 与外部脚本，修复功能无法实现的问题。"
        }),
        ("1.2.8", "2026-12-25", new[]
        {
            "更新公告为每个版本增加更新时间。"
        }),
        ("1.2.7", "2026-12-25", new[]
        {
            "兼容旧版已保存的官方图标：保留原字体渲染，更新后已有提醒的图标不会错位或消失。",
            "全部旧设置字段保持不变，自动化中已配置的高级提醒与计时任务无需重新设置。"
        }),
        ("1.2.6", "2026-12-25", new[]
        {
            "图标动画区块仅在「弹入弹出」「滑入滑出」时显示，设置页默认值同步该逻辑。",
            "缩小成图标改为三选一：无、弹入时缩小成图标、弹入和弹出时都缩小成小图标。",
            "图标库改用 ClassIsland 官方图标接口，支持搜索与本地图片。",
            "关闭应用与息屏改为原版 HTA 字节级内嵌并可见启动，修复脚本不执行的问题。"
        }),
        ("1.2.5", "2026-12-17", new[]
        {
            "修正圆圈动画仅在弹入弹出、滑入滑出时显示。",
            "修复圆圈动画与主界面躲避位置冲突导致的动画轨迹异常。",
            "延长提醒默认动画时长。",
            "关闭应用与息屏改为内联脚本直接执行，不再依赖 mshta；修复中文系统下电源设置解析失败。"
        }),
        ("1.2.4", "2026-12-16", new[]
        {
            "高级提醒设置改为「进入设置」按钮 + 独立设置窗口，缩短自动化面板。",
            "圆圈选项按特效显隐逻辑移入独立设置窗口。"
        }),
        ("1.2.3", "2026-12-16", new[]
        {
            "动画时长单位改为与数值同一行显示，毫秒用整数、秒用两位小数。"
        }),
        ("1.2.2", "2026-12-16", new[]
        {
            "精简插件简介与功能列表，去除多余说明。",
            "修复屏幕上方提醒未躲避主界面的问题。",
            "动画时长单位可自由选择毫秒或秒。",
            "关闭应用与息屏恢复原版强制置顶逻辑，修复不执行的问题。",
            "圆圈功能仅渐显渐出、打字机可用，圆圈落下后拉长显示内容。",
            "图标大小默认等于字体大小，可选本地图片或官方图标。",
            "修复距离上课监测在连堂与连续休息时误触发的问题。"
        }),
        ("1.2.1", "2026-12-15", new[]
        {
            "修复新建高级提醒未套用设置页默认值的问题。",
            "更新插件简介与功能列表，便于在插件市场按功能搜索。",
            "修复渐显渐出在多显示器下出现重影、提醒位置异常的问题。",
            "修复屏幕上方提醒位置过低的检测逻辑。",
            "高级提醒圆圈改为纯圆形，默认显示抠图后的企鹅图标，图标大小不超过字体大小。",
            "圆圈动画仅渐显渐出、弹入弹出可用，图标改为官方图标库选择。",
            "提醒文字始终上下居中。"
        }),
        ("1.1.9", "2026-12-15", new[]
        {
            "修复 HTA 编码不匹配（UTF-8 文件声明为 gb2312）导致关闭应用/息屏不执行的问题。",
            "修复高级提醒设置中 NumericUpDown 空值导致的崩溃。"
        }),
        ("1.1.8", "2026-12-15", new[]
        {
            "修复从旧版本无法更新到新版本的问题。",
            "设置页新增：修改高级提醒默认值、插件介绍、更新公告（可切换版本）、功能使用教程、联系作者（带复制按钮）。",
            "高级提醒新增出现/消失动画时长设置（毫秒，可小数）；打字机消失时逐字消失。",
            "弹入弹出改为「到位置→过冲→回弹」，与滑入滑出区分；新增弹入缩小圆圈+图标动画。"
        }),
        ("1.1.7", "2026-12-14", new[]
        {
            "弹入弹出特效改为从屏幕边缘进出；高级提醒新增字体选择与左右位置。",
            "修复提醒定位：动态探测主界面高度；修复 HTA 无法执行。",
            "新增自动化触发器：距离下课/上课还剩 N 秒；设置页初步建立。"
        }),
        ("1.1.6", "2026-12-10", new[]
        {
            "关闭/息屏 HTA 改回桌面希沃原版核心逻辑；新增高级提醒自动化。"
        }),
        ("1.1.4", "2026-12-09", new[]
        {
            "下课倒计时三项元素可分别设置颜色；修复旧配置倒计时误变 1 秒。"
        }),
        ("1.1.0", "2026-12-08", new[]
        {
            "高级计时可自由选择单位（秒/分/时）；新增立即关闭应用、立即息屏。"
        }),
        ("1.0.35", "2026-12-07", new[]
        {
            "关闭应用与息屏改用 HTA 执行；修复设置页无法加载。"
        }),
        ("1.0.34", "2026-12-01", new[]
        {
            "修复高级计时到点不执行：改为独立计时进程直接执行动作。"
        }),
        ("1.0.1", "2026-11-30", new[]
        {
            "兼容性修复与新图标。"
        }),
        ("1.0.0", "2026-11-30", new[]
        {
            "首个版本：下课倒计时组件、高级计时关闭应用、高级计时息屏。"
        })
    };

    public PenguinMasterSettingsPage()
    {
        _settings = PluginSettingsService.Current;

        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "修改默认值", Content = BuildDefaultsTab() });
        tabs.Items.Add(new TabItem { Header = "插件介绍", Content = BuildIntroTab() });
        tabs.Items.Add(new TabItem { Header = "更新公告", Content = BuildChangelogTab() });
        tabs.Items.Add(new TabItem { Header = "功能使用方法", Content = BuildGuideTab() });
        tabs.Items.Add(new TabItem { Header = "联系作者", Content = BuildContactTab() });

        var root = new DockPanel { LastChildFill = true };
        var banner = BuildPromoBanner();
        DockPanel.SetDock(banner, Dock.Top);
        root.Children.Add(banner);
        root.Children.Add(tabs);
        Content = root;
    }

    private const string OfficialSiteUrl = "https://penguin-master.pages.dev/";
    private const string OfficialDownloadUrl = "https://penguin-master.pages.dev/dl/setup.exe";

    private static Control BuildPromoBanner()
    {
        var left = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new TextBlock
        {
            Text = "今日推荐", FontSize = 16, FontWeight = FontWeight.SemiBold
        });
        left.Children.Add(new TextBlock
        {
            Text = "企鹅大师格式转换器 · 当前内容仅为推销广告，内容可能略有偏差~",
            FontSize = 12, Opacity = 0.8, TextWrapping = TextWrapping.Wrap
        });

        var siteBtn = new Button { Content = "进入官网", Width = 100, Height = 32 };
        siteBtn.Click += (_, _) => OpenUrl(OfficialSiteUrl);
        var downloadBtn = new Button { Content = "立即下载", Width = 100, Height = 32 };
        downloadBtn.Classes.Add("accent");
        downloadBtn.Click += (_, _) => OpenUrl(OfficialDownloadUrl);

        var right = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10,
            VerticalAlignment = VerticalAlignment.Center
        };
        right.Children.Add(siteBtn);
        right.Children.Add(downloadBtn);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        grid.Children.Add(left);
        grid.Children.Add(right);

        return new Border
        {
            Padding = new Thickness(16, 12),
            Margin = new Thickness(12, 12, 12, 4),
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromArgb(28, 0, 120, 212)),
            Child = grid
        };
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            try
            {
                Process.Start(new ProcessStartInfo("cmd", $"/c start \"\" \"{url}\"")
                {
                    UseShellExecute = false, CreateNoWindow = true
                });
            }
            catch { }
        }
    }

    private Control BuildDefaultsTab()
    {
        var scroll = new ScrollViewer();
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock
        {
            Text = "高级提醒默认值",
            FontSize = 16, FontWeight = FontWeight.SemiBold
        });

        var duration = Num(0.5m, 99m, 0.5m, "F1", _settings.ReminderDurationSeconds);
        panel.Children.Add(Row("提醒时间", duration));

        var initUnit = Math.Clamp(_settings.ReminderAnimTimeUnit, 0, 1);
        _lastAnimUnit = initUnit;

        // 数值框与单位下拉同一行，与「初始倒计时」的布局一致
        var showAnim = Num(0.02m, 10000m, 0.1m, AnimFmt(initUnit), AnimDisplay(_settings.ReminderShowAnimationMs, initUnit));
        var hideAnim = Num(0.02m, 10000m, 0.1m, AnimFmt(initUnit), AnimDisplay(_settings.ReminderHideAnimationMs, initUnit));
        var showUnit = new ComboBox { Width = 80, ItemsSource = new[] { "毫秒", "秒" }, SelectedIndex = initUnit };
        var hideUnit = new ComboBox { Width = 80, ItemsSource = new[] { "毫秒", "秒" }, SelectedIndex = initUnit };
        showAnim.Width = 120; hideAnim.Width = 120;

        void ApplyUnit(int newUnit)
        {
            if (newUnit == _lastAnimUnit) return;
            var showMs = AnimToMs(Clamp(showAnim.Value, 0.02, 10000, 400), _lastAnimUnit);
            var hideMs = AnimToMs(Clamp(hideAnim.Value, 0.02, 10000, 400), _lastAnimUnit);
            _lastAnimUnit = newUnit;
            showAnim.FormatString = AnimFmt(newUnit);
            hideAnim.FormatString = AnimFmt(newUnit);
            showAnim.Value = (decimal)AnimDisplay(showMs, newUnit);
            hideAnim.Value = (decimal)AnimDisplay(hideMs, newUnit);
        }
        showUnit.SelectionChanged += (_, _) =>
        {
            var u = Math.Clamp(showUnit.SelectedIndex, 0, 1);
            ApplyUnit(u);
            if (hideUnit.SelectedIndex != u) hideUnit.SelectedIndex = u;
        };
        hideUnit.SelectionChanged += (_, _) =>
        {
            var u = Math.Clamp(hideUnit.SelectedIndex, 0, 1);
            ApplyUnit(u);
            if (showUnit.SelectedIndex != u) showUnit.SelectedIndex = u;
        };
        panel.Children.Add(AnimRow("出现动画时长", showAnim, showUnit));
        panel.Children.Add(AnimRow("消失动画时长", hideAnim, hideUnit));

        var effect = new ComboBox
        {
            Width = 160,
            ItemsSource = new[] { "渐显渐出", "弹入弹出", "滑入滑出", "打字机" },
            SelectedIndex = Math.Clamp(_settings.ReminderEffect, 0, 3)
        };
        panel.Children.Add(Row("特效", effect));

        var bg = new ColorPicker { Width = 120, Color = _settings.ReminderBackgroundColor };
        panel.Children.Add(Row("背景颜色", bg));
        var fg = new ColorPicker { Width = 120, Color = _settings.ReminderTextColor };
        panel.Children.Add(Row("文字颜色", fg));

        var font = new ComboBox
        {
            Width = 200,
            ItemsSource = AdvancedReminderSettingsControl.Fonts.Select(f => f.Label).ToArray()
        };
        var fi = Array.FindIndex(AdvancedReminderSettingsControl.Fonts,
            f => f.Family == (_settings.ReminderFontFamily ?? ""));
        font.SelectedIndex = fi >= 0 ? fi : 0;
        panel.Children.Add(Row("字体", font));

        var fontSize = new Slider { Minimum = 12, Maximum = 72, Width = 220, Value = _settings.ReminderFontSize };
        panel.Children.Add(Row("字体大小", fontSize));

        var position = new ComboBox
        {
            Width = 200,
            ItemsSource = new[] { "屏幕上方", "屏幕下方", "屏幕左侧", "屏幕右侧" },
            SelectedIndex = Math.Clamp(_settings.ReminderPosition, 0, 3)
        };
        panel.Children.Add(Row("提醒位置", position));

        // 图标动画区块：仅选择「弹入弹出」或「滑入滑出」时显示
        var circlePanel = new StackPanel { Spacing = 8 };
        circlePanel.Children.Add(new TextBlock
        {
            Text = "图标动画", FontSize = 15, FontWeight = FontWeight.SemiBold,
            Margin = new Thickness(0, 10, 0, 2)
        });
        circlePanel.Children.Add(new TextBlock
        {
            Text = "仅弹入弹出、滑入滑出有效", FontSize = 12, Foreground = Brushes.Gray
        });

        var shrinkMode = new ComboBox
        {
            Width = 260,
            ItemsSource = new[] { "无", "弹入时缩小成图标", "弹入和弹出时都缩小成小图标" },
            SelectedIndex = _settings.ReminderShrinkOnExit ? 2 : (_settings.ReminderShrinkToCircle ? 1 : 0)
        };
        circlePanel.Children.Add(Row("何时缩小成图标", shrinkMode));

        var iconButton = new IconPickerButton();
        iconButton.SetChoice(new IconChoice(_settings.ReminderIconGlyph, _settings.ReminderIconFilePath));
        circlePanel.Children.Add(Row("图标", iconButton));

        var contentEffect = new ComboBox
        {
            Width = 160, ItemsSource = new[] { "打字机", "渐显渐出" },
            SelectedIndex = Math.Clamp(_settings.ReminderContentEffect, 0, 1)
        };
        circlePanel.Children.Add(Row("展开后内容效果", contentEffect));
        panel.Children.Add(circlePanel);

        void UpdateCircleVisibility()
        {
            circlePanel.IsVisible = effect.SelectedIndex == 1 || effect.SelectedIndex == 2;
        }
        effect.SelectionChanged += (_, _) => UpdateCircleVisibility();
        UpdateCircleVisibility();

        var status = new TextBlock { Foreground = Brushes.Gray, FontSize = 12 };
        var save = new Button { Content = "保存默认值", Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        save.Click += (_, _) =>
        {
            var unit = Math.Clamp(_lastAnimUnit, 0, 1);
            _settings.ReminderDurationSeconds = Clamp(duration.Value, .5, 99, 3);
            _settings.ReminderAnimTimeUnit = unit;
            _settings.ReminderShowAnimationMs = AnimToMs(Clamp(showAnim.Value, 0.02, 10000, 400), unit);
            _settings.ReminderHideAnimationMs = AnimToMs(Clamp(hideAnim.Value, 0.02, 10000, 400), unit);
            _settings.ReminderEffect = effect.SelectedIndex;
            _settings.ReminderBackgroundColor = bg.Color;
            _settings.ReminderTextColor = fg.Color;
            _settings.ReminderFontFamily = AdvancedReminderSettingsControl.Fonts[
                Math.Clamp(font.SelectedIndex, 0, AdvancedReminderSettingsControl.Fonts.Length - 1)].Family;
            _settings.ReminderFontSize = (int)Math.Round(fontSize.Value);
            _settings.ReminderPosition = position.SelectedIndex;
            var shrink = Math.Clamp(shrinkMode.SelectedIndex, 0, 2);
            _settings.ReminderShrinkToCircle = shrink >= 1;
            _settings.ReminderShrinkOnExit = shrink >= 2;
            _settings.ReminderIconGlyph = iconButton.Choice.Glyph;
            _settings.ReminderIconFilePath = iconButton.Choice.FilePath;
            _settings.ReminderIconSize = (int)Math.Round(fontSize.Value);
            _settings.ReminderContentEffect = contentEffect.SelectedIndex;
            PluginSettingsService.Save(_settings);
            status.Text = "已保存默认值。";
        };
        panel.Children.Add(save);
        panel.Children.Add(status);

        scroll.Content = panel;
        return scroll;
    }

    private static Control BuildIntroTab()
    {
        var scroll = new ScrollViewer();
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock
        {
            Text = "企鹅大师 ClassIsland 超级插件", FontSize = 20, FontWeight = FontWeight.SemiBold
        });
        panel.Children.Add(Para("面向教室希沃白板的 ClassIsland 多功能插件。下课上课倒计时组件，按课表自动计算。高级计时自动关闭应用与真正息屏。高级提醒支持文本、字体、颜色、动画特效与屏幕位置自定义。监测触发器支持距离下课或上课若干秒。立即关闭应用。立即息屏。"));
        panel.Children.Add(Section("功能"));
        panel.Children.Add(Para("• 下课倒计时组件"));
        panel.Children.Add(Para("• 上课倒计时组件"));
        panel.Children.Add(Para("• 高级计时关闭应用"));
        panel.Children.Add(Para("• 高级计时息屏"));
        panel.Children.Add(Para("• 高级计时关闭应用并息屏"));
        panel.Children.Add(Para("• 立即关闭应用"));
        panel.Children.Add(Para("• 立即息屏"));
        panel.Children.Add(Para("• 高级提醒"));
        panel.Children.Add(Para("• 距离下课监测触发器"));
        panel.Children.Add(Para("• 距离上课监测触发器"));
        scroll.Content = panel;
        return scroll;
    }

    private ScrollViewer? _changelogScroll;
    private readonly List<Control> _changelogHeaders = new();

    private Control BuildChangelogTab()
    {
        // 用 Grid 的 Auto,* 两行约束滚动区高度：垂直 StackPanel 会按无限高度测量子元素，
        // 导致 ScrollViewer 被撑到全文高度而无法滚动。
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Margin = new Thickness(12)
        };
        _versionCombo = new ComboBox
        {
            Width = 180,
            ItemsSource = Changelog.Select(c => "v" + c.Version).ToArray(),
            SelectedIndex = 0
        };
        _versionCombo.SelectionChanged += (_, _) =>
        {
            // 版本切换仅用于快速定位：滚动到对应版本标题
            var idx = Math.Clamp(_versionCombo.SelectedIndex, 0, _changelogHeaders.Count - 1);
            if (idx < 0) return;
            var header = _changelogHeaders[idx];
            Dispatcher.UIThread.Post(() =>
            {
                if (_changelogScroll is null) return;
                _changelogScroll.Offset = new Vector(_changelogScroll.Offset.X, Math.Max(0, header.Bounds.Top));
            });
        };
        var topBar = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 0, 0, 10),
            Children = { new TextBlock { Text = "快速定位：", VerticalAlignment = VerticalAlignment.Center }, _versionCombo }
        };
        Grid.SetRow(topBar, 0);
        root.Children.Add(topBar);

        _changelogPanel = new StackPanel { Spacing = 6 };
        _changelogScroll = new ScrollViewer
        {
            Content = _changelogPanel
        };
        Grid.SetRow(_changelogScroll, 1);
        root.Children.Add(_changelogScroll);
        RenderChangelog();
        return root;
    }

    private void RenderChangelog()
    {
        if (_changelogPanel is null) return;
        _changelogPanel.Children.Clear();
        _changelogHeaders.Clear();
        // 从新到旧列出所有版本；每个版本一个标题 + 若干条目
        foreach (var (version, date, items) in Changelog)
        {
            var header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Margin = new Thickness(0, 10, 0, 2),
                Children =
                {
                    new TextBlock
                    {
                        Text = "v" + version, FontSize = 17, FontWeight = FontWeight.SemiBold,
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    new TextBlock
                    {
                        Text = date, FontSize = 12, Opacity = 0.75,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            };
            _changelogHeaders.Add(header);
            _changelogPanel.Children.Add(header);
            foreach (var item in items)
                _changelogPanel.Children.Add(Para("• " + item));
        }
    }

    private static Control BuildGuideTab()
    {
        var scroll = new ScrollViewer();
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
        panel.Children.Add(Section("下课倒计时组件"));
        panel.Children.Add(Para("添加「下课倒计时」组件后，自动读取当前课表：上课中显示距离下课，课间显示距离上课。可在组件设置中调整格式、显示内容、颜色与进度条。"));
        panel.Children.Add(Section("高级计时自动化"));
        panel.Children.Add(Para("在自动化中添加「高级计时关闭应用 / 息屏 / 关闭应用并息屏」，设置倒计时（可秒/分/时）。到点后显示倒计时窗口，可点「已阅」收起、延迟或取消。"));
        panel.Children.Add(Section("立即行动"));
        panel.Children.Add(Para("在自动化中添加「立即关闭应用」或「立即息屏」，触发后无需等待直接执行。"));
        panel.Children.Add(Section("高级提醒"));
        panel.Children.Add(Para("添加「高级提醒」行动，设置文本、时长、动画时长、特效、颜色、字体、位置等。默认值可在「修改默认值」中统一调整。"));
        panel.Children.Add(Section("监测触发器"));
        panel.Children.Add(Para("在自动化最上方的触发器中选择「距离下课还剩__秒」或「距离上课还剩__秒」，填入秒数。当课表剩余时间达到该阈值时自动触发后续行动。"));
        panel.Children.Add(Section("注意事项"));
        panel.Children.Add(Para("息屏功能通过临时修改电源计划并立即请求显示器休眠实现；关闭应用与息屏由插件原生执行，无需外部脚本。若执行异常，可查看 %TEMP%\\penguinmaster_actions.log 日志定位。"));
        scroll.Content = panel;
        return scroll;
    }

    private static Control BuildContactTab()
    {
        var scroll = new ScrollViewer();
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock { Text = "联系作者", FontSize = 18, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(Para("如有问题、建议或反馈，可通过以下方式联系作者："));
        panel.Children.Add(CopyRow("QQ", "3172357291"));
        panel.Children.Add(CopyRow("邮箱 1", "3172357291@qq.com"));
        panel.Children.Add(CopyRow("邮箱 2", "shenyihengqqcom@qq.com"));
        panel.Children.Add(CopyRow("邮箱 3", "shengyiheng@foxmail.com"));
        scroll.Content = panel;
        return scroll;
    }

    private static Control CopyRow(string label, string value)
    {
        var text = new TextBlock { Text = value, VerticalAlignment = VerticalAlignment.Center, MinWidth = 240 };
        var tip = new TextBlock { Text = "", Foreground = Brushes.Green, VerticalAlignment = VerticalAlignment.Center };
        var btn = new Button { Content = "复制", Width = 70 };
        btn.Click += async (s, _) =>
        {
            try
            {
                if (s is not Control control) return;
                var clipboard = TopLevel.GetTopLevel(control)?.Clipboard;
                if (clipboard is null) { tip.Text = "复制失败"; return; }
                await clipboard.SetTextAsync(value);
                tip.Text = "已复制";
            }
            catch { tip.Text = "复制失败"; }
        };
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 4)
        };
        row.Children.Add(new TextBlock { Text = label + "：", Width = 70, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(text);
        row.Children.Add(btn);
        row.Children.Add(tip);
        return row;
    }

    private static TextBlock Section(string title) => new()
    {
        Text = title, FontSize = 15, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0)
    };

    private static TextBlock Para(string text) => new()
    {
        Text = text, FontSize = 14, TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 2, 0, 0)
        // 不指定 Foreground：继承主题默认文字颜色，浅色/深色主题下均清晰可见
    };

    private static NumericUpDown Num(decimal min, decimal max, decimal inc, string? fmt, double current)
    {
        var n = new NumericUpDown
        {
            Minimum = min, Maximum = max, Increment = inc, Width = 120,
            Value = (decimal)Math.Clamp(current, (double)min, (double)max)
        };
        // 低版本 Avalonia 不接受 null FormatString
        if (!string.IsNullOrEmpty(fmt)) n.FormatString = fmt;
        return n;
    }

    private static Control Row(string label, Control control)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4)
        };
        panel.Children.Add(new TextBlock { Text = label, Width = 190, VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(control);
        return panel;
    }

    private static double Clamp(decimal? v, double min, double max, double fallback) =>
        v is null ? fallback : Math.Clamp((double)v.Value, min, max);

    private static double AnimDisplay(double ms, int unit) => unit == 1 ? ms / 1000.0 : ms;
    private static double AnimToMs(double value, int unit) => unit == 1 ? value * 1000.0 : value;

    // 毫秒用整数显示，秒用两位小数
    private static string AnimFmt(int unit) => unit == 1 ? "F2" : "F0";

    private static Control AnimRow(string label, Control number, Control unit)
    {
        var box = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        box.Children.Add(number);
        box.Children.Add(unit);
        return Row(label, box);
    }
}
