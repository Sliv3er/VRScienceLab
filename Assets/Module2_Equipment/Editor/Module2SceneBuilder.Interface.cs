using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VRScienceLab.Module2.EditorTools
{
    // World-space interfaces: the information board and two consoles around the main workbench.
    //   centre : laboratory information board (see Module2SceneBuilder.InformationBoard.cs),
    //            which also shows the measurement summary and the reset controls
    //   left   : sample console, right : robot console (see Module2SceneBuilder.Consoles.cs)
    // This file holds what the three share: the canvas and the UI building blocks.
    // One canvas unit is one millimetre, so a font size is the text height in millimetres.
    public static partial class Module2SceneBuilder
    {
        private static readonly Color UiTextColor = new Color(0.92f, 0.96f, 0.98f, 1f);

        private static Sprite uiSprite;
        private static Camera uiEventCamera;

        private static void BuildInterface(BuildContext context)
        {
            PrepareInterface(context);
            Transform root = new GameObject("Interface").transform;
            BuildInformationBoard(context, root);
            BuildSideBoards(context, root);
        }

        /// <summary>Shared sprite and the event camera of the world-space canvases (the headset camera of the XR rig).</summary>
        private static void PrepareInterface(BuildContext context)
        {
            uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            uiEventCamera = null;
            if (context.XRRig != null)
            {
                foreach (Camera camera in context.XRRig.GetComponentsInChildren<Camera>(true))
                {
                    if (camera.CompareTag("MainCamera") || uiEventCamera == null) uiEventCamera = camera;
                }
            }

            if (uiEventCamera == null)
            {
                Debug.LogWarning("[Module2SceneBuilder] No camera found for the interface canvases; they fall back to Camera.main at runtime.");
            }
        }

        /// <summary>The two side boards on floor stands, left and right of the workbench.</summary>
        private static void BuildSideBoards(BuildContext context, Transform root)
        {
            RectTransform left = CreateConsole(context.Palette, root, "Sample Console", "SAMPLE CONSOLE", -2.35f, 0.3f, -66f);
            BuildSampleConsole(context, left);

            RectTransform right = CreateConsole(context.Palette, root, "Robot Console", "ROBOT CONSOLE", 2.35f, 0.3f, 66f);
            BuildRobotConsole(context, right);
        }

        // ------------------------------------------------------------------
        // Canvas shared by the board and the consoles
        // ------------------------------------------------------------------

        /// <summary>
        /// World-space canvas of a screen, centred on <paramref name="root"/>: canvas, scaler, both
        /// raycasters, event camera and a background image that stops the controller rays.
        /// </summary>
        private static RectTransform CreateScreenCanvas(Transform root, Vector2 pixels, float scale, Color backgroundColor)
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(root, false);
            var rect = (RectTransform)canvasObject.transform;
            rect.sizeDelta = pixels;
            rect.localScale = Vector3.one * scale;
            rect.localPosition = Vector3.zero;

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;

            // Two raycasters, exactly like XRI's own "GameObject > XR > UI Canvas":
            // - GraphicRaycaster answers ordinary pointer events. The XR Interaction Simulator uses
            //   it to recognise a mouse click on a screen as a UI press; without it a click on a
            //   button is sent as a grip press and the button never fires. It also makes a plain
            //   mouse click work when no simulator is running.
            // - TrackedDeviceGraphicRaycaster answers the controller rays.
            // Both need an event camera on a world-space canvas.
            canvasObject.AddComponent<GraphicRaycaster>();
            canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            canvas.worldCamera = uiEventCamera;

            Image background = canvasObject.AddComponent<Image>();
            background.color = backgroundColor;
            background.raycastTarget = true;
            return rect;
        }

        // ------------------------------------------------------------------
        // UI building blocks (coordinates in pixels from the top-left corner)
        // ------------------------------------------------------------------

        private static RectTransform UiRect(string name, Transform parent, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Image UiImage(string name, Transform parent, float x, float y, float width, float height, Color color, bool rounded = true)
        {
            RectTransform rect = UiRect(name, parent, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (rounded && uiSprite != null)
            {
                image.sprite = uiSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 0.5f;
            }

            return image;
        }

        private static TextMeshProUGUI UiText(string name, Transform parent, float x, float y, float width, float height, string text, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
        {
            RectTransform rect = UiRect(name, parent, x, y, width, height);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            tmp.richText = true;
            return tmp;
        }

        private static Button UiButton(string name, Transform parent, float x, float y, float width, float height, string label, Color color, float fontSize = 27f)
        {
            Image image = UiImage(name, parent, x, y, width, height, color);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
            colors.pressedColor = new Color(0.7f, 1.6f, 1.8f, 1f);
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            TextMeshProUGUI text = UiText("Label", image.transform, 0f, 0f, width, height, label, fontSize, UiTextColor, FontStyles.Bold, TextAlignmentOptions.Center);
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = fontSize * 0.6f;
            return button;
        }

        private static void OnClick(Button button, UnityAction action)
        {
            UnityEventTools.AddPersistentListener(button.onClick, action);
        }

        private static void OnClick(Button button, UnityAction<int> action, int argument)
        {
            UnityEventTools.AddIntPersistentListener(button.onClick, action, argument);
        }
    }
}
