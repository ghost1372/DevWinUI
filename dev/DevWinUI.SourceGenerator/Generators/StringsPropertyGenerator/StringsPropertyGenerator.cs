using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using SystemIO = global::System.IO;

namespace DevWinUI;

/// <summary>
/// Generates <c>Strings</c> constants from every default-language (en-US) resource file
/// (*.resw, or Resources*.json) added to <c>AdditionalFiles</c>.
/// <list type="bullet">
/// <item>Any number of files is supported, e.g. <c>MyControl\Strings\en-US\Resources.resw</c>,
/// <c>MyControl3\Strings\en-US\Error.resw</c>. By default all keys end up in the one partial <c>Strings</c> class.</item>
/// <item>Add <c>StringsClassName="MyControlStrings"</c> metadata to an AdditionalFiles item to generate
/// that file into its own class instead. Files that share a class name are merged into that class.</item>
/// <item>DEVGEN1003 (error): the same key is defined more than once in the same class.</item>
/// <item>DEVGEN1004 (warning): the same file is added for more than one language
/// (e.g. en-US and fa-IR). Only en-US is used to generate code.</item>
/// </list>
/// </summary>
[Generator]
internal sealed class StringsPropertyGenerator : IIncrementalGenerator
{
    private const string DefaultLanguage = "en-US";
    private const string ClassNameMetadataKey = "build_metadata.AdditionalFiles.StringsClassName";

    // en, fa, fa-IR, zh-Hans-CN ...
    private static readonly Regex LanguageFolderRegex =
        new("^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Initializes the generator and registers source output based on resource files.
    /// </summary>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Every resource file of any language (needed for the multi-language diagnostic).
        // The optional StringsClassName metadata of each AdditionalFiles item is read per file.
        var resourceFiles = context.AdditionalTextsProvider
            .Where(static af => TryParsePath(af.Path, out _, out _))
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Select(static (pair, _) =>
            {
                pair.Right.GetOptions(pair.Left).TryGetValue(ClassNameMetadataKey, out var className);
                return (File: pair.Left, ClassName: className);
            })
            .Collect();

        // Depend only on the assembly name instead of the whole Compilation,
        // so the output is not regenerated on every code edit.
        var assemblyName = context.CompilationProvider.Select(static (c, _) => c.AssemblyName);

        var buildProperties = context.AnalyzerConfigOptionsProvider
            .Select((provider, _) =>
            {
                provider.GlobalOptions.TryGetValue("build_property.ProjectDir", out var projectDir);
                provider.GlobalOptions.TryGetValue("build_property.RootNamespace", out var rootNamespace);
                provider.GlobalOptions.TryGetValue($"build_property.{Constants.StringsNamespace}", out var stringsNamespace);

                return (projectDir, rootNamespace, stringsNamespace);
            });

        var combined = resourceFiles
            .Combine(assemblyName)
            .Combine(buildProperties);

        context.RegisterSourceOutput(combined, (ctx, data) =>
        {
            var ((files, asmName), (projectDir, rootNamespace, stringsNamespace)) = data;

            Execute(ctx, files, asmName, stringsNamespace, projectDir, rootNamespace);
        });
    }

    /// <summary>
    /// Generates one source file per default-language resource file and reports diagnostics.
    /// </summary>
    private static void Execute(
        SourceProductionContext ctx,
        ImmutableArray<(AdditionalText File, string? ClassName)> files,
        string? assemblyName,
        string? @namespace,
        string? projectDir,
        string? rootNamespace)
    {
        if (files.IsDefaultOrEmpty)
            return;

        var projectNamespace = !string.IsNullOrEmpty(@namespace) ? @namespace!
            : !string.IsNullOrEmpty(rootNamespace) ? rootNamespace!
            : assemblyName ?? Constants.HelperNamespace;

        // 1) Build the model (ignore the same physical file being added twice).
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var resources = new List<ResourceFile>();

        foreach (var (file, requestedClassName) in files)
        {
            if (!seenPaths.Add(file.Path.Replace('\\', '/')))
                continue;

            if (!TryParsePath(file.Path, out var language, out var logicalKey))
                continue;

            var className = Constants.StringsClassName;
            var trimmed = requestedClassName?.Trim();
            if (!string.IsNullOrEmpty(trimmed))
            {
                if (SyntaxFacts.IsValidIdentifier(trimmed!))
                {
                    className = trimmed!;
                }
                else
                {
                    ctx.ReportDiagnostic(Diagnostic.Create(
                        Constants.DEVGEN1005,
                        CreateFileLocation(file.Path),
                        trimmed,
                        Constants.StringsClassName));
                }
            }

            resources.Add(new ResourceFile(
                file,
                MakeRelative(file.Path, projectDir),
                language,
                MakeRelative(logicalKey, projectDir),
                className));
        }

        var ordered = resources
            .OrderBy(r => r.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.RelativePath, StringComparer.Ordinal)
            .ToList();

        // 2) Same file (same path, only the language folder differs) added for several languages.
        foreach (var group in ordered.GroupBy(r => r.LogicalPath, StringComparer.OrdinalIgnoreCase))
        {
            if (group.Count() < 2)
                continue;

            var languages = string.Join(", ", group.Select(r => r.Language).OrderBy(l => l, StringComparer.OrdinalIgnoreCase));
            var anchor = group.OrderBy(r => r.IsDefault ? 0 : 1).First();

            ctx.ReportDiagnostic(Diagnostic.Create(
                Constants.DEVGEN1004,
                CreateFileLocation(anchor.Text.Path),
                group.Key,
                languages,
                DefaultLanguage));
        }

        // 3) Generate code from default-language files only, detecting duplicate keys within the same class.
        var definedKeys = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var resource in ordered.Where(r => r.IsDefault))
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();

            var sb = new StringBuilder(8000);
            _ = sb.AppendFullHeader($"//{resource.RelativePath}");
            _ = sb.AppendLine();
            _ = sb.AppendLine($"namespace {projectNamespace};");
            _ = sb.AppendLine();
            _ = sb.AppendLine($"/// <summary>");
            _ = sb.AppendLine($"/// Represents a collection of string resources used throughout the application.");
            _ = sb.AppendLine($"/// </summary>");
            _ = sb.AppendLine($"public sealed partial class {resource.ClassName}");
            _ = sb.AppendLine($"{{");

            foreach (var key in ReadAllKeys(resource.Text, ctx.CancellationToken))
            {
                var constantName = KeyNameValidator(key.Key);
                var definitionId = $"{resource.ClassName}.{constantName}";

                if (definedKeys.TryGetValue(definitionId, out var firstFile))
                {
                    // Skipped on purpose: emitting it again would only add a CS0102 compiler error.
                    ctx.ReportDiagnostic(Diagnostic.Create(
                        Constants.DEVGEN1003,
                        CreateFileLocation(resource.Text.Path),
                        constantName,
                        resource.RelativePath,
                        firstFile,
                        resource.ClassName));
                    continue;
                }

                definedKeys[definitionId] = resource.RelativePath;

                AddKey(
                    buffer: sb,
                    key: key.Key,
                    comment: key.Comment,
                    exampleValue: key.Value
                );
            }

            _ = sb.AppendLine($"}}");

            ctx.AddSource(
                $"{resource.ClassName}.{ToHintName(resource.RelativePath)}.g.cs",
                SourceText.From(sb.ToString(), Encoding.UTF8));
        }
    }

    /// <summary>
    /// Checks whether a path looks like a localization resource file and extracts its language and
    /// its "logical" path (the same path with the language folder removed).
    /// Layout: &lt;anything&gt;\&lt;language&gt;\&lt;file&gt;.resw, e.g. MyControl\Strings\fa-IR\Resources.resw.
    /// </summary>
    private static bool TryParsePath(string path, out string language, out string logicalPath)
    {
        language = string.Empty;
        logicalPath = string.Empty;

        var segments = path.Replace('\\', '/').Split('/');
        if (segments.Length < 2)
            return false;

        var fileName = segments[segments.Length - 1];
        var folder = segments[segments.Length - 2];
        var extension = SystemIO.Path.GetExtension(fileName);
        var isResw = extension.Equals(".resw", StringComparison.OrdinalIgnoreCase);

        if (folder.Equals(DefaultLanguage, StringComparison.OrdinalIgnoreCase))
        {
            var isResourcesJson = extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
                && fileName.StartsWith("Resources", StringComparison.OrdinalIgnoreCase);

            if (!isResw && !isResourcesJson)
                return false;
        }
        else if (!isResw || !LanguageFolderRegex.IsMatch(folder))
        {
            return false;
        }

        var logical = new List<string>(segments.Length - 1);
        for (var i = 0; i < segments.Length - 2; i++)
            logical.Add(segments[i]);
        logical.Add(fileName);

        language = folder;
        logicalPath = string.Join("/", logical);
        return true;
    }

    private static string MakeRelative(string path, string? projectDir)
    {
        if (projectDir is null || projectDir.Length == 0)
            return path.Replace('\\', '/');

        var normalizedPath = path.Replace('\\', '/');
        var normalizedDir = projectDir.Replace('\\', '/');

        return normalizedPath.StartsWith(normalizedDir, StringComparison.OrdinalIgnoreCase)
            ? normalizedPath.Substring(normalizedDir.Length)
            : normalizedPath;
    }

    private static Location CreateFileLocation(string path)
        => Location.Create(path, default(TextSpan), default(LinePositionSpan));

    /// <summary>
    /// Produces a unique, file-name safe hint name from the project relative path.
    /// </summary>
    private static string ToHintName(string relativePath)
    {
        var chars = relativePath.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '.' && chars[i] != '-')
                chars[i] = '_';
        }

        return new string(chars);
    }

    /// <summary>
    /// Adds a constant string key to the buffer with an optional comment.
    /// </summary>
    private static void AddKey(StringBuilder buffer, string key, string? comment = null, string? value = null, string? exampleValue = null, int tabPos = 1)
    {
        var tabString = Spacing(tabPos);

        if (comment is not null || exampleValue is not null)
        {
            _ = buffer.AppendLine();
            _ = buffer.AppendLine($"{tabString}/// <summary>");

            if (comment is not null)
                _ = buffer.AppendLine($@"{tabString}/// {comment}");

            _ = buffer.AppendLine($"{tabString}/// </summary>");

            if (exampleValue is not null)
            {
                _ = buffer.AppendLine($"{tabString}/// <remarks>");
                _ = buffer.AppendLine($"{tabString}/// e.g.: <b>{exampleValue}</b>");
                _ = buffer.AppendLine($"{tabString}/// </remarks>");
            }
        }

        _ = buffer.AppendLine($@"{tabString}public const string {KeyNameValidator(key)} = ""{value ?? key}"";");
    }

    /// <summary>
    /// Reads all keys from the provided file based on its extension.
    /// </summary>
    private static IEnumerable<ParserItem> ReadAllKeys(AdditionalText file, CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken)?.ToString();
        if (string.IsNullOrWhiteSpace(text))
            return [];

        return SystemIO.Path.GetExtension(file.Path).ToLowerInvariant() switch
        {
            ".resw" => ReswParser.GetKeys(text!),
            ".json" => JsonParser.GetKeys(text!),
            _ => []
        };
    }

    /// <summary>
    /// Validates and returns a valid C# identifier name for the given key.
    /// </summary>
    private static string KeyNameValidator(string key)
    {
        Span<char> resultSpan = key.Length <= 256 ? stackalloc char[key.Length] : new char[key.Length];
        var keySpan = key.AsSpan();

        for (var i = 0; i < keySpan.Length; i++)
        {
            resultSpan[i] = keySpan[i] switch
            {
                '+' => 'P',
                var c when char.IsLetterOrDigit(c) || c == '_' => c,
                _ => '_',
            };
        }

        return resultSpan.ToString();
    }

    internal static string Spacing(int n)
    {
        Span<char> spaces = stackalloc char[n * 4];
        spaces.Fill(' ');

        var sb = new StringBuilder(n * 4);
        foreach (var c in spaces)
            _ = sb.Append(c);

        return sb.ToString();
    }

    private sealed class ResourceFile
    {
        public ResourceFile(AdditionalText text, string relativePath, string language, string logicalPath, string className)
        {
            Text = text;
            RelativePath = relativePath;
            Language = language;
            LogicalPath = logicalPath;
            ClassName = className;
        }

        public AdditionalText Text { get; }

        /// <summary>Project relative path, e.g. MyControl/Strings/en-US/Resources.resw</summary>
        public string RelativePath { get; }

        /// <summary>Language folder name, e.g. en-US or fa-IR</summary>
        public string Language { get; }

        /// <summary>Project relative path without the language folder, e.g. MyControl/Strings/Resources.resw</summary>
        public string LogicalPath { get; }

        /// <summary>Class the constants are generated into (StringsClassName metadata, default Strings)</summary>
        public string ClassName { get; }

        public bool IsDefault => Language.Equals(DefaultLanguage, StringComparison.OrdinalIgnoreCase);
    }
}
