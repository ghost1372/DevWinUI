using System.Globalization;
using Microsoft.Windows.ApplicationModel.Resources;

namespace DevWinUI;

internal static partial class LocalizationHelper
{
    private const string ResourceMapName = "DevWinUI/Resources";

    private static ResourceManager? _resourceManager;

    extension(string key)
    {
        public string GetLocalized()
        {
            try
            {
                _resourceManager ??= new ResourceManager();
                var candidate = _resourceManager.MainResourceMap.TryGetValue($"{ResourceMapName}/{key}");
                return candidate?.ValueAsString ?? key;
            }
            catch (Exception)
            {
                return key;
            }
        }

        public string GetLocalized(params object?[] args)
        {
            var format = key.GetLocalized();
            try
            {
                return string.Format(CultureInfo.CurrentCulture, format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }
    }
}
