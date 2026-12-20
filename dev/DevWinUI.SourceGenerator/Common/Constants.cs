using Microsoft.CodeAnalysis;

namespace DevWinUI;

internal static partial class Constants
{
    internal const string StringsClassName = "Strings";
    internal const string HelperNamespace = "DevWinUI";
    internal const string StringsNamespace = "StringsNamespace";
    internal const string NavigationMappingsNamespace = "NavigationMappingsNamespace";
    internal const string BreadcrumbMappingsNamespace = "BreadcrumbMappingsNamespace";
    internal const char ConstantSeparator = '/';
    internal const string ConstantNameProperty = nameof(ConstantNameProperty);
    internal const string CodeFixProviderTitle = $"Replace with constant from {StringsClassName}";

    // NOTE: DEVGEN1001 is intentionally not defined here anymore. Same-named resource files
    // (e.g. MyControl/Strings/en-US/Resources.resw and MyControl2/Strings/en-US/Resources.resw) are valid now.
    // (NavigationPageMapperGenerator uses its own inline "DEVGEN1001" id.)

    /// <summary>
    /// Diagnostic descriptor for a refactoring suggestion to replace string literals with constants from the Strings class.
    /// </summary>
    internal static readonly DiagnosticDescriptor DEVGEN1002 = new(
#pragma warning disable RS2008 // Enable analyzer release tracking
        id: nameof(DEVGEN1002),
#pragma warning restore RS2008 // Enable analyzer release tracking
        title: "String literal can be replaced with constant",
        messageFormat: $"Replace '{{0}}' with '{StringsClassName}.{{1}}'",
        category: "Refactoring",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: $"Detects string literals that can be replaced with constants from the {StringsClassName} class.");

    /// <summary>
    /// Diagnostic descriptor for the same resource key defined in more than one en-US resource file.
    /// </summary>
    internal static readonly DiagnosticDescriptor DEVGEN1003 = new(
#pragma warning disable RS2008 // Enable analyzer release tracking
        id: nameof(DEVGEN1003),
#pragma warning restore RS2008 // Enable analyzer release tracking
        title: "Duplicate string resource key",
        messageFormat: "The key '{0}' in '{1}' is already defined in '{2}' (class '{3}'). Keys must be unique within a class; rename it, give it a per-control prefix, or generate the file into its own class with StringsClassName metadata.",
        category: "FileGeneration",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Resource files that generate into the same class are merged, so a key can only be defined once per class. The duplicate is skipped.");

    /// <summary>
    /// Diagnostic descriptor for the same resource file (same path, only the language folder differs) added for several languages.
    /// </summary>
    internal static readonly DiagnosticDescriptor DEVGEN1004 = new(
#pragma warning disable RS2008 // Enable analyzer release tracking
        id: nameof(DEVGEN1004),
#pragma warning restore RS2008 // Enable analyzer release tracking
        title: "Resource file added for multiple languages",
        messageFormat: "'{0}' is added to AdditionalFiles for more than one language ({1}). Only the '{2}' file is used to generate " + StringsClassName + "; remove the other languages from AdditionalFiles.",
        category: "FileGeneration",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: $"Only the default language (en-US) file is used to generate the {StringsClassName} class. Translations do not need to be listed in AdditionalFiles.");

    /// <summary>
    /// Diagnostic descriptor for an invalid StringsClassName metadata value.
    /// </summary>
    internal static readonly DiagnosticDescriptor DEVGEN1005 = new(
#pragma warning disable RS2008 // Enable analyzer release tracking
        id: nameof(DEVGEN1005),
#pragma warning restore RS2008 // Enable analyzer release tracking
        title: "Invalid StringsClassName metadata",
        messageFormat: "'{0}' is not a valid C# class name. '{1}' is used instead.",
        category: "FileGeneration",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The StringsClassName metadata of an AdditionalFiles item must be a valid C# identifier.");
}
