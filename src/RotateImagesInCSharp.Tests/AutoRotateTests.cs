// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AutoRotateTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="AutoRotate" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace RotateImagesInCSharp.Tests;

/// <summary>
/// A class to test the <see cref="AutoRotate"/> class.
/// </summary>
[TestClass]
public class AutoRotateTests
{
    /// <summary>
    /// The class under test.
    /// </summary>
    private readonly IAutoRotate autoRotate = new AutoRotate();

    /// <summary>
    /// Checks whether an image stored the way a camera with the given EXIF orientation stores it is turned back
    /// into the orientation it is meant to be displayed in.
    /// </summary>
    /// <param name="orientation">The EXIF orientation value.</param>
    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(5)]
    [DataRow(6)]
    [DataRow(7)]
    [DataRow(8)]
    public void AutorotateImageRestoresTheDisplayOrientation(int orientation)
    {
        using var image = TestDataProvider.CreateImageWithOrientationTag(orientation);

        this.autoRotate.AutorotateImage(image);

        AssertImageIsDisplayedCorrectly(image, orientation);
    }

    /// <summary>
    /// Checks whether the orientation tag is removed, because the rotated image would be rotated a second time by
    /// the next viewer otherwise.
    /// </summary>
    [TestMethod]
    public void AutorotateImageRemovesTheOrientationTag()
    {
        using var image = TestDataProvider.CreateImageWithOrientationTag(6);
        Assert.AreNotEqual(-1, Array.IndexOf(image.PropertyIdList, TestDataProvider.OrientationTagId), "The test image does not carry the orientation tag.");

        this.autoRotate.AutorotateImage(image);

        Assert.AreEqual(-1, Array.IndexOf(image.PropertyIdList, TestDataProvider.OrientationTagId));
    }

    /// <summary>
    /// Checks whether an image without any EXIF data is left alone instead of running into an exception.
    /// </summary>
    [TestMethod]
    public void AutorotateImageWithoutTheOrientationTagLeavesTheImageUntouched()
    {
        using var image = TestDataProvider.CreateImageWithoutOrientationTag();

        this.autoRotate.AutorotateImage(image);

        AssertImageIsDisplayedCorrectly(image, 1);
    }

    /// <summary>
    /// Checks whether an orientation value outside of the range the standard defines leaves the image untouched
    /// and still removes the tag. The switch of the class under test has no default branch, this is what that
    /// missing branch means.
    /// </summary>
    /// <param name="orientation">The EXIF orientation value.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(9)]
    public void AutorotateImageWithAnUnknownOrientationLeavesTheImageUntouched(int orientation)
    {
        using var image = TestDataProvider.CreateImageWithOrientationTag(orientation);

        this.autoRotate.AutorotateImage(image);

        AssertImageIsDisplayedCorrectly(image, orientation);
        Assert.AreEqual(-1, Array.IndexOf(image.PropertyIdList, TestDataProvider.OrientationTagId));
    }

    /// <summary>
    /// Checks whether every image of the list is rotated, not only the first one.
    /// </summary>
    [TestMethod]
    public void AutorotateImagesRotatesEveryImageOfTheList()
    {
        using var first = TestDataProvider.CreateImageWithOrientationTag(6);
        using var second = TestDataProvider.CreateImageWithOrientationTag(8);

        this.autoRotate.AutorotateImages([first, second]);

        AssertImageIsDisplayedCorrectly(first, 6);
        AssertImageIsDisplayedCorrectly(second, 8);
    }

    /// <summary>
    /// Checks whether an empty list is accepted instead of running into an exception.
    /// </summary>
    [TestMethod]
    public void AutorotateImagesWithAnEmptyListDoesNothing()
    {
        this.autoRotate.AutorotateImages([]);
    }

    /// <summary>
    /// Asserts that the image has the size and the quadrant colors of the correctly displayed reference image.
    /// </summary>
    /// <param name="image">The image to check.</param>
    /// <param name="orientation">The EXIF orientation value the image was built for, used in the failure message.</param>
    private static void AssertImageIsDisplayedCorrectly(Image image, int orientation)
    {
        Assert.AreEqual(TestDataProvider.DisplayWidth, image.Width, $"Wrong width for the orientation {orientation}.");
        Assert.AreEqual(TestDataProvider.DisplayHeight, image.Height, $"Wrong height for the orientation {orientation}.");

        var expectedColors = TestDataProvider.GetQuadrantColors();

        for (var quadrant = 0; quadrant < expectedColors.Count; quadrant++)
        {
            var actualColor = GetNearestQuadrantColor(image, quadrant);
            Assert.AreEqual(expectedColors[quadrant].ToArgb(), actualColor.ToArgb(), $"Wrong color in the quadrant {quadrant} for the orientation {orientation}.");
        }
    }

    /// <summary>
    /// Reads the color in the middle of the given quadrant and maps it to the reference color closest to it. The
    /// mapping is needed because the test images are JPEG files, which do not store the colors exactly.
    /// </summary>
    /// <param name="image">The image to read from.</param>
    /// <param name="quadrant">The quadrant, in the order top left, top right, bottom left and bottom right.</param>
    /// <returns>The reference color closest to the color found in the image.</returns>
    private static Color GetNearestQuadrantColor(Image image, int quadrant)
    {
        var bitmap = (Bitmap)image;
        var x = quadrant % 2 == 0 ? TestDataProvider.DisplayWidth / 4 : TestDataProvider.DisplayWidth * 3 / 4;
        var y = quadrant < 2 ? TestDataProvider.DisplayHeight / 4 : TestDataProvider.DisplayHeight * 3 / 4;
        var pixel = bitmap.GetPixel(x, y);

        var expectedColors = TestDataProvider.GetQuadrantColors();
        var nearestColor = expectedColors[0];
        var nearestDistance = int.MaxValue;

        foreach (var expectedColor in expectedColors)
        {
            var distance = GetSquaredDistance(pixel, expectedColor);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestColor = expectedColor;
            }
        }

        return nearestColor;
    }

    /// <summary>
    /// Gets the squared distance of two colors in the red, green and blue space.
    /// </summary>
    /// <param name="first">The first color.</param>
    /// <param name="second">The second color.</param>
    /// <returns>The squared distance of the two colors.</returns>
    private static int GetSquaredDistance(Color first, Color second)
    {
        var red = first.R - second.R;
        var green = first.G - second.G;
        var blue = first.B - second.B;
        return (red * red) + (green * green) + (blue * blue);
    }
}
