using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LubcubsLauncher.Core;

namespace LubcubsLauncher.Desktop;

/// <summary>Uses bundled, attributed map media; browsing never downloads an image.</summary>
public static class MapArtwork
{
    private static readonly Dictionary<string, Bitmap> Cache = new();

    public static Control Create(MapPresentation? map, double height, int index = 0)
    {
        var media = map?.Media.ElementAtOrDefault(index);
        if (media == null)
            return new Border
            {
                Height = height,
                Background = Brush.Parse("#18231E"),
                Child = new TextBlock
                {
                    Text = "Preview unavailable",
                    Foreground = Brush.Parse("#AEB9A1"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

        if (!Cache.TryGetValue(media.Asset, out var bitmap))
        {
            using var source = AssetLoader.Open(new Uri("avares://LubcubsLauncher/Assets/Maps/" + media.Asset));
            bitmap = new Bitmap(source);
            Cache.Add(media.Asset, bitmap);
        }
        bool icon = media.Kind is "World preview" or "Resource pack icon" or "Companion world preview";
        var image = new Image
        {
            Source = bitmap,
            Stretch = icon ? Stretch.Uniform : Stretch.UniformToFill,
            Height = height,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        if (icon) RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);
        ToolTip.SetTip(image, media.Attribution);
        return new Border
        {
            Height = height,
            Background = Brush.Parse("#18231E"),
            ClipToBounds = true,
            Child = image
        };
    }
}
