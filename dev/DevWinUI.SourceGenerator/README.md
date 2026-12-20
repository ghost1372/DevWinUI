<h3 align="center">
  <a href="https://ghost1372.github.io">Documentation</a>
  <span> · </span>
  <a href="https://ghost1372.github.io/ReleaseNotes">Release notes</a>
  <span> · </span>
  <a href="https://github.com/ghost1372/DevWinUI/tree/main/dev/DevWinUI.Gallery">Samples</a>
  <span> · </span>
  <a href="https://apps.microsoft.com/detail/DevWinUI%20Gallery%20App/9nmx5x5dlsrq?launch=true
	&mode=mini">Gallery App (Store)</a>
</h3>

<center>

<div align="center">
	
|Packages|Download/Installation|Documentation|
|:---|:---|:---:|
|[![NuGet Version](https://img.shields.io/nuget/v/DevWinUI.SourceGenerator?label=DevWinUI.SourceGenerator)](https://www.nuget.org/packages/DevWinUI)|[![NuGet Download](https://img.shields.io/nuget/dt/DevWinUI.SourceGenerator?label=DevWinUI.SourceGenerator)](https://www.nuget.org/packages/DevWinUI.SourceGenerator)|[![Document](https://img.shields.io/badge/See%20Here-%20?logo=github&label=Document&color=red)](https://Ghost1372.github.io/DevWinUISourceGenerator)|

</div>

---

# DevWinUI.SourceGenerator
 
## Install
```
Install-Package DevWinUI.SourceGenerator
```
Or
```
dotnet add package DevWinUI.SourceGenerator
```

## Example
For generating `BreadcrumbPageMappings` you need to define `<AdditionalFiles Include="@(Page)" />`, for navigation mappings add each JSON file as an `AdditionalFile`, and for `StringsPropertyGenerator` you need to define `<AdditionalFiles Include="Strings\en-US\Resources.resw" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>`. Each valid JSON file generates its own mapping class. A single file keeps the `NavigationPageMappings` name; with multiple files, `AppData.json` (or the first file by path if absent) generates `NavigationPageMappings`, while other files use their filename as a suffix (for example, `AppDataGlyph.json` generates `NavigationPageMappingsAppDataGlyph`).

```xml
<ItemGroup>
  <AdditionalFiles Include="Assets\NavViewMenu\AppData.json" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="Assets\NavViewMenu\AppDataGlyph.json" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="@(Page)" />
  <AdditionalFiles Include="Strings\en-US\Resources.resw" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
</ItemGroup>
```

you can define namespace for each file in `csproj` and `PropertyGroup` section:

```xml
<StringsNamespace>myStringsNamespace</StringsNamespace>
<NavigationMappingsNamespace>MyNavigationMappingsNamespace</NavigationMappingsNamespace>
<BreadcrumbMappingsNamespace>MyBreadcrumbMappingsNamespace</BreadcrumbMappingsNamespace>
```

## Multiple resource files

`StringsPropertyGenerator` supports any number of default-language (`en-US`) `.resw` files, with any file name. All keys are merged into one `Strings` class:

```xml
<ItemGroup>
  <AdditionalFiles Include="MyControl\Strings\en-US\Resources.resw" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="MyControl2\Strings\en-US\Resources.resw" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="MyControl3\Strings\en-US\Error.resw" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="MyControl3\Strings\en-US\Resources.resw" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
</ItemGroup>
```

| Id | Severity | Meaning |
|----|----------|---------|
| `DEVGEN1003` | Error | The same key is defined more than once in the same class. The duplicate is skipped. |
| `DEVGEN1004` | Warning | The same file (same path, only the language folder differs, e.g. `en-US` and `fa-IR`) is listed in `AdditionalFiles`. Only `en-US` is used, translations do not need to be listed. |

| `DEVGEN1005` | Warning | `StringsClassName` is not a valid C# identifier. `Strings` is used instead. |

### Multiple classes

By default every file generates into `Strings`. Add `StringsClassName` metadata to generate a file into its own class. Files that share a class name are merged into it, and duplicate keys are only checked per class:

```xml
<ItemGroup>
  <AdditionalFiles Include="MyControl\Strings\en-US\Resources.resw" StringsClassName="MyControlStrings" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="MyControl2\Strings\en-US\Resources.resw" StringsClassName="MyControl2Strings" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="MyControl3\Strings\en-US\Error.resw" StringsClassName="ErrorStrings" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/>
  <AdditionalFiles Include="MyControl3\Strings\en-US\Resources.resw" Link="%(RecursiveDir)%(Filename)%(Extension)" Visible="false"/> <!-- Strings -->
</ItemGroup>
```

Severities can be changed in `.editorconfig`, e.g. `dotnet_diagnostic.DEVGEN1004.severity = error`.

## Demo

See the [Gallery](https://github.com/Ghost1372/DevWinUI) app to see how to use it

## Documentation

See Here for Online [Documentation](https://ghost1372.github.io/devWinUI/)

![GalleryApp](https://raw.githubusercontent.com/ghost1372/DevWinUI-Resources/refs/heads/main/DevWinUI-Docs/GalleryApp.png)
