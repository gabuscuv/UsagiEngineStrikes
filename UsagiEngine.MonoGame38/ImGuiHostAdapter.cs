#if USAGI_TOOLS
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using ImGuiNET;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Structures;
using UsagiEngine.Tools;

namespace _4thof4th
{
    /// <summary>
    /// MonoGame 3.8.6.1 host adapter for the shared tools editor overlay.
    /// This file is compiled into the modern host only when UsagiTools=true.
    /// It owns the ImGui context, renderer/input resources, preview textures,
    /// and all per-frame CPU/GPU state save/restore.
    /// </summary>
    internal sealed class ImGuiHostOverlay : IDisposable
    {
        private readonly GraphicsDevice graphicsDevice;
        private readonly Game host;
        private readonly bool previousMouseVisible;
        private readonly ImGuiInputAdapter input;
        private readonly ImGuiMonoGameRenderer renderer;
        private readonly EditorOverlayUi ui;
        private readonly SceneEditorController controller;
        private readonly Dictionary<string, IntPtr> previewTextureIds = new Dictionary<string, IntPtr>(StringComparer.Ordinal);
        private readonly HashSet<string> failedPreviewPaths = new HashSet<string>(StringComparer.Ordinal);
        private ContentManager previewContent;
        private int previewGeneration;
        private bool mouseVisibilityApplied;
        private bool mouseShown;
        private bool disposed;

        public ImGuiHostOverlay(
            GraphicsDevice graphicsDevice,
            GameWindow window,
            IServiceProvider services,
            string contentRoot,
            Game host,
            GraphicsDeviceManager graphics)
        {
            if (graphicsDevice == null) throw new ArgumentNullException("graphicsDevice");
            if (window == null) throw new ArgumentNullException("window");
            if (host == null) throw new ArgumentNullException("host");
            if (graphics == null) throw new ArgumentNullException("graphics");
            this.graphicsDevice = graphicsDevice;
            this.host = host;
            previousMouseVisible = host.IsMouseVisible;
            string resolvedContentRoot = ResolveContentRoot(contentRoot);
            controller = SceneEditorController.Create(resolvedContentRoot);
            ui = new EditorOverlayUi(controller);
            ui.PreviewTextureProvider = GetPreviewTexture;
            ui.RuntimeHost = new EditorRuntimeHost(graphicsDevice, graphics, resolvedContentRoot);
            renderer = new ImGuiMonoGameRenderer(graphicsDevice);
            input = new ImGuiInputAdapter(window);
            previewGeneration = renderer.Generation;
            previewContent = new ContentManager(services, resolvedContentRoot);
            input.Enabled = ui.Visible;
            SyncMouseVisibility();
        }

        public bool IsOpen { get { return ui.Visible; } }

        public bool WantsMouseCapture
        {
            get
            {
                if (disposed || !ui.Visible) return false;
                return ImGui.GetIO().WantCaptureMouse;
            }
        }

        public bool WantsKeyboardCapture
        {
            get
            {
                if (disposed || !ui.Visible) return false;
                ImGuiIOPtr io = ImGui.GetIO();
                return io.WantCaptureKeyboard || io.WantTextInput;
            }
        }

        public void Toggle()
        {
            if (disposed) return;
            if (ui.Visible)
            {
                if (ui.RequestClose())
                {
                    input.Enabled = false;
                    input.Snapshot();
                }
                else
                {
                    input.Snapshot();
                }
            }
            else
            {
                ui.Show();
                input.Snapshot();
                input.Enabled = true;
            }
            SyncMouseVisibility();
        }

        public void Update(float deltaSeconds)
        {
            if (disposed || !ui.Visible)
            {
                input.Enabled = false;
                SyncMouseVisibility();
                return;
            }
            EnsurePreviewGeneration();
            input.Enabled = true;
            SyncMouseVisibility();
            renderer.BeginFrame(deltaSeconds, delegate(ImGuiIOPtr io)
            {
                input.Poll(io, graphicsDevice, ui.Visible);
            });
        }

        public void Draw()
        {
            if (disposed || !ui.Visible)
            {
                SyncMouseVisibility();
                return;
            }
            ui.Draw();
            SyncMouseVisibility();
            if (!ui.Visible)
            {
                input.Enabled = false;
                input.Snapshot();
            }
            renderer.Render();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                input.Dispose();
                ui.PreviewTextureProvider = null;
                ui.RuntimeHost = null;
                foreach (KeyValuePair<string, IntPtr> item in previewTextureIds)
                {
                    renderer.UnregisterExternalTexture(item.Value);
                }
                previewTextureIds.Clear();
                failedPreviewPaths.Clear();
                if (previewContent != null)
                {
                    previewContent.Dispose();
                    previewContent = null;
                }
            }
            finally
            {
                try
                {
                    if (host != null) host.IsMouseVisible = previousMouseVisible;
                }
                catch (Exception) { }
                renderer.Dispose();
            }
        }

        private void SyncMouseVisibility()
        {
            if (disposed || host == null) return;
            bool show = ui.Visible;
            if (mouseVisibilityApplied && show == mouseShown) return;
            host.IsMouseVisible = show || previousMouseVisible;
            mouseShown = show;
            mouseVisibilityApplied = true;
        }

        private IntPtr GetPreviewTexture(string logicalPath)
        {
            if (disposed || string.IsNullOrEmpty(logicalPath) || !IsSafeRelativePath(logicalPath))
            {
                return IntPtr.Zero;
            }
            EnsurePreviewGeneration();
            IntPtr existing;
            if (previewTextureIds.TryGetValue(logicalPath, out existing)) return existing;
            if (failedPreviewPaths.Contains(logicalPath)) return IntPtr.Zero;
            try
            {
                Texture2D texture = previewContent.Load<Texture2D>(logicalPath);
                if (texture == null)
                {
                    failedPreviewPaths.Add(logicalPath);
                    return IntPtr.Zero;
                }
                IntPtr id = renderer.RegisterExternalTexture(texture);
                previewTextureIds[logicalPath] = id;
                return id;
            }
            catch (Exception)
            {
                failedPreviewPaths.Add(logicalPath);
                return IntPtr.Zero;
            }
        }

        private void EnsurePreviewGeneration()
        {
            if (previewGeneration == renderer.Generation) return;
            previewTextureIds.Clear();
            failedPreviewPaths.Clear();
            if (previewContent != null)
            {
                previewContent.Unload();
            }
            previewGeneration = renderer.Generation;
        }

        private static string ResolveContentRoot(string root)
        {
            string candidate = string.IsNullOrEmpty(root) ? "Content" : root;
            if (!Path.IsPathRooted(candidate))
            {
                string underBase = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, candidate));
                if (Directory.Exists(underBase)) return underBase;
                return Path.GetFullPath(candidate);
            }
            return Path.GetFullPath(candidate);
        }

        private static bool IsSafeRelativePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path[0] == '/' || path[0] == '\\' || path.IndexOf(':') >= 0) return false;
            string[] segments = path.Split('/', '\\');
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i].Length == 0 || segments[i] == "." || segments[i] == "..") return false;
            }
            return true;
        }
    }

    internal sealed class ImGuiInputAdapter : IDisposable
    {
        private struct KeyMap
        {
            public Keys Key;
            public ImGuiKey ImGuiKey;

            public KeyMap(Keys key, ImGuiKey imGuiKey)
            {
                Key = key;
                ImGuiKey = imGuiKey;
            }
        }

        private readonly GameWindow window;
        private readonly EventHandler<TextInputEventArgs> textHandler;
        private readonly KeyMap[] keyMappings;
        private KeyboardState previousKeyboard;
        private MouseState previousMouse;
        private bool disposed;

        public bool Enabled { get; set; }

        public ImGuiInputAdapter(GameWindow window)
        {
            if (window == null) throw new ArgumentNullException("window");
            this.window = window;
            textHandler = OnTextInput;
            window.TextInput += textHandler;
            keyMappings = CreateKeyMappings();
            Snapshot();
        }

        public void Snapshot()
        {
            previousKeyboard = Keyboard.GetState();
            previousMouse = Mouse.GetState();
        }

        public void Poll(ImGuiIOPtr io, GraphicsDevice graphicsDevice, bool active)
        {
            if (disposed) return;
            KeyboardState keyboard = Keyboard.GetState();
            if (active && Enabled)
            {
                for (int i = 0; i < keyMappings.Length; i++)
                {
                    KeyMap mapping = keyMappings[i];
                    bool down = keyboard.IsKeyDown(mapping.Key);
                    bool wasDown = previousKeyboard.IsKeyDown(mapping.Key);
                    if (down != wasDown)
                    {
                        io.AddKeyEvent(mapping.ImGuiKey, down);
                    }
                }
            }
            previousKeyboard = keyboard;

            MouseState mouse = Mouse.GetState();
            if (active && Enabled)
            {
                float scaleX = 1f;
                float scaleY = 1f;
                Rectangle client = window.ClientBounds;
                Viewport viewport = graphicsDevice.Viewport;
                if (client.Width > 0 && viewport.Width > 0) scaleX = viewport.Width / (float)client.Width;
                if (client.Height > 0 && viewport.Height > 0) scaleY = viewport.Height / (float)client.Height;
                io.AddMousePosEvent(mouse.X * scaleX, mouse.Y * scaleY);

                bool left = mouse.LeftButton == ButtonState.Pressed;
                bool right = mouse.RightButton == ButtonState.Pressed;
                bool middle = mouse.MiddleButton == ButtonState.Pressed;
                bool x1 = mouse.XButton1 == ButtonState.Pressed;
                bool x2 = mouse.XButton2 == ButtonState.Pressed;
                if (left != (previousMouse.LeftButton == ButtonState.Pressed)) io.AddMouseButtonEvent(0, left);
                if (right != (previousMouse.RightButton == ButtonState.Pressed)) io.AddMouseButtonEvent(1, right);
                if (middle != (previousMouse.MiddleButton == ButtonState.Pressed)) io.AddMouseButtonEvent(2, middle);
                if (x1 != (previousMouse.XButton1 == ButtonState.Pressed)) io.AddMouseButtonEvent(3, x1);
                if (x2 != (previousMouse.XButton2 == ButtonState.Pressed)) io.AddMouseButtonEvent(4, x2);

                int wheelDelta = mouse.ScrollWheelValue - previousMouse.ScrollWheelValue;
                if (wheelDelta != 0)
                {
                    io.AddMouseWheelEvent(0f, wheelDelta / 120f);
                }
            }
            previousMouse = mouse;
        }

        private void OnTextInput(object sender, TextInputEventArgs e)
        {
            if (disposed || !Enabled) return;
            ImGuiIOPtr io = ImGui.GetIO();
            io.AddInputCharacterUTF16((ushort)e.Character);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Enabled = false;
            window.TextInput -= textHandler;
        }

        private static KeyMap[] CreateKeyMappings()
        {
            List<KeyMap> maps = new List<KeyMap>
            {
                new KeyMap(Keys.Tab, ImGuiKey.Tab),
                new KeyMap(Keys.Left, ImGuiKey.LeftArrow),
                new KeyMap(Keys.Right, ImGuiKey.RightArrow),
                new KeyMap(Keys.Up, ImGuiKey.UpArrow),
                new KeyMap(Keys.Down, ImGuiKey.DownArrow),
                new KeyMap(Keys.PageUp, ImGuiKey.PageUp),
                new KeyMap(Keys.PageDown, ImGuiKey.PageDown),
                new KeyMap(Keys.Home, ImGuiKey.Home),
                new KeyMap(Keys.End, ImGuiKey.End),
                new KeyMap(Keys.Insert, ImGuiKey.Insert),
                new KeyMap(Keys.Delete, ImGuiKey.Delete),
                new KeyMap(Keys.Back, ImGuiKey.Backspace),
                new KeyMap(Keys.Space, ImGuiKey.Space),
                new KeyMap(Keys.Enter, ImGuiKey.Enter),
                new KeyMap(Keys.Escape, ImGuiKey.Escape),
                new KeyMap(Keys.LeftControl, ImGuiKey.LeftCtrl),
                new KeyMap(Keys.LeftShift, ImGuiKey.LeftShift),
                new KeyMap(Keys.LeftAlt, ImGuiKey.LeftAlt),
                new KeyMap(Keys.LeftWindows, ImGuiKey.LeftSuper),
                new KeyMap(Keys.RightControl, ImGuiKey.RightCtrl),
                new KeyMap(Keys.RightShift, ImGuiKey.RightShift),
                new KeyMap(Keys.RightAlt, ImGuiKey.RightAlt),
                new KeyMap(Keys.RightWindows, ImGuiKey.RightSuper),
                new KeyMap(Keys.OemQuotes, ImGuiKey.Apostrophe),
                new KeyMap(Keys.OemComma, ImGuiKey.Comma),
                new KeyMap(Keys.OemMinus, ImGuiKey.Minus),
                new KeyMap(Keys.OemPeriod, ImGuiKey.Period),
                new KeyMap(Keys.OemQuestion, ImGuiKey.Slash),
                new KeyMap(Keys.OemSemicolon, ImGuiKey.Semicolon),
                new KeyMap(Keys.OemPlus, ImGuiKey.Equal),
                new KeyMap(Keys.OemOpenBrackets, ImGuiKey.LeftBracket),
                new KeyMap(Keys.OemPipe, ImGuiKey.Backslash),
                new KeyMap(Keys.OemCloseBrackets, ImGuiKey.RightBracket),
                new KeyMap(Keys.OemTilde, ImGuiKey.GraveAccent),
                new KeyMap(Keys.CapsLock, ImGuiKey.CapsLock),
                new KeyMap(Keys.Scroll, ImGuiKey.ScrollLock),
                new KeyMap(Keys.NumLock, ImGuiKey.NumLock),
                new KeyMap(Keys.PrintScreen, ImGuiKey.PrintScreen),
                new KeyMap(Keys.Pause, ImGuiKey.Pause),
                new KeyMap(Keys.F1, ImGuiKey.F1),
                new KeyMap(Keys.F2, ImGuiKey.F2),
                new KeyMap(Keys.F3, ImGuiKey.F3),
                new KeyMap(Keys.F4, ImGuiKey.F4),
                new KeyMap(Keys.F5, ImGuiKey.F5),
                new KeyMap(Keys.F6, ImGuiKey.F6),
                new KeyMap(Keys.F7, ImGuiKey.F7),
                new KeyMap(Keys.F8, ImGuiKey.F8),
                new KeyMap(Keys.F9, ImGuiKey.F9),
                new KeyMap(Keys.F10, ImGuiKey.F10),
                new KeyMap(Keys.F11, ImGuiKey.F11),
                new KeyMap(Keys.F12, ImGuiKey.F12),
                new KeyMap(Keys.D0, ImGuiKey._0),
                new KeyMap(Keys.D1, ImGuiKey._1),
                new KeyMap(Keys.D2, ImGuiKey._2),
                new KeyMap(Keys.D3, ImGuiKey._3),
                new KeyMap(Keys.D4, ImGuiKey._4),
                new KeyMap(Keys.D5, ImGuiKey._5),
                new KeyMap(Keys.D6, ImGuiKey._6),
                new KeyMap(Keys.D7, ImGuiKey._7),
                new KeyMap(Keys.D8, ImGuiKey._8),
                new KeyMap(Keys.D9, ImGuiKey._9)
            };
            for (int i = 0; i < 26; i++)
            {
                maps.Add(new KeyMap((Keys)((int)Keys.A + i), (ImGuiKey)((int)ImGuiKey.A + i)));
            }
            return maps.ToArray();
        }
    }

    internal sealed class ImGuiMonoGameRenderer : IDisposable
    {
        private readonly GraphicsDevice graphicsDevice;
        private readonly IntPtr fontTextureId = new IntPtr(1);
        private readonly Dictionary<IntPtr, Texture2D> textures = new Dictionary<IntPtr, Texture2D>();
        private ImGuiIOPtr io;
        private BasicEffect effect;
        private RasterizerState rasterizerState;
        private Texture2D fontTexture;
        private VertexPositionColorTexture[] vertices = new VertexPositionColorTexture[0];
        private short[] indices = new short[0];
        private short[] adjustedIndices = new short[0];
        private long nextTextureId = 2;
        private bool resourcesInvalid = true;
        private bool disposed;

        public int Generation { get; private set; }

        public ImGuiMonoGameRenderer(GraphicsDevice graphicsDevice)
        {
            if (graphicsDevice == null) throw new ArgumentNullException("graphicsDevice");
            this.graphicsDevice = graphicsDevice;
            graphicsDevice.DeviceReset += OnDeviceReset;
            ImGui.CreateContext();
            io = ImGui.GetIO();
            unsafe
            {
                io.NativePtr->IniFilename = null;
                io.NativePtr->LogFilename = null;
            }
            io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
            EnsureResources();
        }

        public void BeginFrame(float deltaSeconds, Action<ImGuiIOPtr> pollInput)
        {
            if (disposed) throw new ObjectDisposedException("ImGuiMonoGameRenderer");
            EnsureResources();
            io = ImGui.GetIO();
            Viewport viewport = graphicsDevice.Viewport;
            float width = Math.Max(1, viewport.Width);
            float height = Math.Max(1, viewport.Height);
            io.DisplaySize = new System.Numerics.Vector2(width, height);
            io.DisplayFramebufferScale = System.Numerics.Vector2.One;
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds <= 0f)
            {
                deltaSeconds = 1f / 60f;
            }
            io.DeltaTime = Math.Min(deltaSeconds, 0.1f);
            if (pollInput != null) pollInput(io);
            ImGui.NewFrame();
        }

        public void Render()
        {
            if (disposed) return;
            ImGui.Render();
            RenderDrawData(ImGui.GetDrawData());
        }

        public IntPtr RegisterExternalTexture(Texture2D texture)
        {
            if (texture == null) throw new ArgumentNullException("texture");
            if (disposed) throw new ObjectDisposedException("ImGuiMonoGameRenderer");
            IntPtr id = new IntPtr(nextTextureId++);
            textures[id] = texture;
            return id;
        }

        public void UnregisterExternalTexture(IntPtr id)
        {
            if (id == IntPtr.Zero || id == fontTextureId) return;
            textures.Remove(id);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                graphicsDevice.DeviceReset -= OnDeviceReset;
            }
            catch (Exception) { }
            ReleaseGraphicsResources();
            textures.Clear();
            try
            {
                ImGui.DestroyContext();
            }
            catch (Exception) { }
        }

        private void OnDeviceReset(object sender, EventArgs e)
        {
            ReleaseGraphicsResources();
            Generation++;
        }

        private void EnsureResources()
        {
            if (!resourcesInvalid) return;
            if (effect == null)
            {
                effect = new BasicEffect(graphicsDevice);
            }
            if (rasterizerState == null)
            {
                rasterizerState = new RasterizerState
                {
                    CullMode = CullMode.None,
                    ScissorTestEnable = true
                };
            }
            RebuildFontTexture();
            resourcesInvalid = false;
        }

        private void RebuildFontTexture()
        {
            if (fontTexture != null)
            {
                fontTexture.Dispose();
                fontTexture = null;
                textures.Remove(fontTextureId);
            }
            io = ImGui.GetIO();
            IntPtr pixels;
            int width;
            int height;
            int bytesPerPixel;
            io.Fonts.GetTexDataAsRGBA32(out pixels, out width, out height, out bytesPerPixel);
            int length = width * height * 4;
            byte[] data = new byte[length];
            Marshal.Copy(pixels, data, 0, length);
            fontTexture = new Texture2D(graphicsDevice, width, height, false, SurfaceFormat.Color);
            fontTexture.SetData(data);
            textures[fontTextureId] = fontTexture;
            io.Fonts.SetTexID(fontTextureId);
            io.Fonts.ClearTexData();
        }

        private void ReleaseGraphicsResources()
        {
            if (fontTexture != null)
            {
                fontTexture.Dispose();
                fontTexture = null;
            }
            textures.Clear();
            if (effect != null)
            {
                effect.Dispose();
                effect = null;
            }
            if (rasterizerState != null)
            {
                rasterizerState.Dispose();
                rasterizerState = null;
            }
            resourcesInvalid = true;
        }

        private void RenderDrawData(ImDrawDataPtr drawData)
        {
            if (!drawData.Valid || drawData.CmdListsCount == 0) return;
            EnsureResources();

            float displayWidth = Math.Max(1f, drawData.DisplaySize.X);
            float displayHeight = Math.Max(1f, drawData.DisplaySize.Y);
            Viewport savedViewport = graphicsDevice.Viewport;
            Rectangle savedScissor = graphicsDevice.ScissorRectangle;
            RasterizerState savedRasterizer = graphicsDevice.RasterizerState;
            BlendState savedBlend = graphicsDevice.BlendState;
            DepthStencilState savedDepth = graphicsDevice.DepthStencilState;
            SamplerState savedSampler = graphicsDevice.SamplerStates[0];

            try
            {
                graphicsDevice.Viewport = new Viewport(0, 0, (int)displayWidth, (int)displayHeight);
                graphicsDevice.BlendState = BlendState.NonPremultiplied;
                graphicsDevice.DepthStencilState = DepthStencilState.None;
                graphicsDevice.RasterizerState = rasterizerState;
                graphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;
                graphicsDevice.ScissorRectangle = new Rectangle(0, 0, (int)displayWidth, (int)displayHeight);

                effect.World = Matrix.Identity;
                effect.View = Matrix.Identity;
                effect.Projection = Matrix.CreateOrthographicOffCenter(0f, displayWidth, displayHeight, 0f, -1f, 1f);
                effect.VertexColorEnabled = true;
                effect.TextureEnabled = true;
                effect.LightingEnabled = false;

                for (int listIndex = 0; listIndex < drawData.CmdListsCount; listIndex++)
                {
                    ImDrawListPtr list = drawData.CmdLists[listIndex];
                    int vertexCount = list.VtxBuffer.Size;
                    int indexCount = list.IdxBuffer.Size;
                    if (vertexCount == 0 || indexCount == 0) continue;
                    EnsureVertexCapacity(vertexCount);
                    EnsureIndexCapacity(indexCount);
                    for (int i = 0; i < vertexCount; i++)
                    {
                        ImDrawVertPtr source = list.VtxBuffer[i];
                        uint color = source.col;
                        vertices[i] = new VertexPositionColorTexture(
                            new Vector3(source.pos.X, source.pos.Y, 0f),
                            new Color(
                                (byte)(color & 0xFF),
                                (byte)((color >> 8) & 0xFF),
                                (byte)((color >> 16) & 0xFF),
                                (byte)((color >> 24) & 0xFF)),
                            new Vector2(source.uv.X, source.uv.Y));
                    }
                    for (int i = 0; i < indexCount; i++)
                    {
                        indices[i] = unchecked((short)list.IdxBuffer[i]);
                    }

                    for (int cmdIndex = 0; cmdIndex < list.CmdBuffer.Size; cmdIndex++)
                    {
                        ImDrawCmdPtr command = list.CmdBuffer[cmdIndex];
                        if (command.UserCallback != IntPtr.Zero) continue;
                        int elementCount = (int)command.ElemCount;
                        if (elementCount <= 0) continue;
                        int indexOffset = (int)command.IdxOffset;
                        int vertexOffset = (int)command.VtxOffset;
                        if (indexOffset < 0 || indexOffset + elementCount > indexCount) continue;

                        short[] drawIndices = indices;
                        int drawIndexOffset = indexOffset;
                        if (vertexOffset != 0)
                        {
                            EnsureAdjustedIndexCapacity(elementCount);
                            for (int i = 0; i < elementCount; i++)
                            {
                                int value = (ushort)indices[indexOffset + i];
                                int absolute = value + vertexOffset;
                                if (absolute < 0 || absolute >= vertexCount) absolute = value;
                                adjustedIndices[i] = unchecked((short)absolute);
                            }
                            drawIndices = adjustedIndices;
                            drawIndexOffset = 0;
                        }

                        System.Numerics.Vector4 clip = command.ClipRect;
                        int left = Clamp((int)Math.Floor(clip.X), 0, (int)displayWidth);
                        int top = Clamp((int)Math.Floor(clip.Y), 0, (int)displayHeight);
                        int right = Clamp((int)Math.Ceiling(clip.Z), 0, (int)displayWidth);
                        int bottom = Clamp((int)Math.Ceiling(clip.W), 0, (int)displayHeight);
                        if (right <= left || bottom <= top) continue;
                        graphicsDevice.ScissorRectangle = new Rectangle(left, top, right - left, bottom - top);

                        Texture2D texture;
                        if (!textures.TryGetValue(command.TextureId, out texture))
                        {
                            texture = fontTexture;
                        }
                        if (texture == null) continue;
                        effect.Texture = texture;
                        for (int pass = 0; pass < effect.CurrentTechnique.Passes.Count; pass++)
                        {
                            effect.CurrentTechnique.Passes[pass].Apply();
                            graphicsDevice.DrawUserIndexedPrimitives(
                                PrimitiveType.TriangleList,
                                vertices,
                                0,
                                vertexCount,
                                drawIndices,
                                drawIndexOffset,
                                elementCount / 3);
                        }
                    }
                }
            }
            finally
            {
                graphicsDevice.Viewport = savedViewport;
                graphicsDevice.ScissorRectangle = savedScissor;
                graphicsDevice.RasterizerState = savedRasterizer;
                graphicsDevice.BlendState = savedBlend;
                graphicsDevice.DepthStencilState = savedDepth;
                graphicsDevice.SamplerStates[0] = savedSampler;
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private void EnsureVertexCapacity(int count)
        {
            if (vertices.Length < count) vertices = new VertexPositionColorTexture[count];
        }

        private void EnsureIndexCapacity(int count)
        {
            if (indices.Length < count) indices = new short[count];
        }

        private void EnsureAdjustedIndexCapacity(int count)
        {
            if (adjustedIndices.Length < count) adjustedIndices = new short[count];
        }
    }
}
#endif
