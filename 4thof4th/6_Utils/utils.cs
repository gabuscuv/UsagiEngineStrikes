using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;


namespace _4thof4th.Utils{
    class utils{
        public static bool charactervsbullets(CharacterStructure.character s,BulletStructure.BulletGeneric a) {
            if (CollisionSettings.Mode == CollisionMode.LegacyPerPixel) {
                return LegacyCharactervsbullets(s, a);
            }
            return CollisionGeometry.CirclesIntersect(s.getHitboxCircle(), a.getHitboxCircle());
        }
        private static bool LegacyCharactervsbullets(CharacterStructure.character s,BulletStructure.BulletGeneric a) {
         return utils.IntersectPixels(
         new Rectangle((int)s.getPos().X, (int)s.getPos().Y, s.getBoxZone().Width, s.getBoxZone().Height), s.getTextureData(),
         new Rectangle((int)a.getpos().X,(int)a.getpos().Y, a.getBoxZone().Width,a.getBoxZone().Height), a.getTextureData());
        }
        public static bool IntersectPixels(Rectangle rectangleA, Color[] dataA, Rectangle rectangleB, Color[] dataB){
            // Find the bounds of the rectangle intersection
            int top = Math.Max(rectangleA.Top, rectangleB.Top);
            int bottom = Math.Min(rectangleA.Bottom, rectangleB.Bottom);
            int left = Math.Max(rectangleA.Left, rectangleB.Left);
            int right = Math.Min(rectangleA.Right, rectangleB.Right);
            // Check every point within the intersection bounds
            for (int y = top; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    // Get the color of both pixels at this point
                    Color colorA = dataA[(x - rectangleA.Left) +
                                (y - rectangleA.Top) * rectangleA.Width];
                    Color colorB = dataB[(x - rectangleB.Left) +
                                (y - rectangleB.Top) * rectangleB.Width];

                    // If both pixels are not completely transparent,
                    if (colorA.A != 0 && colorB.A != 0){
                        // then an intersection has been found
                        return true;
                    }
                }
            }
            return false;
        }
        public static bool Isoutofscreen(Vector2 pos, Rectangle mainFrame) {
            if ((pos.X > mainFrame.Width + 50 || pos.X < -400) ||
                   (pos.Y > mainFrame.Height + 50 || pos.Y < -400))return true;
            return false;
        }
        public static Texture2D CreateRoundedRectangleTexture(GraphicsDevice graphics, int width, int height, int borderThickness, int borderRadius, int borderShadow, List<Color> backgroundColors, List<Color> borderColors, float initialShadowIntensity, float finalShadowIntensity)
        {
            if (width <= 0) throw new ArgumentException("Width must be positive.", "width");
            if (height <= 0) throw new ArgumentException("Height must be positive.", "height");
            if (backgroundColors == null || backgroundColors.Count == 0) throw new ArgumentException("Must define at least one background color (up to four).");
            if (backgroundColors.Count > 4) throw new ArgumentException("Must define at most four background colors.");
            if (borderColors == null || borderColors.Count == 0) throw new ArgumentException("Must define at least one border color (up to three).");
            if (borderColors.Count > 3) throw new ArgumentException("Must define at most three border colors.");
            if (borderRadius < 1) throw new ArgumentException("Must define a border radius (rounds off edges).");
            if (borderThickness < 1) throw new ArgumentException("Must define border thikness.");
            if (borderThickness + borderRadius > height / 2 || borderThickness + borderRadius > width / 2) throw new ArgumentException("Border will be too thick and/or rounded to fit on the texture.");
            if (borderShadow > borderRadius) throw new ArgumentException("Border shadow must be lesser in magnitude than the border radius (suggeted: shadow <= 0.25 * radius).");

            Texture2D texture = new Texture2D(graphics, width, height, false, SurfaceFormat.Color);
            Color[] color = new Color[width * height];

            for (int x = 0; x < texture.Width; x++)
            {
                for (int y = 0; y < texture.Height; y++)
                {
                    float nx = width > 1 ? (float)x / (width - 1) : 0f;
                    float ny = height > 1 ? (float)y / (height - 1) : 0f;
                    switch (backgroundColors.Count)
                    {
                        case 4:
                            // Corners: 0=top-left, 1=bottom-left, 2=top-right, 3=bottom-right.
                            Color leftColor0 = Color.Lerp(backgroundColors[0], backgroundColors[1], ny);
                            Color rightColor0 = Color.Lerp(backgroundColors[2], backgroundColors[3], ny);
                            color[x + width * y] = Color.Lerp(leftColor0, rightColor0, nx);
                            break;
                        case 3:
                            // Corners: top-left=0, top-right/bottom-left=1, bottom-right=2.
                            Color leftColor1 = Color.Lerp(backgroundColors[0], backgroundColors[1], ny);
                            Color rightColor1 = Color.Lerp(backgroundColors[1], backgroundColors[2], ny);
                            color[x + width * y] = Color.Lerp(leftColor1, rightColor1, nx);
                            break;
                        case 2:
                            color[x + width * y] = Color.Lerp(backgroundColors[0], backgroundColors[1], nx);
                            break;
                        default:
                            color[x + width * y] = backgroundColors[0];
                            break;
                    }

                    color[x + width * y] = ColorBorder(x, y, width, height, borderThickness, borderRadius, borderShadow, color[x + width * y], borderColors, initialShadowIntensity, finalShadowIntensity);
                }
            }

            texture.SetData<Color>(color);
            return texture;
        }
        private static Color ColorBorder(int x, int y, int width, int height, int borderThickness, int borderRadius, int borderShadow, Color initialColor, List<Color> borderColors, float initialShadowIntensity, float finalShadowIntensity)
        {
            Rectangle internalRectangle = new Rectangle((borderThickness + borderRadius), (borderThickness + borderRadius), width - 2 * (borderThickness + borderRadius), height - 2 * (borderThickness + borderRadius));

            if (internalRectangle.Contains(x, y)) return initialColor;

            Vector2 origin = Vector2.Zero;
            Vector2 point = new Vector2(x, y);

            if (x < borderThickness + borderRadius)
            {
                if (y < borderRadius + borderThickness)
                    origin = new Vector2(borderRadius + borderThickness, borderRadius + borderThickness);
                else if (y > height - (borderRadius + borderThickness))
                    origin = new Vector2(borderRadius + borderThickness, height - (borderRadius + borderThickness));
                else
                    origin = new Vector2(borderRadius + borderThickness, y);
            }
            else if (x > width - (borderRadius + borderThickness))
            {
                if (y < borderRadius + borderThickness)
                    origin = new Vector2(width - (borderRadius + borderThickness), borderRadius + borderThickness);
                else if (y > height - (borderRadius + borderThickness))
                    origin = new Vector2(width - (borderRadius + borderThickness), height - (borderRadius + borderThickness));
                else
                    origin = new Vector2(width - (borderRadius + borderThickness), y);
            }
            else
            {
                if (y < borderRadius + borderThickness)
                    origin = new Vector2(x, borderRadius + borderThickness);
                else if (y > height - (borderRadius + borderThickness))
                    origin = new Vector2(x, height - (borderRadius + borderThickness));
            }

            if (!origin.Equals(Vector2.Zero))
            {
                float distance = Vector2.Distance(point, origin);

                if (distance > borderRadius + borderThickness + 1)
                {
                    return Color.Transparent;
                }
                else if (distance > borderRadius + 1)
                {
                    if (borderColors.Count > 2)
                    {
                        float modNum = distance - borderRadius;

                        if (modNum < borderThickness / 2)
                        {
                            return Color.Lerp(borderColors[2], borderColors[1], (float)((modNum) / (borderThickness / 2.0)));
                        }
                        else
                        {
                            return Color.Lerp(borderColors[1], borderColors[0], (float)((modNum - (borderThickness / 2.0)) / (borderThickness / 2.0)));
                        }
                    }


                    if (borderColors.Count > 0)
                        return borderColors[0];
                }
                else if (distance > borderRadius - borderShadow + 1)
                {
                    float mod = (distance - (borderRadius - borderShadow)) / borderShadow;
                    float shadowDiff = initialShadowIntensity - finalShadowIntensity;
                    return DarkenColor(initialColor, ((shadowDiff * mod) + finalShadowIntensity));
                }
            }

            return initialColor;
        }
        private static Color DarkenColor(Color color, float shadowIntensity)
        {
            return Color.Lerp(color, Color.Black, shadowIntensity);
        }

    }
}
