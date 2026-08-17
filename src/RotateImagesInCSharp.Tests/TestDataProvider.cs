// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestDataProvider.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class that provides the test images used by the tests.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace RotateImagesInCSharp.Tests;

/// <summary>
/// A class that provides the test images used by the tests. Every image is built in memory, so the tests need no
/// binary fixture in the repository.
/// </summary>
public static class TestDataProvider
{
    /// <summary>
    /// The identifier of the EXIF orientation tag, the only tag <see cref="AutoRotate"/> looks at.
    /// </summary>
    public const int OrientationTagId = 274;

    /// <summary>
    /// The width of the image as it is meant to be displayed.
    /// </summary>
    public const int DisplayWidth = 64;

    /// <summary>
    /// The height of the image as it is meant to be displayed.
    /// </summary>
    public const int DisplayHeight = 32;

    /// <summary>
    /// The colors of the four quadrants of the correctly displayed image, in the order top left, top right,
    /// bottom left and bottom right. Four different colors are needed because a mirrored image keeps its size,
    /// only the position of the quadrants tells the orientations apart.
    /// </summary>
    private static readonly Color[] QuadrantColors = [Color.Red, Color.Lime, Color.Blue, Color.Yellow];

    /// <summary>
    /// Gets the colors of the four quadrants of the correctly displayed image.
    /// </summary>
    /// <returns>The colors of the four quadrants, in the order top left, top right, bottom left and bottom right.</returns>
    public static IReadOnlyList<Color> GetQuadrantColors()
    {
        return QuadrantColors;
    }

    /// <summary>
    /// Creates a test image that carries no EXIF data at all.
    /// </summary>
    /// <returns>An <see cref="Image"/> in the orientation it is meant to be displayed in.</returns>
    public static Image CreateImageWithoutOrientationTag()
    {
        return LoadJpeg(CreateJpegBytes(RotateFlipType.RotateNoneFlipNone));
    }

    /// <summary>
    /// Creates a test image that is stored the way a camera with the given orientation would have stored it and
    /// that carries the matching EXIF orientation tag.
    /// </summary>
    /// <param name="orientation">The EXIF orientation value.</param>
    /// <returns>An <see cref="Image"/> that only shows the expected quadrants after it has been rotated.</returns>
    public static Image CreateImageWithOrientationTag(int orientation)
    {
        var jpegBytes = CreateJpegBytes(GetCameraTransformation(orientation));
        return LoadJpeg(InsertOrientationTag(jpegBytes, orientation));
    }

    /// <summary>
    /// Gets the transformation the camera applied to the displayed image before storing it. This is the inverse of
    /// the correction the code under test has to apply, and it is taken from the meaning of the EXIF orientation
    /// values, not from the code under test.
    /// </summary>
    /// <param name="orientation">The EXIF orientation value.</param>
    /// <returns>The <see cref="RotateFlipType"/> that turns the displayed image into the stored one.</returns>
    private static RotateFlipType GetCameraTransformation(int orientation)
    {
        return orientation switch
        {
            // The image is stored the way it is displayed.
            1 => RotateFlipType.RotateNoneFlipNone,
            // The image is mirrored horizontally.
            2 => RotateFlipType.RotateNoneFlipX,
            // The image is upside down.
            3 => RotateFlipType.Rotate180FlipNone,
            // The image is mirrored vertically.
            4 => RotateFlipType.RotateNoneFlipY,
            // The image is mirrored along the main diagonal.
            5 => RotateFlipType.Rotate90FlipX,
            // The camera was held so that displaying needs a rotation by 90 degrees clockwise.
            6 => RotateFlipType.Rotate270FlipNone,
            // The image is mirrored along the other diagonal.
            7 => RotateFlipType.Rotate270FlipX,
            // The camera was held so that displaying needs a rotation by 270 degrees clockwise.
            8 => RotateFlipType.Rotate90FlipNone,
            // Everything else is not defined by the standard, the image is stored as it is displayed.
            _ => RotateFlipType.RotateNoneFlipNone
        };
    }

    /// <summary>
    /// Creates the reference image, four quadrants of four different colors.
    /// </summary>
    /// <returns>A <see cref="Bitmap"/> in the orientation it is meant to be displayed in.</returns>
    private static Bitmap CreateReferenceBitmap()
    {
        var bitmap = new Bitmap(DisplayWidth, DisplayHeight);
        var halfWidth = DisplayWidth / 2;
        var halfHeight = DisplayHeight / 2;

        using var graphics = Graphics.FromImage(bitmap);
        using var topLeft = new SolidBrush(QuadrantColors[0]);
        using var topRight = new SolidBrush(QuadrantColors[1]);
        using var bottomLeft = new SolidBrush(QuadrantColors[2]);
        using var bottomRight = new SolidBrush(QuadrantColors[3]);

        graphics.FillRectangle(topLeft, 0, 0, halfWidth, halfHeight);
        graphics.FillRectangle(topRight, halfWidth, 0, halfWidth, halfHeight);
        graphics.FillRectangle(bottomLeft, 0, halfHeight, halfWidth, halfHeight);
        graphics.FillRectangle(bottomRight, halfWidth, halfHeight, halfWidth, halfHeight);

        return bitmap;
    }

    /// <summary>
    /// Creates the bytes of a JPEG file that holds the reference image after the given transformation.
    /// </summary>
    /// <param name="cameraTransformation">The transformation the camera applied before storing the image.</param>
    /// <returns>The bytes of a JPEG file without any EXIF data.</returns>
    private static byte[] CreateJpegBytes(RotateFlipType cameraTransformation)
    {
        using var bitmap = CreateReferenceBitmap();
        bitmap.RotateFlip(cameraTransformation);

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Jpeg);
        return stream.ToArray();
    }

    /// <summary>
    /// Inserts an EXIF segment that holds nothing but the orientation tag directly behind the start of image marker.
    /// </summary>
    /// <param name="jpegBytes">The bytes of a JPEG file without any EXIF data.</param>
    /// <param name="orientation">The EXIF orientation value.</param>
    /// <returns>The bytes of a JPEG file that carries the orientation tag.</returns>
    private static byte[] InsertOrientationTag(byte[] jpegBytes, int orientation)
    {
        byte[] exifSegment =
        [
            0xFF, 0xE1,                             // The APP1 marker.
            0x00, 0x22,                             // The length of the segment, 34 bytes without the marker.
            0x45, 0x78, 0x69, 0x66, 0x00, 0x00,     // "Exif" and the two padding bytes.
            0x49, 0x49, 0x2A, 0x00,                 // The TIFF header, little endian.
            0x08, 0x00, 0x00, 0x00,                 // The offset of the first image file directory.
            0x01, 0x00,                             // The number of entries in that directory, one.
            0x12, 0x01,                             // The tag identifier, 274.
            0x03, 0x00,                             // The type of the value, short.
            0x01, 0x00, 0x00, 0x00,                 // The number of values, one.
            (byte)orientation, 0x00, 0x00, 0x00,    // The orientation itself.
            0x00, 0x00, 0x00, 0x00                  // The offset of the next directory, there is none.
        ];

        var result = new byte[jpegBytes.Length + exifSegment.Length];

        // The start of image marker has to stay the first thing in the file, the segment goes behind it.
        Array.Copy(jpegBytes, 0, result, 0, 2);
        Array.Copy(exifSegment, 0, result, 2, exifSegment.Length);
        Array.Copy(jpegBytes, 2, result, 2 + exifSegment.Length, jpegBytes.Length - 2);
        return result;
    }

    /// <summary>
    /// Loads a JPEG file from memory.
    /// </summary>
    /// <param name="jpegBytes">The bytes of the JPEG file.</param>
    /// <returns>The loaded <see cref="Image"/>.</returns>
    private static Image LoadJpeg(byte[] jpegBytes)
    {
        // The stream is deliberately not disposed, GDI+ reads from it as long as the image lives.
        var stream = new MemoryStream(jpegBytes);
        return Image.FromStream(stream);
    }
}
