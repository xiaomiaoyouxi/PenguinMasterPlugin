using System.Reflection;
using Avalonia.Media;
using ClassIsland.Core;

namespace PenguinMaster.Services;

/// <summary>图标选择结果。Glyph 为 "default" 表示企鹅图标，"__local__" 表示本地图片。</summary>
public sealed record IconChoice(string Glyph, string FilePath = "")
{
    public static readonly IconChoice DefaultPenguin = new("default");
    public static readonly IconChoice LocalImage = new("__local__");
}

/// <summary>ClassIsland 官方图标条目。</summary>
public sealed record IconEntry(string Name, string Glyph, FontFamily FontFamily, string Source);

/// <summary>
/// ClassIsland 官方图标目录。
///
/// 接口来源：ClassIsland.Core 2.x 通过 IconsMappingGenerator 在
/// ClassIsland.Core.Icons 命名空间生成 FluentIcons / LucideIcons 常量池与
/// FluentIconKind / LucideIconKind 枚举，字体由 AppBase.FluentIconsFontFamily /
/// AppBase.LucideIconsFontFamily 提供。这里优先用反射读取这些官方常量，
/// 在旧版核心库未生成该类型时退回已核对的 FluentSystemIcons-Resizable 码位表。
/// </summary>
public static class ClassIslandIconCatalog
{
    public static FontFamily FluentFont => AppBase.FluentIconsFontFamily;
    public static FontFamily LucideFont => AppBase.LucideIconsFontFamily;
    private static readonly FontFamily LegacySegoeFont = new("Segoe Fluent Icons");

    /// <summary>
    /// v1.2.0 ~ v1.2.5 写入的旧版 Segoe Fluent Icons 码位。
    /// 这些码位与 ClassIsland FluentSystemIcons 码位一致时才能正确显示，
    /// 因此对历史配置保留原字体渲染，避免更新后图标错位或变空白。
    /// </summary>
    private static readonly Dictionary<string, string> LegacySegoeGlyphs = new()
    {
        ["\uE7BA"] = "警示", ["\uE823"] = "闹钟", ["\uE91C"] = "铃铛",
        ["\uE696"] = "信息", ["\uE73D"] = "成功", ["\uE711"] = "失败",
        ["\uE8A1"] = "书本", ["\uE734"] = "星光", ["\uE820"] = "雨伞",
        ["\uE44D"] = "苹果", ["\uE421"] = "篮球", ["\uE80F"] = "主页",
        ["\uE713"] = "设置", ["\uEB52"] = "心形", ["\uE8D6"] = "音乐",
        ["\uE818"] = "太阳", ["\uE708"] = "月亮", ["\uE913"] = "天气"
    };

    public static bool IsLegacyGlyph(string glyph) => LegacySegoeGlyphs.ContainsKey(glyph);

    /// <summary>按字形来源返回对应字体：历史配置用原 Segoe 字体，新配置用 ClassIsland 官方字体。</summary>
    public static FontFamily FontFor(string glyph) => IsLegacyGlyph(glyph) ? LegacySegoeFont : FluentFont;

    private static readonly Lazy<IReadOnlyList<IconEntry>> LazyEntries = new(BuildAll);
    public static IReadOnlyList<IconEntry> Entries => LazyEntries.Value;

    /// <summary>根据已保存的字形回查图标名称。</summary>
    public static string NameOf(string glyph, string? filePath = null)
    {
        if (!string.IsNullOrWhiteSpace(filePath)) return "本地图片";
        if (glyph == "default") return "企鹅大师";
        if (glyph == "__local__") return "本地图片";
        if (string.IsNullOrEmpty(glyph)) return "企鹅大师";
        if (LegacySegoeGlyphs.TryGetValue(glyph, out var legacyName)) return $"{legacyName}（旧版图标）";
        var found = Entries.FirstOrDefault(e => string.Equals(e.Glyph, glyph, StringComparison.Ordinal));
        return found is null ? "官方图标" : $"{found.Name}（{found.Source}）";
    }

    private static IReadOnlyList<IconEntry> BuildAll()
    {
        var result = new List<IconEntry>();
        var core = typeof(AppBase).Assembly;

        ReadGenerated(core, "ClassIsland.Core.Icons.FluentIcons", "ClassIsland.Core.Icons.FluentIconKind",
            FluentFont, "Fluent", result);
        ReadGenerated(core, "ClassIsland.Core.Icons.LucideIcons", "ClassIsland.Core.Icons.LucideIconKind",
            LucideFont, "Lucide", result);

        if (result.Count == 0)
        {
            foreach (var (name, glyph) in FallbackFluent)
                result.Add(new IconEntry(name, glyph, FluentFont, "Fluent"));
        }

        return result;
    }

    private static void ReadGenerated(Assembly core, string constType, string enumType,
        FontFamily font, string source, List<IconEntry> target)
    {
        try
        {
            var t = core.GetType(constType);
            if (t is not null)
            {
                foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (f.FieldType != typeof(string) || !f.IsLiteral) continue;
                    if (f.GetRawConstantValue() is not string glyph || glyph.Length == 0) continue;
                    target.Add(new IconEntry(Prettify(f.Name), glyph, font, source));
                }
            }
        }
        catch { /* 忽略旧版核心库差异 */ }

        if (target.Count > 0) return;

        try
        {
            var e = core.GetType(enumType);
            if (e is null || !e.IsEnum) return;
            foreach (var f in e.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var raw = f.GetRawConstantValue();
                if (raw is null) continue;
                var code = Convert.ToInt32(raw);
                if (code <= 0) continue;
                target.Add(new IconEntry(Prettify(f.Name), char.ConvertFromUtf32(code), font, source));
            }
        }
        catch { /* 忽略旧版核心库差异 */ }
    }

    private static string Prettify(string name)
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) sb.Append(' ');
            sb.Append(name[i]);
        }
        return sb.ToString();
    }

    /// <summary>已对照 ClassIsland.Core/Assets/Fonts/FluentSystemIcons-Resizable.json 核对的码位。</summary>
    private static readonly (string Name, string Glyph)[] FallbackFluent =
    {
        ("警示", "\uE40C"), ("闹钟", "\uE4C5"), ("时钟", "\uE4C3"), ("日历", "\uE303"),
        ("信息", "\uE22B"), ("成功", "\uE425"), ("失败", "\uE672"), ("书本", "\uE231"),
        ("星光", "\uE014"), ("手电", "\uE860"), ("设置", "\uE078"), ("常规设置", "\uE079"),
        ("太阳", "\uE2BB"), ("月亮", "\uE5CA"), ("云", "\uE4DB"), ("水滴", "\uE794"),
        ("表情", "\uE7DA"), ("微笑", "\uE7F2"), ("电池警告", "\uE1E4"), ("动物", "\uE058")
    };
}
