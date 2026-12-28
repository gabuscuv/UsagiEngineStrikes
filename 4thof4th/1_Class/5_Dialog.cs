using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using _4thof4th.Utils;

namespace _4thof4th
{
    class Dialog : IDisposable
    {
        private NEIO neio = new NEIO();
        private Random random = new Random();
        private StringBuilder textonScreen;
        private string[] text;
        private Texture2D dialog = null;
        private bool kbr;
        private bool keyboardLedsRestored;
        private float[] acom;
        private int segmentIndex;
        private int segmentPosition;
        private string pendingOutput = "";
        private int pendingOutputPosition;
        private int wrapCounter;

        public Dialog(GraphicsDevice graphicsDevice, string text)
        {
            this.text = text.Split(';');
            acom = new float[2];
            textonScreen = new StringBuilder();
            List<Color> colorbg = new List<Color>();
            colorbg.Add(Color.TransparentBlack);
            List<Color> colorborder = new List<Color>();
            colorborder.Add(Color.Green);
            dialog = utils.CreateRoundedRectangleTexture(graphicsDevice, 230, 90, 4, 1, 0, colorbg, colorborder, 0f, 0f);
        }

        public bool Update(GameTime gameTime, KeyboardState keyboard)
        {
            if (keyboard.IsKeyDown(Keys.Enter))
            {
                ReleaseKeyboardLedsIfActive();
                return true;
            }
            if (segmentIndex >= text.Length)
            {
                ReleaseKeyboardLedsIfActive();
                return true;
            }

            float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (acom[0] > 0.01f)
            {
                if (HasTypingWork())
                {
                    DialogueToken token = new DialogueToken();
                    bool hasPending = pendingOutputPosition < pendingOutput.Length;
                    bool nextIsCommand = false;
                    if (!hasPending && DialogueParser.TryReadToken(
                        text[segmentIndex], segmentPosition, out token))
                    {
                        nextIsCommand = token.Kind == DialogueTokenKind.Command;
                    }

                    if (nextIsCommand)
                    {
                        ExecuteCommand(token);
                    }
                    else
                    {
                        TypeNextVisibleUnit();
                        acom[0] = 0f;
                    }
                }
                else if (keyboard.IsKeyDown(Keys.Z))
                {
                    AdvanceSegment();
                    if (segmentIndex >= text.Length)
                    {
                        ReleaseKeyboardLedsIfActive();
                        return true;
                    }
                }
            }

            if (kbr)
            {
                if (acom[1] > 0.5f)
                {
                    neio.KeyboardLedsController(random.Next(0, 3));
                    acom[1] = 0f;
                }
                acom[1] += elapsed;
            }
            acom[0] += elapsed;
            return false;
        }

        private bool HasTypingWork()
        {
            if (segmentIndex < 0 || segmentIndex >= text.Length) return false;
            if (pendingOutputPosition < pendingOutput.Length) return true;
            DialogueToken token;
            return DialogueParser.TryReadToken(text[segmentIndex], segmentPosition, out token);
        }

        private void ExecuteCommand(DialogueToken token)
        {
            string result = usagiscript(token.Value);
            segmentPosition = token.End;
            pendingOutput = result ?? "";
            pendingOutputPosition = 0;
        }

        private void TypeNextVisibleUnit()
        {
            if (segmentIndex < 0 || segmentIndex >= text.Length) return;

            string unit;
            if (pendingOutputPosition < pendingOutput.Length)
            {
                if (!DialogueParser.ReadTextUnit(
                    pendingOutput, ref pendingOutputPosition, out unit))
                {
                    return;
                }
            }
            else
            {
                DialogueToken token;
                if (!DialogueParser.TryReadToken(text[segmentIndex], segmentPosition, out token)
                    || token.Kind != DialogueTokenKind.Text)
                {
                    return;
                }
                unit = token.Value;
                segmentPosition = token.End;
            }

            textonScreen.Append(unit);
            if (wrapCounter++ > 18)
            {
                if (NextVisibleCharacterIsSpace())
                {
                    textonScreen.Append("\n");
                    wrapCounter = 0;
                }
            }
        }

        private bool NextVisibleCharacterIsSpace()
        {
            if (pendingOutputPosition < pendingOutput.Length)
            {
                return pendingOutput[pendingOutputPosition] == ' ';
            }
            if (segmentIndex < 0 || segmentIndex >= text.Length) return false;

            DialogueToken token;
            if (!DialogueParser.TryReadToken(text[segmentIndex], segmentPosition, out token))
            {
                return false;
            }
            return token.Kind == DialogueTokenKind.Text && token.Value == " ";
        }

        private void AdvanceSegment()
        {
            textonScreen.Clear();
            segmentIndex++;
            segmentPosition = 0;
            pendingOutput = "";
            pendingOutputPosition = 0;
            wrapCounter = 0;
        }

        /// <summary>
        /// Usagi Script - Sistema para habilitar y desactivar funciones del motor a nivel dialogo/script
        /// Normalmente funciones relacionadas con el NEIO (No-Ethical Input and Output) pero no reservado a dicho motor
        /// </summary>
        /// <param name="x">el comando, en formato _us_comando</param>
        public string usagiscript(String x)
        {
            switch (x)
            {
                case "_us_kbr_en":
                    kbr = true;
                    keyboardLedsRestored = false;
                    break;
                case "_us_kbr_dis":
                    ReleaseKeyboardLedsIfActive();
                    kbr = false;
                    break;
                case "_us_get_user":
                    return neio.getUser();
                case "_us_get_files":
                    String[] tmp = neio.getRandomNameFiles(5);
                    String finish = "";
                    for (int i = 0; i < tmp.GetLength(0); i++) finish += tmp[i] + ",";
                    return finish;
                case "_us_beep":
                    NeoRetroAudioEngine.beeperengine(new int[,] { { 32, 32 } });
                    break;
                case "_us_beep2":
                    NeoRetroAudioEngine.beeperengine(new int[,] { { 80, 1000 }, { 80, 1000 } });
                    break;
            }
            return null;
        }

        private void ReleaseKeyboardLedsIfActive()
        {
            if (kbr && !keyboardLedsRestored)
            {
                keyboardLedsRestored = true;
                neio.RestoreKeyboardLeds();
            }
        }

        public void Dispose()
        {
            ReleaseKeyboardLedsIfActive();
            if (dialog != null)
            {
                dialog.Dispose();
                dialog = null;
            }
        }

        public void Draw(Vector2 pos, SpriteBatch spriteBatch, SpriteFont font)
        {
            if (dialog != null) spriteBatch.Draw(dialog, pos, Color.White);
            spriteBatch.DrawString(font, textonScreen.ToString(), new Vector2(pos.X + 10, pos.Y + 20), Color.White);
        }
    }
}
