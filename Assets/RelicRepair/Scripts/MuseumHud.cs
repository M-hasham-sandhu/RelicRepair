using UnityEngine;

namespace RelicRepair
{
    internal sealed class MuseumHud
    {
        internal enum Action { None, Gallery, Retry, Next, Detail, Standard, Wide }
        internal enum Brush { Detail, Standard, Wide }
        private const float LayoutWidth = 360;
        private const float LayoutHeight = 640;
        private const float WorkshopTop = 139;
        private const float ToolbarTop = 486;

        private static float LayoutScale => Mathf.Min(Screen.width / LayoutWidth, Screen.height / LayoutHeight);

        internal static bool IsArtifactArea(Vector2 screenPoint)
        {
            float scale = LayoutScale;
            float x = (screenPoint.x - (Screen.width - LayoutWidth * scale) / 2f) / scale;
            float y = (Screen.height - screenPoint.y - (Screen.height - LayoutHeight * scale) / 2f) / scale;
            return x >= 0 && x <= LayoutWidth && y >= WorkshopTop && y < ToolbarTop;
        }
        private static readonly Color Background = new(.045f, .07f, .11f);
        private static readonly Color Panel = new(.085f, .135f, .18f);
        private static readonly Color Mint = new(.53f, .89f, .80f);
        private static readonly Color Muted = new(.64f, .72f, .76f);
        private static readonly Color Paper = new(.93f, .95f, .92f);
        private static readonly Color Ink = new(.04f, .15f, .15f);

        private Matrix4x4 oldMatrix;
        private GUIStyle title;
        private GUIStyle subtitle;
        private GUIStyle detail;
        private GUIStyle button;
        private GUIStyle card;
        private Texture2D blueButton;
        private Texture2D greyButton;
        private Texture2D yellowButton;
        private Texture2D checkMark;

        internal void Begin()
        {
            oldMatrix = GUI.matrix;
            float scale = LayoutScale;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - 360 * scale) / 2, (Screen.height - 640 * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            if (title != null) return;
            title = Style(GUI.skin.label, 29, Paper, true);
            subtitle = Style(GUI.skin.label, 15, Paper, true);
            detail = Style(GUI.skin.label, 12, Muted, false);
            button = Style(GUI.skin.button, 13, Paper, true);
            button.border = new RectOffset(10, 10, 10, 10);
            card = new GUIStyle(button);
            blueButton = Resources.Load<Texture2D>("KenneyUI/blue-button");
            greyButton = Resources.Load<Texture2D>("KenneyUI/grey-button");
            yellowButton = Resources.Load<Texture2D>("KenneyUI/yellow-button");
            checkMark = Resources.Load<Texture2D>("KenneyUI/check-mark");
        }

        internal void End() => GUI.matrix = oldMatrix;

        internal int Gallery(int completed, int unlocked)
        {
            Draw(new Rect(0, 0, 360, 640), Background);
            GUI.Label(new Rect(22, 19, 316, 24), "THE MUSEUM WORKSHOP", detail);
            GUI.Label(new Rect(20, 42, 320, 42), "Relic Repair", title);
            GUI.Label(new Rect(22, 87, 316, 24), $"Collections   /   {completed} of 12 restored", subtitle);

            int selected = -1;
            string[] collections = { "City Archive", "Craft Gallery", "Treasury" };
            for (int group = 0; group < collections.Length; group++)
            {
                int top = 124 + group * 149;
                GUI.Label(new Rect(22, top, 316, 23), collections[group], detail);
                for (int slot = 0; slot < 4; slot++)
                {
                    int index = group * 4 + slot;
                    int x = 20 + slot % 2 * 163;
                    int y = top + 25 + slot / 2 * 55;
                    bool available = index < unlocked;
                    var rect = new Rect(x, y, 157, 49);
                    if (Press(rect, "", index == completed ? Mint : Panel, false, available))
                        selected = index;
                    var itemText = available ? Ink : new Color(.23f, .28f, .31f);
                    var status = index < completed ? "Restored" : available ? "Ready to restore" : "Locked";
                    Label(new Rect(x + 8, y + 5, 142, 22), $"{index + 1:00}  {ArtifactCatalog.Levels[index].Name}", detail, itemText);
                    Label(new Rect(x + 8, y + 24, 143, 20), status, detail, itemText);
                    if (index < completed && checkMark != null)
                        GUI.DrawTexture(new Rect(x + 132, y + 26, 13, 13), checkMark, ScaleMode.ScaleToFit);
                }
            }

            GUI.Label(new Rect(22, 588, 316, 27), "Restore each artifact to unlock the next.", detail);
            return selected;
        }

        internal Action Workshop(int level, int percent, bool complete, Brush selected, bool hasPrecisionDirt)
        {
            var artifact = ArtifactCatalog.Levels[level];
            Draw(new Rect(0, 0, LayoutWidth, WorkshopTop), Background);
            GUI.Label(new Rect(22, 19, 316, 24), artifact.Collection.ToUpperInvariant() + $"  /  {level + 1:00}", detail);
            GUI.Label(new Rect(20, 44, 321, 43), artifact.Name, title);
            GUI.Label(new Rect(22, 91, 316, 22), complete ? $"Fully revealed   /   {percent}% cleaned" : $"{percent}% cleaned   /   Goal {ArtifactCatalog.CompletionPercent}%", subtitle);
            Draw(new Rect(22, 120, 316, 5), Panel);
            Draw(new Rect(22, 120, 316 * percent / 100f, 5), Mint);

            Draw(new Rect(0, ToolbarTop, LayoutWidth, LayoutHeight - ToolbarTop), Background);
            if (complete)
            {
                bool final = level + 1 == ArtifactCatalog.Levels.Length;
                Label(new Rect(22, 534, 320, 25), final ? "Museum collection complete" : "Artifact restored", subtitle, Mint);
                if (Press(new Rect(20, 570, 100, 46), "Gallery", Panel)) return Action.Gallery;
                if (Press(new Rect(130, 570, 100, 46), "Retry", Panel)) return Action.Retry;
                if (!final && Press(new Rect(240, 570, 100, 46), "Next", Mint, true)) return Action.Next;
            }
            else
            {
                GUI.Label(new Rect(22, 489, 316, 24),
                    hasPrecisionDirt ? "Blue deposits need the Detail brush." : "Drag across the artifact to clean it.", detail);
                if (Press(new Rect(20, 518, 100, 40), "Detail", Panel, selected == Brush.Detail)) return Action.Detail;
                if (Press(new Rect(130, 518, 100, 40), "Standard", Panel, selected == Brush.Standard)) return Action.Standard;
                if (Press(new Rect(240, 518, 100, 40), "Wide", Panel, selected == Brush.Wide)) return Action.Wide;
                if (Press(new Rect(20, 570, 151, 46), "Gallery", Panel)) return Action.Gallery;
                if (Press(new Rect(189, 570, 151, 46), "Restart", Panel)) return Action.Retry;
            }
            return Action.None;
        }

        private bool Press(Rect rect, string text, Color fill, bool primary = false, bool available = true)
        {
            Texture2D texture = !available ? greyButton : primary || fill == Mint ? yellowButton : blueButton;
            if (texture == null) Draw(rect, fill);
            if (!available)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    card.normal.background = texture;
                    card.Draw(rect, GUIContent.none, false, false, false, false);
                }
                return false;
            }

            button.normal.background = button.hover.background = button.active.background = button.focused.background = texture;
            button.normal.textColor = button.hover.textColor = button.active.textColor =
                button.focused.textColor = Ink;
            return GUI.Button(rect, text, button);
        }

        private static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = style.normal.textColor;
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
            style.normal.textColor = previous;
        }

        private static void Draw(Rect rect, Color tint)
        {
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static GUIStyle Style(GUIStyle baseStyle, int fontSize, Color color, bool bold)
        {
            var style = new GUIStyle(baseStyle)
            {
                fontSize = fontSize,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal
            };
            style.normal.textColor = color;
            return style;
        }
    }
}
