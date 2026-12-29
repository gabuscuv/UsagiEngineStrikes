using Microsoft.Xna.Framework.Input;

namespace _4thof4th.Utils
{
    public static class InputEdges
    {
        public static bool JustPressed(bool previous, bool current)
        {
            return current && !previous;
        }

        public static bool FullscreenChordJustPressed(KeyboardState previous, KeyboardState current)
        {
            bool currentChord = current.IsKeyDown(Keys.LeftAlt) && current.IsKeyDown(Keys.Enter);
            bool previousChord = previous.IsKeyDown(Keys.LeftAlt) && previous.IsKeyDown(Keys.Enter);
            return JustPressed(previousChord, currentChord);
        }
    }
}
