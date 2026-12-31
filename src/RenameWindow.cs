using System.Collections.Generic;
using AltShift.Exodus.LifeCycle;
using AltShift.Exodus.Scheduling;
using AltShift.Exodus.Ships;
using AltShift.GameObjects;
using UnityEngine;
using UnityEngine.UI;

namespace BsgGunstarName
{
    /// <summary>
    /// The game has no text input of its own, so this is a small IMGUI window. While it is open, the game is paused
    /// and its shortcuts are blocked with the game's own mechanisms, and an invisible canvas catches the mouse.
    /// </summary>
    internal sealed class RenameWindow : MonoBehaviour, IInteractionLocker, ITimeScaleSource
    {
        private const string FieldName = "BsgGunstarName.Field";
        private const float Width = 440f;
        private const float Height = 238f;
        private const float Margin = 22f;
        private const float EmblemSize = 48f;

        // Both are loaded by the game itself. They are only looked up by name and are not part of the mod.
        private const string EmblemName = "BSGIcon@4x";
        private const string PaperName = "Texture papier document";

        private static readonly string[] typewriterFonts = { "Courier New", "Liberation Mono", "DejaVu Sans Mono" };

        private static readonly Color inkColor = new Color(0.16f, 0.15f, 0.12f, 1f);
        private static readonly Color fadedInkColor = new Color(0.16f, 0.15f, 0.12f, 0.55f);
        private static readonly Color warningColor = new Color(0.55f, 0.13f, 0.10f, 1f);
        private static readonly Color paperColor = new Color(0.89f, 0.87f, 0.81f, 1f);
        private static readonly Color selectionColor = new Color(0.55f, 0.17f, 0.13f, 0.35f);

        private static readonly Vector2 fieldSize = new Vector2(Width - 2f * Margin, 34f);
        private static readonly Vector2 buttonSize = new Vector2(190f, 32f);

        private ShipState gunstar;
        private string text;
        private int openedInFrame;
        private bool needsFocus;
        private GameObject mouseBlocker;

        private readonly List<Texture2D> textures = new List<Texture2D>();
        private float textureScale;
        private Texture2D emblemSource;
        private Texture2D paperSource;
        private Texture2D panelTexture;
        private Texture2D emblemTexture;
        private GUIStyle titleStyle;
        private GUIStyle fieldStyle;
        private GUIStyle hintStyle;
        private GUIStyle textStyle;
        private GUIStyle approveStyle;
        private GUIStyle cancelStyle;

        public bool IsOpen => gunstar != null;

        TimeScaleType ITimeScaleSource.CurrentTimeScaleType => TimeScaleType.Paused;

        float ITimeScaleSource.CurrentVariableTimeScale => 0f;

        public void Open(ShipState ship)
        {
            gunstar = ship;
            text = ship.I18NName;
            openedInFrame = Time.frameCount;
            needsFocus = true;
            FindGameTextures();
            ExodusRootCoordinator.AddInteractionLocker(this);
            AbstractSingletonBehaviour<TimeScaleManager>.Instance.PushToStack(this);
            if (mouseBlocker == null)
            {
                mouseBlocker = CreateMouseBlocker();
            }
            mouseBlocker.SetActive(true);
        }

        private void Close()
        {
            gunstar = null;
            GUIUtility.keyboardControl = 0;
            mouseBlocker.SetActive(false);
            AbstractSingletonBehaviour<TimeScaleManager>.Instance.RemoveFromStack(this);
            ExodusRootCoordinator.RemoveInteractionLocker(this);
        }

        private void Save()
        {
            string name = GunstarName.Clean(text);
            if (name.Length == 0)
            {
                return;
            }
            ShipState ship = gunstar;
            Close();
            if (name != ship.I18NName)
            {
                GunstarName.Rename(ship, name);
            }
        }

        private void OnGUI()
        {
            // The key press that opened the window must not end up in the text field.
            if (!IsOpen || (Time.frameCount == openedInFrame && Event.current.isKey))
            {
                return;
            }
            if (Event.current.type == EventType.KeyDown)
            {
                switch (Event.current.keyCode)
                {
                    case KeyCode.Return:
                    case KeyCode.KeypadEnter:
                        Event.current.Use();
                        Save();
                        return;
                    case KeyCode.Escape:
                        Event.current.Use();
                        Close();
                        return;
                }
            }

            // IMGUI has no DPI scaling.
            float scale = Mathf.Max(1f, Screen.height / 720f);
            CreateStyles(scale);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            // Whole pixels keep the lines sharp.
            var panel = new Rect(
                Mathf.Round((Screen.width - Width * scale) / 2f) / scale,
                Mathf.Round((Screen.height - Height * scale) / 2f) / scale,
                Width,
                Height);
            GUI.DrawTexture(panel, panelTexture);

            float left = panel.x + Margin;
            float headerLeft = left;
            if (emblemTexture != null)
            {
                Draw(new Rect(left, panel.y + 14f, EmblemSize, EmblemSize), emblemTexture, inkColor);
                headerLeft += EmblemSize + 14f;
            }
            GUI.Label(new Rect(headerLeft, panel.y + 16f, 300f, 24f), "COLONIAL FLEET", titleStyle);
            GUI.Label(new Rect(headerLeft, panel.y + 38f, 300f, 20f), "Change of ship name", textStyle);
            Draw(new Rect(left, panel.y + 71f, fieldSize.x, 1.5f), Texture2D.whiteTexture, inkColor);

            GUI.Label(new Rect(left, panel.y + 82f, fieldSize.x, 20f), $"Current name: {gunstar.I18NName}", textStyle);

            string name = GunstarName.Clean(text);
            hintStyle.normal.textColor = name.Length == 0 ? warningColor : inkColor;
            GUI.Label(new Rect(left, panel.y + 106f, fieldSize.x, 20f), Hint(name), hintStyle);

            DrawField(new Rect(new Vector2(left, panel.y + 126f), fieldSize));

            GUI.enabled = name.Length > 0;
            bool save = GUI.Button(new Rect(new Vector2(left, panel.yMax - 52f), buttonSize), "Approve (Enter)", approveStyle);
            GUI.enabled = true;
            bool cancel = GUI.Button(new Rect(new Vector2(panel.xMax - Margin - buttonSize.x, panel.yMax - 52f), buttonSize), "Cancel (Esc)", cancelStyle);
            if (save)
            {
                Save();
            }
            else if (cancel)
            {
                Close();
            }
        }

        private void DrawField(Rect rect)
        {
            // The white cursor of the default skin is hard to see on paper. The skin is shared with other mods.
            GUISettings settings = GUI.skin.settings;
            Color previousCursor = settings.cursorColor;
            Color previousSelection = settings.selectionColor;
            settings.cursorColor = inkColor;
            settings.selectionColor = selectionColor;

            GUI.SetNextControlName(FieldName);
            text = GUI.TextField(rect, text, GunstarName.MaxLength, fieldStyle);
            if (needsFocus && Event.current.type == EventType.Repaint)
            {
                FocusField();
            }

            settings.cursorColor = previousCursor;
            settings.selectionColor = previousSelection;
        }

        private string Hint(string name)
        {
            if (name.Length == 0)
            {
                return "New name: please enter a name";
            }
            // Spaces at the end are normal while typing.
            return name != text.TrimEnd() ? $"Will be saved as: {name}" : $"New name ({text.Length} / {GunstarName.MaxLength}):";
        }

        private void FocusField()
        {
            if (GUI.GetNameOfFocusedControl() != FieldName)
            {
                GUI.FocusControl(FieldName);
                return;
            }
            // Everything is selected, so typing replaces the old name.
            var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
            editor.SelectAll();
            needsFocus = false;
        }

        private static GameObject CreateMouseBlocker()
        {
            var blocker = new GameObject("BsgGunstarName.MouseBlocker", typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
            DontDestroyOnLoad(blocker);
            var canvas = blocker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            return blocker;
        }

        private static void Draw(Rect rect, Texture2D texture, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = previous;
        }

        /// <summary>The window also works without them: plain paper and no emblem.</summary>
        private void FindGameTextures()
        {
            if (emblemSource != null && paperSource != null)
            {
                return;
            }
            foreach (Texture2D texture in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                if (emblemSource == null && texture.name == EmblemName)
                {
                    emblemSource = texture;
                    textureScale = 0f;
                }
                else if (paperSource == null && texture.name == PaperName)
                {
                    paperSource = texture;
                    textureScale = 0f;
                }
            }
        }

        private void CreateStyles(float scale)
        {
            if (titleStyle == null)
            {
                Font font = Font.CreateDynamicFontFromOSFont(typewriterFonts, 16);
                font.hideFlags = HideFlags.HideAndDontSave;
                textStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = false };
                textStyle.normal.textColor = inkColor;
                hintStyle = new GUIStyle(textStyle);
                titleStyle = new GUIStyle(textStyle) { fontSize = 18 };
                fieldStyle = new GUIStyle(GUI.skin.textField)
                {
                    font = font,
                    fontSize = 22,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(0, 0, 2, 4),
                };
                approveStyle = new GUIStyle(GUI.skin.button) { font = font, fontSize = 14, fontStyle = FontStyle.Bold };
                cancelStyle = new GUIStyle(approveStyle);
            }
            if (textureScale == scale)
            {
                return;
            }

            // The textures have the exact size on screen, so they are made again when the resolution changes.
            textureScale = scale;
            foreach (Texture2D texture in textures)
            {
                Destroy(texture);
            }
            textures.Clear();

            panelTexture = PanelTexture();
            emblemTexture = emblemSource == null ? null : Scaled(emblemSource, Pixels(EmblemSize), Pixels(EmblemSize));
            Texture2D field = DashedLineTexture(fieldSize);
            SetLook(fieldStyle, field, field, inkColor);
            SetLook(
                approveStyle,
                CutCornerTexture(buttonSize, 8f, new Color(0.55f, 0.17f, 0.13f, 1f), new Color(0.38f, 0.10f, 0.08f, 1f)),
                CutCornerTexture(buttonSize, 8f, new Color(0.68f, 0.23f, 0.18f, 1f), new Color(0.38f, 0.10f, 0.08f, 1f)),
                Color.white);
            SetLook(
                cancelStyle,
                CutCornerTexture(buttonSize, 8f, new Color(0.78f, 0.74f, 0.65f, 1f), fadedInkColor),
                CutCornerTexture(buttonSize, 8f, new Color(0.86f, 0.83f, 0.75f, 1f), inkColor),
                inkColor);
        }

        private static void SetLook(GUIStyle style, Texture2D normal, Texture2D hover, Color textColor)
        {
            style.border = new RectOffset(0, 0, 0, 0);
            foreach (GUIStyleState state in new[] { style.normal, style.focused, style.onNormal })
            {
                state.background = normal;
                state.textColor = textColor;
            }
            foreach (GUIStyleState state in new[] { style.hover, style.active })
            {
                state.background = hover;
                state.textColor = textColor;
            }
        }

        private int Pixels(float size) => Mathf.RoundToInt(size * textureScale);

        private Texture2D PanelTexture()
        {
            var size = new Vector2(Width, Height);
            if (paperSource == null)
            {
                return CutCornerTexture(size, 18f, paperColor, inkColor);
            }
            // Only the grain comes from the texture, its own color is a bit too pink for this.
            Color[] grain = Scaled(paperSource, Pixels(Width), Pixels(Height)).GetPixels();
            float average = 0f;
            foreach (Color pixel in grain)
            {
                average += pixel.grayscale / grain.Length;
            }
            for (int i = 0; i < grain.Length; i++)
            {
                grain[i] = paperColor * (grain[i].grayscale / Mathf.Max(average, 0.01f));
                grain[i].a = 1f;
            }
            return CutCornerTexture(size, 18f, paperColor, inkColor, grain);
        }

        /// <summary>
        /// A filled box with an outline and all four corners cut off, like the paper in the series.
        /// The optional pattern needs one color per pixel and replaces the fill color.
        /// </summary>
        private Texture2D CutCornerTexture(Vector2 size, float cut, Color fill, Color line, Color[] pattern = null)
        {
            int width = Pixels(size.x);
            int height = Pixels(size.y);
            float cutPixels = cut * textureScale;
            float lineWidth = Mathf.Max(1f, Mathf.Round(textureScale));
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float edgeY = Mathf.Min(y, height - 1 - y) + 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float edgeX = Mathf.Min(x, width - 1 - x) + 0.5f;
                    // Distance to the closest side or cut corner, negative outside of the box.
                    float distance = Mathf.Min(edgeX, edgeY, (edgeX + edgeY - cutPixels) * 0.7071f);
                    int index = y * width + x;
                    Color inside = pattern == null ? fill : pattern[index];
                    Color color = Color.Lerp(line, inside, distance - lineWidth + 0.5f);
                    color.a *= Mathf.Clamp01(distance + 0.5f);
                    pixels[index] = color;
                }
            }
            return NewTexture(width, height, pixels);
        }

        /// <summary>A transparent box with a dashed line at the bottom, like the field of a form.</summary>
        private Texture2D DashedLineTexture(Vector2 size)
        {
            int width = Pixels(size.x);
            int height = Pixels(size.y);
            int lineWidth = Mathf.Max(1, Pixels(1.5f));
            int dash = Mathf.Max(1, Pixels(5f));
            var pixels = new Color[width * height];
            for (int y = 0; y < lineWidth; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = x / dash % 2 == 0 ? inkColor : Color.clear;
                }
            }
            return NewTexture(width, height, pixels);
        }

        /// <summary>
        /// Copies a texture of the game in a new size. This runs on the GPU, because the originals are not readable.
        /// The source is cropped to the shape of the target.
        /// </summary>
        private Texture2D Scaled(Texture2D source, int width, int height)
        {
            float shape = (float)width / height * source.height / source.width;
            Vector2 crop = shape > 1f ? new Vector2(1f, 1f / shape) : new Vector2(shape, 1f);
            // Half the size per step, so that no pixels are skipped.
            int steps = Mathf.Max(0, Mathf.FloorToInt(Mathf.Log(source.width * crop.x / width, 2f)));
            RenderTexture current = RenderTexture.GetTemporary(width << steps, height << steps, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, current, crop, (Vector2.one - crop) / 2f);
            while (steps-- > 0)
            {
                RenderTexture half = RenderTexture.GetTemporary(width << steps, height << steps, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(current, half);
                RenderTexture.ReleaseTemporary(current);
                current = half;
            }

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = current;
            Texture2D result = NewTexture(width, height, null);
            result.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            result.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(current);
            return result;
        }

        private Texture2D NewTexture(int width, int height, Color[] pixels)
        {
            // Not saved with the scene, otherwise the textures would be unloaded with it.
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            if (pixels != null)
            {
                texture.SetPixels(pixels);
                texture.Apply();
            }
            textures.Add(texture);
            return texture;
        }
    }
}
