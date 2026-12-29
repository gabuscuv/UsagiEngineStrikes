using System;
using System.IO;
using ImGuiNET;
using Structures;
using UsagiEngine.Tools;

namespace EditorToolsSmoke
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            string root = FindRepoRoot();
            string contentRoot = Path.Combine(root, "4thof4th", "Content");
            string iniPath = Path.Combine(Environment.CurrentDirectory, "imgui.ini");
            bool preexistingIni = File.Exists(iniPath);
            ImGui.CreateContext();
            try
            {
                ImGuiIOPtr io = ImGui.GetIO();
                unsafe
                {
                    io.NativePtr->IniFilename = null;
                    io.NativePtr->LogFilename = null;
                }
                io.DisplaySize = new System.Numerics.Vector2(1280f, 720f);
                io.DisplayFramebufferScale = System.Numerics.Vector2.One;
                io.DeltaTime = 1f / 60f;
                io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int width, out int height, out int bytesPerPixel);
                if (pixels == IntPtr.Zero || width <= 0 || height <= 0 || bytesPerPixel != 4)
                {
                    throw new InvalidOperationException("ImGui font atlas did not produce RGBA32 pixels.");
                }
                io.Fonts.SetTexID(new IntPtr(1));

                SceneEditorController controller = SceneEditorController.Create(contentRoot);
                EditorOverlayUi ui = new EditorOverlayUi(controller);
                ui.Show();
                bool drawDataReady = false;
                for (int frame = 0; frame < 3; frame++)
                {
                    ImGui.NewFrame();
                    ui.Draw();
                    ImGui.Render();
                    ImDrawDataPtr drawData = ImGui.GetDrawData();
                    if (!drawData.Valid) throw new InvalidOperationException("ImGui draw data invalid.");
                    if (drawData.CmdListsCount > 0 && drawData.TotalVtxCount > 0) drawDataReady = true;
                }
                if (!drawDataReady) throw new InvalidOperationException("Editor overlay produced no ImGui draw geometry.");

                if (!controller.Edit(delegate(SceneDocument doc)
                {
                    doc.Text = "smoke_us_beep_";
                }))
                {
                    throw new InvalidOperationException("Controller edit failed.");
                }
                if (ui.RequestClose())
                {
                    throw new InvalidOperationException("Dirty close should ask for confirmation instead of closing.");
                }
                if (!ui.Visible)
                {
                    throw new InvalidOperationException("Overlay should stay visible while dirty close is pending.");
                }
                for (int frame = 0; frame < 3; frame++)
                {
                    ImGui.NewFrame();
                    ui.Draw();
                    ImGui.Render();
                    ImDrawDataPtr drawData = ImGui.GetDrawData();
                    if (!drawData.Valid) throw new InvalidOperationException("ImGui modal draw data invalid.");
                }
                string preview = SceneEditorController.BuildDialoguePreviewText("hello _us_beep_ world");
                if (preview.IndexOf("(not executed)", StringComparison.Ordinal) < 0)
                {
                    throw new InvalidOperationException("Dialogue preview did not mark script commands as unexecuted.");
                }
            }
            finally
            {
                ImGui.DestroyContext();
            }
            if (!preexistingIni && File.Exists(iniPath))
            {
                throw new InvalidOperationException("Editor tool context wrote imgui.ini despite IniFilename=null.");
            }
            Console.WriteLine("Editor tools smoke passed (ImGui version " + ImGui.GetVersion() + ").");
            return 0;
        }

        private static string FindRepoRoot()
        {
            DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "Version.props"))) return dir.FullName;
                dir = dir.Parent;
            }
            return Directory.GetCurrentDirectory();
        }
    }
}
