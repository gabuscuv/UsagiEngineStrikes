using System;

namespace _4thof4th
{
    /// <summary>
    /// Engine-owned color value used at rendering/audio/input port boundaries;
    /// hosts translate it to/from MonoGame or other graphics APIs.
    /// </summary>
    public struct RenderColor
    {
        public byte R;
        public byte G;
        public byte B;
        public byte A;

        public RenderColor(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    public struct SpriteDrawCommand
    {
        public string AssetKey;
        public float X;
        public float Y;
        public int? SourceX;
        public int? SourceY;
        public int? SourceWidth;
        public int? SourceHeight;
        public float RotationRadians;
        public float OriginX;
        public float OriginY;
        public float Scale;
        public bool FlipHorizontally;
        public RenderColor Color;
        public float LayerDepth;
    }

    public struct TextDrawCommand
    {
        public string FontAssetKey;
        public string Text;
        public float X;
        public float Y;
        public RenderColor Color;
    }

    /// <summary>
    /// Host rendering port. Core emits logical commands while each MonoGame
    /// host supplies its own adapter and cached Texture2D/SpriteFont instances.
    /// </summary>
    public interface IRenderer2D
    {
        void DrawSprite(SpriteDrawCommand command);
        void DrawText(TextDrawCommand command);
    }

    /// <summary>
    /// Host PCM audio output port used by the shared software mixer/synth.
    /// </summary>
    public interface IAudioOutput : IDisposable
    {
        int SampleRate { get; }
        void Start();
        void Submit(float[] left, float[] right, int offset, int count);
        void Stop();
    }
}
