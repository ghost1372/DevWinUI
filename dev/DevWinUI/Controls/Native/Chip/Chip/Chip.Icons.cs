using System.Globalization;
using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

public partial class Chip
{
    private ContentPresenter? _iconSourceHost;
    private ContentPresenter? _iconPresenter;
    private TextBlock? _avatarInitials;
    private Ellipse? _avatarImage;
    private Grid? _avatarCheck;
    private FontIcon? _avatarDefaultCheck;
    private Viewbox? _avatarCustomBox;
    private ContentPresenter? _avatarCustomCheck;

    private void AttachIconParts()
    {
        _iconSourceHost = GetTemplateChild("IconSourceHost") as ContentPresenter;
        _iconPresenter = GetTemplateChild("IconPresenter") as ContentPresenter;
        _avatarInitials = GetTemplateChild("AvatarInitials") as TextBlock;
        _avatarImage = GetTemplateChild("AvatarImage") as Ellipse;
        _avatarCheck = GetTemplateChild("AvatarCheck") as Grid;
        _avatarDefaultCheck = GetTemplateChild("AvatarDefaultCheck") as FontIcon;
        _avatarCustomBox = GetTemplateChild("AvatarCustomBox") as Viewbox;
        _avatarCustomCheck = GetTemplateChild("AvatarCustomCheck") as ContentPresenter;
    }

    private void UpdateIcon()
    {
        var hasSource = ShowIconSource(_iconSourceHost, IconSource);

        _iconSourceHost?.Visibility = hasSource ? Visibility.Visible : Visibility.Collapsed;
        _iconPresenter?.Visibility = hasSource ? Visibility.Collapsed : Visibility.Visible;
    }

    // On an avatar chip the selected icon takes the avatar's place instead of sitting beside it.
    private void UpdateAvatar()
    {
        if (!HasAvatar)
        {
            return;
        }

        var isChecked = IsSelected && ShowsSelectedIcon;
        var hasPicture = AvatarSource is not null;
        var custom = EffectiveSelectedIcon;

        if (_avatarInitials is not null)
        {
            _avatarInitials.Text = GetInitials(AvatarDisplayName);
            _avatarInitials.Visibility = !isChecked && !hasPicture ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_avatarImage is not null)
        {
            if (hasPicture && (_avatarImage.Fill as ImageBrush)?.ImageSource != AvatarSource)
            {
                _avatarImage.Fill = new ImageBrush { ImageSource = AvatarSource, Stretch = Stretch.UniformToFill };
            }

            _avatarImage.Visibility = !isChecked && hasPicture ? Visibility.Visible : Visibility.Collapsed;
        }

        var hasCustom = ShowIconSource(_avatarCustomCheck, custom);

        _avatarCheck?.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
        _avatarCustomBox?.Visibility = hasCustom ? Visibility.Visible : Visibility.Collapsed;
        _avatarDefaultCheck?.Visibility = hasCustom ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string GetInitials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return string.Empty;
        }

        var first = StringInfo.GetNextTextElement(words[0]);
        if (words.Length == 1)
        {
            return first.ToUpper(CultureInfo.CurrentCulture);
        }

        // The zero-width non-joiner keeps two Arabic-script initials from connecting.
        return $"{first}‌{StringInfo.GetNextTextElement(words[^1])}".ToUpper(CultureInfo.CurrentCulture);
    }
}
