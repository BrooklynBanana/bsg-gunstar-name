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
        private const float Width = 420f;
        private const float Height = 172f;

        private static readonly Color panelColor = new Color(0.06f, 0.08f, 0.10f, 0.98f);
        private static readonly Color lineColor = new Color(0.55f, 0.65f, 0.70f, 1f);
        private static readonly Color fieldColor = new Color(0.14f, 0.18f, 0.21f, 1f);
        private static readonly Color hoverColor = new Color(0.24f, 0.31f, 0.36f, 1f);

        private ShipState gunstar;
        private string text;
        private int openedInFrame;
        private bool needsFocus;
        private GameObject mouseBlocker;

        private GUIStyle titleStyle;
        private GUIStyle fieldStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;

        public bool IsOpen => gunstar != null;

        TimeScaleType ITimeScaleSource.CurrentTimeScaleType => TimeScaleType.Paused;

        float ITimeScaleSource.CurrentVariableTimeScale => 0f;

        public void Open(ShipState ship)
        {
            gunstar = ship;
            text = ship.I18NName;
            openedInFrame = Time.frameCount;
            needsFocus = true;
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

            CreateStyles();
            // IMGUI has no DPI scaling.
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var panel = new Rect((Screen.width / scale - Width) / 2f, (Screen.height / scale - Height) / 2f, Width, Height);
            Fill(new Rect(panel.x - 1f, panel.y - 1f, panel.width + 2f, panel.height + 2f), lineColor);
            Fill(panel, panelColor);

            GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, Width - 40f, 24f), "Rename your gunstar", titleStyle);

            GUI.SetNextControlName(FieldName);
            text = GUI.TextField(new Rect(panel.x + 20f, panel.y + 48f, Width - 40f, 36f), text, GunstarName.MaxLength, fieldStyle);
            if (needsFocus && Event.current.type == EventType.Repaint)
            {
                FocusField();
            }

            string name = GunstarName.Clean(text);
            GUI.Label(new Rect(panel.x + 20f, panel.y + 90f, Width - 40f, 20f), Hint(name), hintStyle);

            GUI.enabled = name.Length > 0;
            bool save = GUI.Button(new Rect(panel.x + 20f, panel.yMax - 48f, 184f, 32f), "Save (Enter)", buttonStyle);
            GUI.enabled = true;
            bool cancel = GUI.Button(new Rect(panel.xMax - 204f, panel.yMax - 48f, 184f, 32f), "Cancel (Esc)", buttonStyle);
            if (save)
            {
                Save();
            }
            else if (cancel)
            {
                Close();
            }
        }

        private string Hint(string name)
        {
            if (name.Length == 0)
            {
                return "Please enter a name.";
            }
            // Spaces at the end are normal while typing.
            return name != text.TrimEnd() ? $"Will be saved as: {name}" : $"{text.Length} / {GunstarName.MaxLength}";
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

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void CreateStyles()
        {
            if (titleStyle != null)
            {
                return;
            }
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = Color.white;
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            hintStyle.normal.textColor = new Color(0.80f, 0.86f, 0.90f, 1f);
            fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 4, 4),
            };
            SetBackgrounds(fieldStyle, fieldColor, fieldColor);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            SetBackgrounds(buttonStyle, fieldColor, hoverColor);
        }

        private static void SetBackgrounds(GUIStyle style, Color normal, Color hover)
        {
            style.border = new RectOffset(0, 0, 0, 0);
            Texture2D normalTexture = SolidTexture(normal);
            Texture2D hoverTexture = SolidTexture(hover);
            foreach (GUIStyleState state in new[] { style.normal, style.focused, style.onNormal })
            {
                state.background = normalTexture;
                state.textColor = Color.white;
            }
            foreach (GUIStyleState state in new[] { style.hover, style.active })
            {
                state.background = hoverTexture;
                state.textColor = Color.white;
            }
        }

        private static Texture2D SolidTexture(Color color)
        {
            // Not saved with the scene, otherwise the textures would be unloaded with it.
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
