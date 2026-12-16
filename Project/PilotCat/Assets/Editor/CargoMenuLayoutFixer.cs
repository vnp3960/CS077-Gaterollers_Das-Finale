using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// One-click fix for the cargo (Tab) menu layout, so text no longer overlaps or runs off the card.
// Menu: Pilot Cat > Fix Cargo Menu Layout (open MainScene first). It changes:
//   - the CargoActionRow prefab: column widths, spacing, text that shrinks to fit, highlight that fills the row
//   - CargoTierMenuPanel in the open scene: the card's layout groups, the Use Selected button and the footer text
// Nothing is built at runtime: everything stays a normal object you can tweak in the Inspector afterwards.
// Ctrl+Z undoes the scene part. Run it again any time; it gives the same result.
public static class CargoMenuLayoutFixer
{
    const string RowPrefabPath = "Assets/Prefabs/CargoActionRow.prefab";

    // Sizes (canvas pixels, 1920 x 1080 screen)
    const float CardWidth = 1100f, CardHeight = 540f;
    const float RowHeight = 74f;
    const float IconSize = 40f, TitleWidth = 330f, DetailWidth = 200f, StockWidth = 140f;
    const float BarHeight = 64f, ButtonWidth = 260f, ButtonHeight = 52f;

    [MenuItem("Pilot Cat/Fix Cargo Menu Layout")]
    static void Fix()
    {
        bool rowFixed = FixRowPrefab();
        bool panelFixed = FixPanelInOpenScene();

        string message =
            (rowFixed ? "Row prefab fixed.\n" : "Couldn't find " + RowPrefabPath + ".\n") +
            (panelFixed ? "Cargo menu fixed in this scene. Press Ctrl+S to save it."
                        : "Couldn't find CargoTierMenuPanel in the open scene. Open MainScene and run this again.");
        EditorUtility.DisplayDialog("Fix Cargo Menu Layout", message, "OK");
    }

    // ---------- one row (CargoActionRow prefab) ----------
    static bool FixRowPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath) == null) return false;

        GameObject root = PrefabUtility.LoadPrefabContents(RowPrefabPath);
        try
        {
            HorizontalLayoutGroup rowLayout = root.GetComponent<HorizontalLayoutGroup>();
            if (rowLayout != null) SetLayout(rowLayout, 16, 16, 8, 8, 16f, TextAnchor.MiddleLeft, false);

            LayoutElement rowSize = Get<LayoutElement>(root, false);
            rowSize.minHeight = RowHeight;
            rowSize.preferredHeight = RowHeight;
            rowSize.flexibleWidth = 1f;

            // The selection highlight sits behind the whole row instead of taking a column
            Transform highlight = Find(root.transform, "SelectedHighlight");
            if (highlight != null)
            {
                Get<LayoutElement>(highlight.gameObject, false).ignoreLayout = true;
                Stretch(highlight as RectTransform);
                Image highlightImage = highlight.GetComponent<Image>();
                if (highlightImage != null) highlightImage.raycastTarget = false;
            }

            Transform icon = Find(root.transform, "IconImage");
            if (icon != null)
            {
                LayoutElement e = Get<LayoutElement>(icon.gameObject, false);
                e.minWidth = IconSize; e.preferredWidth = IconSize; e.preferredHeight = IconSize; e.flexibleWidth = 0f;
                Image iconImage = icon.GetComponent<Image>();
                if (iconImage != null) iconImage.preserveAspect = true;
            }

            FixColumn(root.transform, "TitleText", TitleWidth, 0f, 16f, 25f, HorizontalAlignmentOptions.Left, false);
            FixColumn(root.transform, "DetailText", DetailWidth, 1f, 16f, 25f, HorizontalAlignmentOptions.Left, false);
            FixColumn(root.transform, "StockText", StockWidth, 0f, 16f, 25f, HorizontalAlignmentOptions.Right, false);

            // A layout group on a text object fights the row's layout; the stock text doesn't need one
            Transform stock = Find(root.transform, "StockText");
            if (stock != null)
            {
                HorizontalLayoutGroup stray = stock.GetComponent<HorizontalLayoutGroup>();
                if (stray != null) Object.DestroyImmediate(stray);
            }

            PrefabUtility.SaveAsPrefabAsset(root, RowPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return true;
    }

    static void FixColumn(Transform root, string name, float width, float flexible,
                          float minSize, float maxSize, HorizontalAlignmentOptions align, bool undo)
    {
        Transform t = Find(root, name);
        if (t == null) return;

        LayoutElement e = Get<LayoutElement>(t.gameObject, undo);
        e.minWidth = 0f;
        e.preferredWidth = width;
        e.flexibleWidth = flexible;

        TMP_Text text = t.GetComponent<TMP_Text>();
        if (text != null) FitText(text, minSize, maxSize, align);
    }

    // ---------- the card (CargoTierMenuPanel in the open scene) ----------
    static bool FixPanelInOpenScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject panel = FindInScene(scene, "CargoTierMenuPanel");
        if (panel == null) return false;

        Undo.RegisterFullObjectHierarchyUndo(panel, "Fix Cargo Menu Layout");

        Transform card = Find(panel.transform, "CardContainer");
        if (card != null)
        {
            RectTransform cardRect = card as RectTransform;
            if (cardRect != null) cardRect.sizeDelta = new Vector2(CardWidth, CardHeight);

            VerticalLayoutGroup cardLayout = card.GetComponent<VerticalLayoutGroup>();
            if (cardLayout != null) SetLayout(cardLayout, 28, 28, 24, 24, 12f, TextAnchor.UpperCenter, true);
        }

        Transform header = Find(panel.transform, "HeaderText");
        if (header != null)
        {
            LayoutElement e = Get<LayoutElement>(header.gameObject, true);
            e.preferredHeight = 44f;
            e.flexibleHeight = 0f;
        }

        Transform list = Find(panel.transform, "ItemListContainer");
        if (list != null)
        {
            // A Content Size Fitter inside a layout group fights it; the card's layout sizes the list now
            ContentSizeFitter fitter = list.GetComponent<ContentSizeFitter>();
            if (fitter != null) Undo.DestroyObjectImmediate(fitter);

            VerticalLayoutGroup listLayout = list.GetComponent<VerticalLayoutGroup>();
            if (listLayout != null) SetLayout(listLayout, 0, 0, 0, 0, 10f, TextAnchor.UpperCenter, true);

            LayoutElement e = Get<LayoutElement>(list.gameObject, true);
            e.preferredHeight = -1f;   // as tall as its rows
            e.flexibleHeight = 1f;     // and takes any spare room
        }

        Transform bar = Find(panel.transform, "ActionBar");
        if (bar != null)
        {
            HorizontalLayoutGroup barLayout = bar.GetComponent<HorizontalLayoutGroup>();
            if (barLayout != null) SetLayout(barLayout, 0, 0, 6, 6, 24f, TextAnchor.MiddleLeft, false);

            LayoutElement e = Get<LayoutElement>(bar.gameObject, true);
            e.minHeight = BarHeight;
            e.preferredHeight = BarHeight;
            e.flexibleHeight = 0f;
        }

        Transform button = Find(panel.transform, "ActivateButton");
        if (button != null)
        {
            LayoutElement e = Get<LayoutElement>(button.gameObject, true);
            e.minWidth = ButtonWidth;
            e.preferredWidth = ButtonWidth;
            e.preferredHeight = ButtonHeight;
            e.flexibleWidth = 0f;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) FitText(label, 18f, 32f, HorizontalAlignmentOptions.Center);
        }

        Transform footer = Find(panel.transform, "FooterStatusText");
        if (footer != null)
        {
            LayoutElement e = Get<LayoutElement>(footer.gameObject, true);
            e.minWidth = 0f;
            e.preferredWidth = 300f;
            e.flexibleWidth = 1f;    // takes the rest of the bar

            TMP_Text text = footer.GetComponent<TMP_Text>();
            if (text != null) FitText(text, 16f, 30f, HorizontalAlignmentOptions.Right);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        return true;
    }

    // ---------- helpers ----------
    // One line of text that shrinks to fit its box, and ends in "..." if it still can't
    static void FitText(TMP_Text text, float minSize, float maxSize, HorizontalAlignmentOptions align)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = minSize;
        text.fontSizeMax = maxSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.horizontalAlignment = align;
        text.verticalAlignment = VerticalAlignmentOptions.Middle;
        EditorUtility.SetDirty(text);
    }

    // The layout group sizes its children itself, so old sizes left on them can't push things off the card
    static void SetLayout(HorizontalOrVerticalLayoutGroup group, int left, int right, int top, int bottom,
                          float spacing, TextAnchor align, bool expandWidth)
    {
        group.padding = new RectOffset(left, right, top, bottom);
        group.spacing = spacing;
        group.childAlignment = align;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = expandWidth;
        group.childForceExpandHeight = false;
        EditorUtility.SetDirty(group);
    }

    static void Stretch(RectTransform rect)
    {
        if (rect == null) return;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static T Get<T>(GameObject go, bool undo) where T : Component
    {
        T c = go.GetComponent<T>();
        if (c != null) return c;
        return undo ? Undo.AddComponent<T>(go) : go.AddComponent<T>();
    }

    // Finds a child by name anywhere under parent, including switched-off ones
    static Transform Find(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static GameObject FindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform t = Find(root.transform, name);
            if (t != null) return t.gameObject;
        }
        return null;
    }
}