using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Multiverse.Hub;
using Object = UnityEngine.Object;

namespace Multiverse.EditorTools
{
    /// <summary>
    /// Membangun ulang scene Hub MainMenu.unity (5 kartu game, thumbnail 16:9, pill rekor, dialog keluar)
    /// tanpa menyentuh scene milik 5 game anggota.
    /// Menu: Tools > Multiverse > Build Hub Scene Only.
    /// Headless: Unity -batchmode -quit -projectPath . -executeMethod Multiverse.EditorTools.Sprint1SceneBuilder.BuildHubOnly
    /// </summary>
    public static class Sprint1SceneBuilder
    {
        private const string HubFolder = "Assets/Hub";
        private const string HubTexturesFolder = HubFolder + "/Textures";
        private const string AlpineHubThumbPath = HubTexturesFolder + "/T_HubThumb_AlpineProvingGround.png";

        private static Font font;

        [MenuItem("Tools/Multiverse/Build Hub Scene Only", false, 31)]
        public static void BuildHubOnly()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildHub();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Multiverse] Scene Hub MainMenu.unity berhasil dibangun.");
        }

        private static void BuildHub()
        {
            Scene scene = NewScene();
            Color bg = Hex("#1C1A17");
            Color panel = Hex("#2A2622");
            Color panelHover = Hex("#38332D");
            Color panelPressed = Hex("#4F4228");
            Color panelSelected = Hex("#2C4647");
            Color border = Hex("#474038");
            Color thumbFrameColor = Hex("#171512");
            Color recordPillBg = Hex("#1B1815");
            Color accent = Hex("#E0A526");
            Color text = Hex("#F2E8D5");
            Color text2 = Hex("#C6BEB2");
            Color textMuted = Hex("#9C948A");

            Camera cam = MakeCamera(bg, true, 5f, new Vector3(0f, 0f, -10f), Quaternion.identity);
            cam.gameObject.name = "Main Camera";

            GameObject hubGo = new GameObject("Hub");
            HubManager hub = hubGo.AddComponent<HubManager>();
            HubExitDialog exitDialog = hubGo.AddComponent<HubExitDialog>();

            EventSystem eventSystem = MakeEventSystem();
            Transform canvas = MakeCanvas("Canvas").transform;

            // Header rapi di area atas (Title: -48..-124, Divider: -132..-135, Subtitle: -148..-184)
            Text title = MakeText(canvas, "Title", "MULTIVERSE ARCADE", new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(1200f, 76f), 66, accent, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            Image titleDivider = MakeImage(canvas, "TitleDivider", new Color(accent.r, accent.g, accent.b, 0.75f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(280f, 3f));
            titleDivider.raycastTarget = false;
            MakeText(canvas, "Subtitle", "Pilih game  |  Panah kiri/kanan: pilih  |  Enter: main  |  Esc: keluar",
                new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(1400f, 36f), 24, textMuted, TextAnchor.MiddleCenter);

            string[] names =
            {
                "Alpine\nProving Ground",
                "Dragon Hunter",
                "Cozy Fruit\nCatcher",
                "Deep Sea\nExplorer",
                "Sky Glider"
            };
            string[] folders = { "AlpineProvingGround", "DragonHunter", "CozyFruitCatcher", "DeepSeaExplorer", "SkyGlider" };
            string[] descs =
            {
                "Uji Aero-Sled 3 lajur, hindari rintangan, kejar rekor jarak.",
                "Baca telegraf naga, roll, serang saat rentan.",
                "Tangkap buah, jaga combo, hindari bom.",
                "Selam terus, jaga oksigen dan baterai.",
                "Pantul ke atas, jangan jatuh dari layar."
            };
            string[] formats = { "Rekor: {0:0} m", "Rekor: {0:0} s", "Rekor: {0:0} poin", "Rekor: {0:0} m", "Rekor: {0:0} m" };
            string[] thumbs = { "#5C768D", "#6B5B45", "#B5D99C", "#164A6E", "#7FB3D5" };
            string[] cardAccents = { "#38A3D1", "#8C2F2F", "#B5D99C", "#2A7FA8", "#FF6B35" };
            UnityAction[] actions =
            {
                hub.LoadAlpineProvingGround, hub.LoadDragonHunter, hub.LoadCozyFruitCatcher, hub.LoadDeepSeaExplorer, hub.LoadSkyGlider
            };

            Sprite alpineThumbSprite = LoadOrConfigureHubSprite(AlpineHubThumbPath);

            GameObject firstCard = null;
            float cardWidth = 324f;
            float cardHeight = 510f;
            float spacing = 22f;
            float startX = -(cardWidth * 5f + spacing * 4f) * 0.5f + cardWidth * 0.5f;

            for (int i = 0; i < 5; i++)
            {
                Button card = MakeButton(canvas, "Card_" + folders[i], "", new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * (cardWidth + spacing), -8f), new Vector2(cardWidth, cardHeight),
                    panel, panelHover, panelPressed, panelSelected, text);
                UnityEventTools.AddPersistentListener(card.onClick, actions[i]);
                if (firstCard == null) firstCard = card.gameObject;

                Transform ct = card.transform;
                AddRectBorder(ct, border, 2f);

                Image topAccent = MakeImage(ct, "TopAccent", Hex(cardAccents[i]), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(cardWidth, 5f));
                topAccent.raycastTarget = false;

                Image thumbFrame = MakeImage(ct, "ThumbFrame", thumbFrameColor, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(292f, 166f));
                thumbFrame.raycastTarget = false;
                AddRectBorder(thumbFrame.transform, border, 1f);

                Image thumbImg = MakeImage(thumbFrame.transform, "Thumb",
                    (i == 0 && alpineThumbSprite != null) ? Color.white : Hex(thumbs[i]),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(288f, 162f));
                thumbImg.raycastTarget = false;
                if (i == 0 && alpineThumbSprite != null)
                {
                    thumbImg.sprite = alpineThumbSprite;
                    thumbImg.preserveAspect = false;
                }

                Text nameTxt = MakeText(ct, "Name", names[i], new Vector2(0.5f, 1f), new Vector2(0f, -204f), new Vector2(cardWidth - 36f, 76f), 27, text, TextAnchor.MiddleCenter, true);
                nameTxt.fontStyle = FontStyle.Bold;
                nameTxt.lineSpacing = 1.12f;

                Image divider = MakeImage(ct, "Divider", border, new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(cardWidth - 88f, 2f));
                divider.raycastTarget = false;

                Text descTxt = MakeText(ct, "Desc", descs[i], new Vector2(0.5f, 1f), new Vector2(0f, -306f), new Vector2(cardWidth - 44f, 96f), 21, text2, TextAnchor.UpperCenter, true);
                descTxt.lineSpacing = 1.15f;

                Image recordPill = MakeImage(ct, "RecordPill", recordPillBg, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(cardWidth - 40f, 48f));
                recordPill.raycastTarget = false;
                AddRectBorder(recordPill.transform, border, 1f);

                Text record = MakeText(recordPill.transform, "Record", "", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardWidth - 52f, 40f), 23, accent, TextAnchor.MiddleCenter);
                record.fontStyle = FontStyle.Bold;
                HubRecordLabel label = record.gameObject.AddComponent<HubRecordLabel>();
                SetString(label, "gameFolder", folders[i]);
                SetString(label, "format", formats[i]);
            }

            Button exitButton = MakeButton(canvas, "ExitButton", "Keluar", new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(240f, 56f),
                panel, panelHover, panelPressed, panelSelected, text);
            AddRectBorder(exitButton.transform, border, 2f);
            Text exitLabel = exitButton.GetComponentInChildren<Text>();
            if (exitLabel != null)
            {
                exitLabel.fontSize = 26;
                exitLabel.fontStyle = FontStyle.Bold;
            }
            UnityEventTools.AddPersistentListener(exitButton.onClick, exitDialog.Open);

            MakeText(canvas, "Footer", "Multiverse Team: Novendra, Muhammad Hanif, Azizah, Kaishan, Zidnii",
                new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1400f, 30f), 20, textMuted, TextAnchor.MiddleCenter);

            Image dialog = MakePanel(canvas, "ExitDialog", new Color(0f, 0f, 0f, 0.65f));
            Image box = MakeImage(dialog.transform, "Box", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 280f));
            AddRectBorder(box.transform, border, 2f);
            Text qTxt = MakeText(box.transform, "Question", "Keluar dari Multiverse Arcade?", new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(600f, 60f), 34, text, TextAnchor.MiddleCenter);
            qTxt.fontStyle = FontStyle.Bold;
            Button yes = MakeButton(box.transform, "Yes", "Ya", new Vector2(0.5f, 0f), new Vector2(-120f, 56f), new Vector2(200f, 58f), Hex("#3A352F"), Hex("#4A443D"), panelPressed, panelSelected, text);
            Button cancel = MakeButton(box.transform, "Cancel", "Batal", new Vector2(0.5f, 0f), new Vector2(120f, 56f), new Vector2(200f, 58f), Hex("#3A352F"), Hex("#4A443D"), panelPressed, panelSelected, text);
            AddRectBorder(yes.transform, border, 1f);
            AddRectBorder(cancel.transform, border, 1f);
            UnityEventTools.AddPersistentListener(yes.onClick, hub.QuitApplication);
            UnityEventTools.AddPersistentListener(cancel.onClick, exitDialog.Close);

            SetRef(exitDialog, "dialogPanel", dialog.gameObject);
            SetRef(exitDialog, "firstSelectedWhenOpen", cancel.gameObject);
            SetRef(exitDialog, "firstSelectedWhenClosed", firstCard);
            eventSystem.firstSelectedGameObject = firstCard;
            dialog.gameObject.SetActive(false);

            SaveScene(scene, SceneCatalog.HubScenePath);
        }

        private static Sprite LoadOrConfigureHubSprite(string assetPath)
        {
            if (!System.IO.File.Exists(assetPath))
            {
                return null;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (importer.isReadable)
                {
                    importer.isReadable = false;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                if (importer.maxTextureSize > 1024)
                {
                    importer.maxTextureSize = 1024;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Compressed)
                {
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void AddRectBorder(Transform parent, Color color, float thickness)
        {
            CreateBorderEdge(parent, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, color);
            CreateBorderEdge(parent, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), color);
            CreateBorderEdge(parent, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), color);
            CreateBorderEdge(parent, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, color);
        }

        private static void CreateBorderEdge(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static Scene NewScene()
        {
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void SaveScene(Scene scene, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new Exception("Gagal menyimpan scene: " + path);
            }
            Debug.Log("[Multiverse] Scene disimpan: " + path);
        }

        private static Camera MakeCamera(Color background, bool orthographic, float sizeOrFov, Vector3 position, Quaternion rotation)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = position;
            go.transform.rotation = rotation;
            Camera cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.orthographic = orthographic;
            if (orthographic) cam.orthographicSize = sizeOrFov;
            else cam.fieldOfView = sizeOrFov;
            return cam;
        }

        private static EventSystem MakeEventSystem()
        {
            GameObject go = new GameObject("EventSystem");
            EventSystem es = go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
            return es;
        }

        private static GameObject MakeCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static RectTransform MakeRect(Transform parent, string name, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text MakeText(Transform parent, string name, string content, Vector2 anchor, Vector2 position, Vector2 size,
            int fontSize, Color color, TextAnchor alignment, bool wrap = false)
        {
            RectTransform rt = MakeRect(parent, name, anchor, position, size);
            Text text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Image MakeImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rt = MakeRect(parent, name, anchor, position, size);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Image MakePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size,
            Color normal, Color highlighted, Color pressed, Color selected, Color textColor)
        {
            Image image = MakeImage(parent, name, Color.white, anchor, position, size);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = highlighted;
            colors.pressedColor = pressed;
            colors.selectedColor = selected;
            colors.disabledColor = normal;
            colors.fadeDuration = 0.1f;
            button.colors = colors;

            if (!string.IsNullOrEmpty(label))
            {
                Text text = MakeText(image.transform, "Label", label, new Vector2(0.5f, 0.5f), Vector2.zero, size, Mathf.RoundToInt(size.y * 0.5f), textColor, TextAnchor.MiddleCenter);
                text.raycastTarget = false;
            }

            return button;
        }

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                Debug.LogWarning("[Multiverse] Hex tidak valid: " + hex);
                return Color.magenta;
            }
            return c;
        }

        private static SerializedProperty Prop(Object target, string field, out SerializedObject so)
        {
            so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) Debug.LogError("[Multiverse] Field tidak ditemukan: " + target.GetType().Name + "." + field);
            return p;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            SerializedObject so;
            SerializedProperty p = Prop(target, field, out so);
            if (p == null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string field, string value)
        {
            SerializedObject so;
            SerializedProperty p = Prop(target, field, out so);
            if (p == null) return;
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
