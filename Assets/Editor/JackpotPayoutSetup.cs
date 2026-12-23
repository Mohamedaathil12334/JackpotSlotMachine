using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Jackpot.Editor
{
    /// <summary>Builds a removable UI child on the scene instance, leaving ReelRig.prefab intact.</summary>
    public static class JackpotPayoutSetup
    {
        private static readonly Color Gold = new Color32(255, 207, 96, 255);
        private static readonly Color Ice = new Color32(144, 232, 255, 255);
        private static readonly Color Ink = new Color32(29, 18, 71, 255);
        private static readonly Color Panel = new Color32(24, 16, 63, 255);
        private static readonly Color Violet = new Color32(61, 49, 118, 255);
        private static readonly Color Muted = new Color32(207, 201, 240, 255);

        [MenuItem("Tools/Jackpot/Add Balance and Payouts")]
        public static void Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.name != "MainGame" ||
                PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("Open MainGame in the scene editor and stop Play Mode first.");
                return;
            }

            var rig = GameObject.Find("Canvas/SlotMachine/ReelRig");
            if (rig == null || rig.scene != scene || !rig.TryGetComponent<ReelSpinner>(out var spinner))
            {
                Debug.LogError("Expected Canvas > SlotMachine > ReelRig in the active MainGame scene.");
                return;
            }
            var existing = rig.GetComponentInChildren<CoinPanel>(true);
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("Balance and payouts are already installed.");
                return;
            }
            var sprites = new Sprite[4];
            for (int i = 0; i < sprites.Length; i++)
            {
                string path = $"Assets/Art/slot-symbol{i + 1}.png";
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprites[i] != null) continue;
                Debug.LogError("Expected a single sprite at " + path);
                return;
            }
            if (!ValidReels(spinner, sprites))
            {
                Debug.LogError("Check the three ReelRig strips, SpinButton and spin label before setup.");
                return;
            }

            var root = Node((RectTransform)rig.transform, "CoinPanel", 0, 0, 816, 624);
            try
            {
                Build(root, sprites);
                Undo.RegisterCreatedObjectUndo(root.gameObject, "Add balance and payouts");
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = root.gameObject;
                Debug.Log("CoinPanel added. Save MainGame, then press Play. No prefab changes required.");
            }
            catch
            {
                Object.DestroyImmediate(root.gameObject);
                throw;
            }
        }

        private static bool ValidReels(ReelSpinner spinner, Sprite[] sprites)
        {
            var rig = new SerializedObject(spinner);
            var reels = rig.FindProperty("reels");
            if (reels.arraySize != 3 || !rig.FindProperty("spinButton").objectReferenceValue ||
                !rig.FindProperty("spinLabel").objectReferenceValue) return false;
            for (int i = 0; i < 3; i++)
            {
                var reel = reels.GetArrayElementAtIndex(i).objectReferenceValue;
                if (!reel) return false;
                var strip = new SerializedObject(reel).FindProperty("strip");
                if (strip.arraySize != sprites.Length) return false;
                foreach (var symbol in sprites)
                {
                    bool found = false;
                    for (int j = 0; j < strip.arraySize; j++)
                        if (strip.GetArrayElementAtIndex(j).objectReferenceValue == symbol) found = true;
                    if (!found) return false;
                }
            }
            return true;
        }

        private static void Build(RectTransform root, Sprite[] sprites)
        {
            // Positions use the same 816 x 624 cabinet origin as the existing spin control.
            var wallet = Card(root, "Balance", -465, 250, 254, 122);
            Label(wallet, "Caption", "BALANCE", 0, 29, 210, 26, 18, Ice);
            var balance = Label(wallet, "Amount", CoinSession.StartingCoins + " G", 0, -15, 226, 54, 38, Gold);

            var table = Card(root, "Paytable", -465, -30, 254, 394);
            Label(table, "Caption", "PAYOUTS", 0, 160, 220, 30, 22, Color.white);
            Label(table, "Rule", "Match 3 on the center line", 0, 128, 232, 24, 16, Muted);
            var rows = new Image[4];
            var order = new[] { SlotSymbol.Seven, SlotSymbol.Bar, SlotSymbol.Bell, SlotSymbol.Cherry };
            for (int r = 0; r < order.Length; r++)
            {
                int index = (int)order[r];
                int y = 74 - r * 73;
                Paint(Node(table, "Divider" + r, 0, y + 36, 216, 2), Violet);
                var row = Node(table, order[r] + "Row", 0, y, 228, 64);
                rows[index] = Paint(row, Color.clear);
                for (int c = 0; c < 3; c++)
                {
                    var icon = Paint(Node(row, "Symbol" + c, -86 + 44 * c, 0, 40, 40), Color.white);
                    icon.sprite = sprites[index];
                    icon.preserveAspect = true;
                }
                Label(row, "Multiplier", CoinSession.Multiplier(order[r]) + "x", 72, 0, 78, 42, 25, Gold);
            }

            var menu = Card(root, "BetOptions", 480, 169, 232, 282);
            Label(menu, "Caption", "BET", 0, 105, 180, 30, 21, Ice);
            var buttons = new Button[CoinSession.Bets.Count];
            var labels = new Text[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                int bet = CoinSession.Bets[i];
                bool selected = bet == CoinSession.MinimumBet;
                var face = Node(menu, "Bet" + bet, 0, 45 - i * 70, 190, 54);
                Image fill = Paint(face, selected ? Gold : Violet);
                fill.raycastTarget = true;
                var button = face.gameObject.AddComponent<Button>();
                button.targetGraphic = fill;
                var colors = button.colors;
                colors.pressedColor = new Color(0.8f, 0.72f, 0.62f);
                colors.disabledColor = new Color(0.74f, 0.74f, 0.82f);
                button.colors = colors;
                labels[i] = Label(face, "Label", bet + " G", 0, 0, 172, 48, 24, selected ? Ink : Color.white);
                buttons[i] = button;
            }

            var result = Card(root, "Result", 480, -161, 232, 132);
            Label(result, "Caption", "RESULT", 0, 39, 200, 22, 15, Muted);
            var headline = Label(result, "Headline", "READY", 0, 3, 214, 38, 27, Ice);
            var detail = Label(result, "Detail", "Bet  " + CoinSession.MinimumBet + " G", 0, -36, 210, 28, 17, Muted);
            var data = new SerializedObject(root.gameObject.AddComponent<CoinPanel>());
            SetArray(data, "symbols", sprites);
            SetArray(data, "payoutRows", rows);
            SetArray(data, "betButtons", buttons);
            SetArray(data, "betLabels", labels);
            data.FindProperty("balance").objectReferenceValue = balance;
            data.FindProperty("headline").objectReferenceValue = headline;
            data.FindProperty("detail").objectReferenceValue = detail;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedObject data, string name, Object[] items)
        {
            var field = data.FindProperty(name);
            field.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                field.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static RectTransform Node(RectTransform parent, string name, int x, int y, int w, int h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var node = (RectTransform)go.transform;
            node.SetParent(parent, false);
            node.anchorMin = node.anchorMax = node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(w, h);
            node.anchoredPosition = new Vector2(x, y);
            return node;
        }

        private static RectTransform Card(RectTransform parent, string name, int x, int y, int w, int h)
        {
            var card = Node(parent, name, x, y, w, h);
            Paint(card, new Color32(128, 113, 211, 255));
            Paint(Node(card, "Surface", 0, 0, w - 4, h - 4), Panel);
            Paint(Node(card, "Edge", 0, h / 2 - 2, 52, 4), Ice);
            return card;
        }

        private static Image Paint(RectTransform node, Color color)
        {
            var image = node.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private static Text Label(RectTransform parent, string name, string value,
            int x, int y, int w, int h, int size, Color color)
        {
            var text = Node(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }
    }
}
