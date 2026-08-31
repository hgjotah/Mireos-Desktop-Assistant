using System.IO;
using System.Windows.Media.Imaging;

namespace DesktopAssistant.Avatar;

/// <summary>
/// Loads a horizontal sprite strip and provides individual frames as CroppedBitmaps.
/// </summary>
public sealed class SpriteSheet
{
    private readonly BitmapImage _sourceImage;
    private readonly List<BitmapSource> _frames = new();

    public int FrameCount => _frames.Count;
    public int FrameWidth { get; }
    public int FrameHeight { get; }

    public SpriteSheet(BitmapImage sourceImage, int frameWidth, int frameHeight)
    {
        FrameWidth = frameWidth;
        FrameHeight = frameHeight;
        _sourceImage = sourceImage;
        ExtractFrames();
    }

    private void ExtractFrames()
    {
        int cols = (int)(_sourceImage.PixelWidth / FrameWidth);

        // Handle DPI differences
        double scaleX = _sourceImage.DpiX / 96.0;
        double scaleY = _sourceImage.DpiY / 96.0;

        for (int i = 0; i < cols; i++)
        {
            var rect = new System.Windows.Int32Rect(
                (int)(i * FrameWidth * scaleX),
                0,
                (int)(FrameWidth * scaleX),
                (int)(FrameHeight * scaleY));

            // Clamp to image bounds
            if (rect.X + rect.Width > _sourceImage.PixelWidth)
                rect.Width = _sourceImage.PixelWidth - rect.X;
            if (rect.Y + rect.Height > _sourceImage.PixelHeight)
                rect.Height = _sourceImage.PixelHeight - rect.Y;

            if (rect.Width <= 0 || rect.Height <= 0) break;

            var cropped = new CroppedBitmap(_sourceImage, rect);
            cropped.Freeze();
            _frames.Add(cropped);
        }

        // Fallback - if DPI scaling messed up, try without scaling
        if (_frames.Count == 0)
        {
            int rawCols = _sourceImage.PixelWidth / FrameWidth;
            for (int i = 0; i < rawCols; i++)
            {
                var rect = new System.Windows.Int32Rect(
                    i * FrameWidth,
                    0,
                    Math.Min(FrameWidth, _sourceImage.PixelWidth - i * FrameWidth),
                    Math.Min(FrameHeight, _sourceImage.PixelHeight));

                if (rect.Width <= 0 || rect.Height <= 0) break;

                var cropped = new CroppedBitmap(_sourceImage, rect);
                cropped.Freeze();
                _frames.Add(cropped);
            }
        }
    }

    public BitmapSource GetFrame(int index)
    {
        if (_frames.Count == 0)
            return _sourceImage; // Fallback to full image

        return _frames[index % _frames.Count];
    }
}
