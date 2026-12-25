using System.Text.RegularExpressions;

namespace WindPower.Tests;

/// <summary>One argument of a hook, such as "ref int genRowSum". The type is written short, with any using alias filled in.</summary>
internal sealed record HookParameter(string Name, string Type, bool IsByRef);

/// <summary>One hook: the game class and method it goes on, the overload it picks (null when it names none), and its own arguments.</summary>
internal sealed record ModHook(string Type, string Method, IReadOnlyList<string>? Overload, IReadOnlyList<HookParameter> Parameters);

/// <summary>
/// Reads the mod's hooks from its source. Every hook goes in through one line of
/// PatchKit.Patch(typeof(Hooks), typeof(GameClass), "Method", ..., postfix: nameof(Hook)). One placed any other way
/// comes back as unread, so the tests fail instead of missing it.
/// </summary>
internal static class ModHooks
{
    private static readonly Regex Hook = new(@"\.Patch\(typeof\(\w+\), typeof\((?<type>\w+)\), ""(?<method>\w+)""(?:, new\[\] \{(?<overload>[^}]*)\})?, (?:prefix|postfix): nameof\((?<hook>\w+)\)(?:, consequence: \w+)?\)");
    private static readonly Regex AnyHook = new(@"\.Patch(?:OrThrow)?\(|\.PatchAll\(|\[HarmonyPatch");
    private static readonly Regex Alias = new(@"^using (?<alias>\w+) = (?<name>[^;]+);", RegexOptions.Multiline);
    private static readonly Regex CommentLine = new(@"^\s*//.*$", RegexOptions.Multiline);
    private static readonly Regex TypeOf = new(@"typeof\((\w+)\)");
    private static readonly Regex Namespace = new(@"\b\w+\.");

    public static (List<ModHook> Hooks, List<string> Unread) InMod()
    {
        var hooks = new List<ModHook>();
        var unread = new List<string>();

        foreach (var path in Directory.EnumerateFiles(Repo.Above("src", "WindPower", "Adapters"), "*.cs").Append(Repo.Above("src", "WindPower", "Plugin.cs")))
        {
            var (fileHooks, fileUnread) = In(File.ReadAllText(path));

            hooks.AddRange(fileHooks);
            unread.AddRange(fileUnread.Select(line => Path.GetFileName(path) + ": " + line));
        }

        return (hooks, unread);
    }

    public static (List<ModHook> Hooks, List<string> Unread) In(string source)
    {
        var code = CommentLine.Replace(source, "");
        var placed = Hook.Matches(code).ToList();
        var read = placed.Select(match => match.Index).ToHashSet();
        var unread = AnyHook.Matches(code).Where(match => !read.Contains(match.Index)).Select(match => code[match.Index..].Split('\n')[0]).ToList();
        var aliases = Alias.Matches(code).ToDictionary(match => match.Groups["alias"].Value, match => match.Groups["name"].Value);

        var hooks = placed.Select(match => new ModHook(
            match.Groups["type"].Value,
            match.Groups["method"].Value,
            match.Groups["overload"].Success ? TypeOf.Matches(match.Groups["overload"].Value).Select(type => type.Groups[1].Value).ToList() : null,
            Parameters(code, match.Groups["hook"].Value, aliases))).ToList();

        return (hooks, unread);
    }

    private static List<HookParameter> Parameters(string code, string hook, IReadOnlyDictionary<string, string> aliases)
    {
        var list = Regex.Match(code, @"static (?:void|bool) " + hook + @"\((?<list>[^)]*)\)");

        if (!list.Success) throw new InvalidOperationException($"no hook method {hook}");

        return list.Groups["list"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(text =>
        {
            var words = text.Split(' ');
            var type = words[^2].TrimEnd('?');

            return new HookParameter(words[^1], Namespace.Replace(aliases.GetValueOrDefault(type, type), ""), words[0] == "ref");
        }).ToList();
    }
}
