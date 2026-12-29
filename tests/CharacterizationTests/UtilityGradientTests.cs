using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using _4thof4th.Utils;

namespace CharacterizationTests
{
    internal static class UtilityGradientTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Utility_gradient_validates_dimensions_and_color_counts", ValidatesArguments);
            tests.AddTest("Utility_one_color_texture_stays_constant_inside_border", OneColorStaysConstant);
            tests.AddTest("Utility_two_color_gradient_uses_horizontal_axis", TwoColorHorizontal);
            tests.AddTest("Utility_three_and_four_color_gradients_use_normalized_axes", ThreeAndFourColorAxes);
        }

        private static List<Color> Colors(params Color[] values)
        {
            return new List<Color>(values);
        }

        private static Texture2D Create(int width, int height, List<Color> background)
        {
            return utils.CreateRoundedRectangleTexture(
                new GraphicsDevice(), width, height, 1, 1, 0,
                background, Colors(new Color(1, 2, 3, 255)), 0f, 0.25f);
        }

        private static void AssertPixel(Color expected, Color actual, string context)
        {
            Assert.Equal(expected.R, actual.R, context + " R");
            Assert.Equal(expected.G, actual.G, context + " G");
            Assert.Equal(expected.B, actual.B, context + " B");
            Assert.Equal(expected.A, actual.A, context + " A");
        }

        private static Color ExpectedGradient(List<Color> background, int x, int y, int width, int height)
        {
            float nx = width > 1 ? (float)x / (width - 1) : 0f;
            float ny = height > 1 ? (float)y / (height - 1) : 0f;
            if (background.Count == 4)
            {
                Color left = Color.Lerp(background[0], background[1], ny);
                Color right = Color.Lerp(background[2], background[3], ny);
                return Color.Lerp(left, right, nx);
            }
            if (background.Count == 3)
            {
                Color left = Color.Lerp(background[0], background[1], ny);
                Color right = Color.Lerp(background[1], background[2], ny);
                return Color.Lerp(left, right, nx);
            }
            if (background.Count == 2)
            {
                return Color.Lerp(background[0], background[1], nx);
            }
            return background[0];
        }

        private static void ValidatesArguments()
        {
            List<Color> bg = Colors(new Color(10, 20, 30, 255));
            List<Color> border = Colors(new Color(1, 2, 3, 255));
            Assert.Throws<ArgumentException>(delegate
            {
                utils.CreateRoundedRectangleTexture(new GraphicsDevice(), 0, 4, 1, 1, 0, bg, border, 0f, 0f);
            });
            Assert.Throws<ArgumentException>(delegate
            {
                utils.CreateRoundedRectangleTexture(new GraphicsDevice(), 4, 0, 1, 1, 0, bg, border, 0f, 0f);
            });
            Assert.Throws<ArgumentException>(delegate
            {
                utils.CreateRoundedRectangleTexture(new GraphicsDevice(), 8, 8, 1, 1, 0,
                    Colors(Color.Black, Color.Black, Color.Black, Color.Black, Color.Black), border, 0f, 0f);
            });
            Assert.Throws<ArgumentException>(delegate
            {
                utils.CreateRoundedRectangleTexture(new GraphicsDevice(), 8, 8, 1, 1, 0,
                    bg, Colors(Color.Black, Color.Black, Color.Black, Color.Black), 0f, 0f);
            });
        }

        private static void OneColorStaysConstant()
        {
            Color bgColor = new Color(100, 150, 200, 255);
            Texture2D one = Create(12, 8, Colors(bgColor));
            Texture2D duplicated = Create(12, 8, Colors(bgColor, bgColor));
            Color[] onePixels = new Color[12 * 8];
            Color[] dupPixels = new Color[12 * 8];
            one.GetData(onePixels);
            duplicated.GetData(dupPixels);
            for (int i = 0; i < onePixels.Length; i++)
            {
                AssertPixel(onePixels[i], dupPixels[i], "one/two equivalent color pixel " + i);
            }
            for (int y = 2; y < 6; y++)
            {
                for (int x = 2; x < 10; x++)
                {
                    AssertPixel(bgColor, onePixels[x + y * 12], "solid interior " + x + "," + y);
                }
            }
        }

        private static void TwoColorHorizontal()
        {
            List<Color> bg = Colors(
                new Color(200, 0, 0, 255),
                new Color(0, 0, 200, 255));
            int width = 12;
            int height = 8;
            Texture2D texture = Create(width, height, bg);
            Color[] pixels = new Color[width * height];
            texture.GetData(pixels);
            for (int y = 2; y < 6; y++)
            {
                for (int x = 2; x < 10; x++)
                {
                    AssertPixel(ExpectedGradient(bg, x, y, width, height),
                        pixels[x + y * width], "two-color " + x + "," + y);
                }
            }
            AssertPixel(pixels[2 + 2 * width], pixels[2 + 5 * width], "two-color independent of Y");
        }

        private static void ThreeAndFourColorAxes()
        {
            List<Color> four = Colors(
                new Color(255, 0, 0, 255),
                new Color(0, 255, 0, 255),
                new Color(0, 0, 255, 255),
                new Color(255, 255, 255, 255));
            int width = 12;
            int height = 20;
            Texture2D fourTexture = Create(width, height, four);
            Color[] fourPixels = new Color[width * height];
            fourTexture.GetData(fourPixels);
            for (int y = 2; y < height - 2; y += 3)
            {
                for (int x = 2; x < width - 2; x += 2)
                {
                    AssertPixel(ExpectedGradient(four, x, y, width, height),
                        fourPixels[x + y * width], "four-color " + x + "," + y);
                }
            }

            List<Color> three = Colors(
                new Color(255, 0, 0, 255),
                new Color(0, 255, 0, 255),
                new Color(0, 0, 255, 255));
            Texture2D threeTexture = Create(width, height, three);
            Color[] threePixels = new Color[width * height];
            threeTexture.GetData(threePixels);
            for (int y = 2; y < height - 2; y += 3)
            {
                for (int x = 2; x < width - 2; x += 2)
                {
                    AssertPixel(ExpectedGradient(three, x, y, width, height),
                        threePixels[x + y * width], "three-color " + x + "," + y);
                }
            }
        }
    }
}
