// Minimal test-only compatibility shim for the MonoGame value types and
// no-op graphics/input types used by the pure production logic under test.
// It deliberately implements only members referenced by the linked production
// sources; it is not a replacement for MonoGame and is never loaded by the game.
using System;

namespace Microsoft.Xna.Framework
{
    public struct Vector2
    {
        public float X;
        public float Y;

        public Vector2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vector2 Zero
        {
            get { return new Vector2(0f, 0f); }
        }

        public static float Distance(Vector2 value1, Vector2 value2)
        {
            float dx = value1.X - value2.X;
            float dy = value1.Y - value2.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }

    public struct Rectangle
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;

        public Rectangle(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int Left { get { return X; } }
        public int Top { get { return Y; } }
        public int Right { get { return X + Width; } }
        public int Bottom { get { return Y + Height; } }

        public bool Contains(int x, int y)
        {
            return x >= X && x < X + Width && y >= Y && y < Y + Height;
        }
    }

    public struct Color
    {
        public byte R;
        public byte G;
        public byte B;
        public byte A;

        public Color(byte r, byte g, byte b)
            : this(r, g, b, (byte)255)
        {
        }

        public Color(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static Color Transparent { get { return new Color(255, 255, 255, 0); } }
        public static Color TransparentBlack { get { return new Color(0, 0, 0, 0); } }
        public static Color Black { get { return new Color(0, 0, 0, 255); } }
        public static Color White { get { return new Color(255, 255, 255, 255); } }
        public static Color Red { get { return new Color(255, 0, 0, 255); } }
        public static Color Yellow { get { return new Color(255, 255, 0, 255); } }
        public static Color Green { get { return new Color(0, 128, 0, 255); } }
        public static Color AliceBlue { get { return new Color(240, 248, 255, 255); } }
        public static Color CornflowerBlue { get { return new Color(100, 149, 237, 255); } }

        public static Color Lerp(Color value1, Color value2, float amount)
        {
            if (amount < 0f) amount = 0f;
            else if (amount > 1f) amount = 1f;
            return new Color(
                (byte)(value1.R + (value2.R - value1.R) * amount),
                (byte)(value1.G + (value2.G - value1.G) * amount),
                (byte)(value1.B + (value2.B - value1.B) * amount),
                (byte)(value1.A + (value2.A - value1.A) * amount));
        }
    }

    public static class MathHelper
    {
        public static float Distance(float value1, float value2)
        {
            return Math.Abs(value1 - value2);
        }

        public static float ToRadians(float degrees)
        {
            return degrees * (float)(Math.PI / 180.0);
        }
    }

    public class GameTime
    {
        public TimeSpan ElapsedGameTime { get; set; }
        public TimeSpan TotalGameTime { get; set; }

        public GameTime()
        {
        }

        public GameTime(TimeSpan elapsedGameTime)
        {
            ElapsedGameTime = elapsedGameTime;
            TotalGameTime = elapsedGameTime;
        }
    }

    public class GraphicsDeviceManager
    {
        public int PreferredBackBufferWidth { get; set; }
        public int PreferredBackBufferHeight { get; set; }
        public bool SynchronizeWithVerticalRetrace { get; set; }
        public bool IsFullScreen { get; set; }

        public GraphicsDeviceManager()
        {
        }

        public GraphicsDeviceManager(Game game)
        {
        }

        public void ToggleFullScreen()
        {
            IsFullScreen = !IsFullScreen;
        }
    }

    public class Game
    {
        public Microsoft.Xna.Framework.Graphics.GraphicsDevice GraphicsDevice { get; private set; }
        public Microsoft.Xna.Framework.Content.ContentManager Content { get; private set; }

        public Game()
        {
            GraphicsDevice = new Microsoft.Xna.Framework.Graphics.GraphicsDevice();
            Content = new Microsoft.Xna.Framework.Content.ContentManager();
        }

        public void Exit()
        {
        }

        protected virtual void Initialize()
        {
        }

        protected virtual void LoadContent()
        {
        }

        protected virtual void UnloadContent()
        {
        }

        protected virtual void Update(GameTime gameTime)
        {
        }

        protected virtual void Draw(GameTime gameTime)
        {
        }
    }
}

namespace Microsoft.Xna.Framework.Graphics
{
    using System;
    using Microsoft.Xna.Framework;

    public enum SurfaceFormat
    {
        Color
    }

    public enum SpriteEffects
    {
        None,
        FlipHorizontally
    }

    public class Viewport
    {
        public int Width { get; set; }
        public int Height { get; set; }

        public Viewport()
        {
            Width = 1280;
            Height = 720;
        }
    }

    public class GraphicsDevice
    {
        public Viewport Viewport { get; set; }

        public GraphicsDevice()
        {
            Viewport = new Viewport();
        }

        public void Clear(Color color)
        {
        }

        public void Reset()
        {
        }
    }

    public class Texture2D
    {
        private readonly Color[] pixels;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }

        public Rectangle Bounds
        {
            get { return new Rectangle(0, 0, Width, Height); }
        }

        public Texture2D(GraphicsDevice graphics, int width, int height, bool mipMap, SurfaceFormat format)
        {
            Width = width;
            Height = height;
            pixels = new Color[width * height];
        }

        public void GetData<T>(T[] data) where T : struct
        {
            if (data == null) throw new ArgumentNullException("data");
            Array.Copy(pixels, data, Math.Min(pixels.Length, data.Length));
        }

        public void SetData<T>(T[] data) where T : struct
        {
            if (data == null) throw new ArgumentNullException("data");
            Array.Copy(data, pixels, Math.Min(pixels.Length, data.Length));
        }
    }

    public class SpriteBatch
    {
        public bool IsDisposed;
        public int DrawCallCount;
        public Texture2D LastTexture;
        public Vector2 LastPosition;
        public float LastScale;
        public SpriteEffects LastEffects;
        public int DrawStringCallCount;
        public string LastText;
        public readonly System.Collections.Generic.List<string> DrawnTexts = new System.Collections.Generic.List<string>();

        public SpriteBatch()
        {
        }

        public SpriteBatch(GraphicsDevice graphicsDevice)
        {
        }

        public void Dispose()
        {
            IsDisposed = true;
        }

        public void Begin()
        {
        }

        public void End()
        {
        }

        public void Draw(Texture2D texture, Vector2 position, Color color)
        {
            DrawCallCount++;
            LastTexture = texture;
            LastPosition = position;
            LastScale = 1f;
            LastEffects = SpriteEffects.None;
        }

        public void Draw(Texture2D texture, Rectangle destinationRectangle, Color color)
        {
            DrawCallCount++;
            LastTexture = texture;
            LastPosition = new Vector2(destinationRectangle.X, destinationRectangle.Y);
            LastScale = 1f;
            LastEffects = SpriteEffects.None;
        }

        public void Draw(Texture2D texture, Vector2 position, Rectangle? sourceRectangle, Color color,
            float rotation, Vector2 origin, float scale, SpriteEffects effects, float layerDepth)
        {
            DrawCallCount++;
            LastTexture = texture;
            LastPosition = position;
            LastScale = scale;
            LastEffects = effects;
        }

        public void DrawString(SpriteFont spriteFont, string text, Vector2 position, Color color)
        {
            DrawStringCallCount++;
            LastText = text;
            DrawnTexts.Add(text);
        }
    }

    public class SpriteFont
    {
    }
}

namespace Microsoft.Xna.Framework.Content
{
    using System.Collections.Generic;
    using Microsoft.Xna.Framework.Graphics;

    public class ContentLoadException : Exception
    {
        public ContentLoadException(string message)
            : base(message)
        {
        }

        public ContentLoadException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    public class ContentManager
    {
        private readonly Dictionary<string, object> assets = new Dictionary<string, object>();

        public string RootDirectory { get; set; }
        public string FailAssetName { get; set; }
        public Exception FailException { get; set; }

        public void SetAsset<T>(string assetName, T value) where T : class
        {
            assets[assetName] = value;
        }

        public T Load<T>(string assetName) where T : class
        {
            if (FailAssetName != null && FailAssetName == assetName && FailException != null)
            {
                throw FailException;
            }

            object existing;
            if (assets.TryGetValue(assetName, out existing))
            {
                return (T)existing;
            }

            if (typeof(T) == typeof(Texture2D))
            {
                Texture2D texture = new Texture2D(null, 32, 32, false, SurfaceFormat.Color);
                Color[] pixels = new Color[32 * 32];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color(255, 255, 255, 255);
                }
                texture.SetData(pixels);
                assets[assetName] = texture;
                return (T)(object)texture;
            }

            if (typeof(T) == typeof(SpriteFont))
            {
                SpriteFont font = new SpriteFont();
                assets[assetName] = font;
                return (T)(object)font;
            }

            throw new ContentLoadException("Test content manager has no asset: " + assetName);
        }
    }
}

namespace Microsoft.Xna.Framework.Input
{
    public enum Keys
    {
        Z,
        X,
        Enter,
        Left,
        Right,
        Up,
        Down,
        Escape,
        LeftAlt
    }

    public enum PlayerIndex
    {
        One
    }

    public enum ButtonState
    {
        Released,
        Pressed
    }

    public struct GamePadThumbSticks
    {
        public struct ThumbStick
        {
            public float X;
            public float Y;
        }

        public ThumbStick Left;
        public ThumbStick Right;
    }

    public struct GamePadButtons
    {
        public ButtonState A;
        public ButtonState Back;
    }

    public struct GamePadState
    {
        public GamePadThumbSticks ThumbSticks;
        public GamePadButtons Buttons;
    }

    public static class GamePad
    {
        public static GamePadState GetState(PlayerIndex playerIndex)
        {
            return new GamePadState();
        }
    }

    public struct KeyboardState
    {
        private readonly Keys[] keys;

        public KeyboardState(params Keys[] keys)
        {
            this.keys = keys;
        }

        public bool IsKeyDown(Keys key)
        {
            if (keys == null) return false;
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == key) return true;
            }
            return false;
        }

        public bool IsKeyUp(Keys key)
        {
            return !IsKeyDown(key);
        }
    }

    public static class Keyboard
    {
        public static KeyboardState Current { get; set; }

        public static KeyboardState GetState()
        {
            return Current;
        }
    }
}
