using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Adds "Circus" and "Checkers" buttons to the Leaderboard scene for picking which game's
// leaderboard is shown. They are copies of the leaderboard's name box, so they match its style.
public static class LeaderboardGameTabs
{
    private const string LeaderboardScenePath = "Assets/Scenes/LeaderboardScene.unity";

    private static readonly Vector2 TabSize = new Vector2(380f, 110f);
    private static readonly Vector2 CircusTabPosition = new Vector2(-950f, 170f);
    private static readonly Vector2 CheckersTabPosition = new Vector2(-950f, 30f);

    [MenuItem("Tools/Board Games/Add Leaderboard Game Tabs")]
    private static void AddTabs()
    {
        // Work on the Leaderboard scene without touching whatever scene is open now.
        Scene scene = SceneManager.GetSceneByPath(LeaderboardScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
        {
            scene = EditorSceneManager.OpenScene(LeaderboardScenePath, OpenSceneMode.Additive);
        }

        try
        {
            GameObject canvas = FindRoot(scene, "Canvas");
            Transform template = canvas != null ? canvas.transform.Find("Images/Playername") : null;
            LeaderboardScript leaderboard = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                leaderboard = root.GetComponentInChildren<LeaderboardScript>(true);
                if (leaderboard != null)
                {
                    break;
                }
            }

            if (template == null || leaderboard == null)
            {
                Debug.LogError("Leaderboard scene needs Canvas/Images/Playername and a LeaderboardScript.");
                return;
            }

            Transform oldTabs = canvas.transform.Find("GameTabs");
            if (oldTabs != null)
            {
                Object.DestroyImmediate(oldTabs.gameObject);
            }

            var tabs = new GameObject("GameTabs", typeof(RectTransform));
            var tabsRect = (RectTransform)tabs.transform;
            tabsRect.SetParent(canvas.transform, false);
            tabsRect.anchorMin = tabsRect.anchorMax = new Vector2(0.5f, 0.5f);
            tabsRect.anchoredPosition = Vector2.zero;
            tabsRect.sizeDelta = Vector2.zero;
            // Right after the leaderboard images, so the banner and fade overlay stay on top.
            tabsRect.SetSiblingIndex(template.parent.GetSiblingIndex() + 1);

            Button circus = MakeTab(template, tabsRect, "CircusTab", "Circus", CircusTabPosition);
            Button checkers = MakeTab(template, tabsRect, "CheckersTab", "Checkers", CheckersTabPosition);

            var serialized = new SerializedObject(leaderboard);
            serialized.FindProperty("circusTab").objectReferenceValue = circus;
            serialized.FindProperty("checkersTab").objectReferenceValue = checkers;
            serialized.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            if (openedHere)
            {
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("Added Circus / Checkers tabs to the Leaderboard scene" +
                      (openedHere ? " and saved it." : ". Save the scene to keep them."));
        }
        finally
        {
            if (openedHere)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    private static Button MakeTab(Transform template, Transform parent, string name, string label, Vector2 position)
    {
        GameObject tab = Object.Instantiate(template.gameObject, parent, false);
        tab.name = name;

        var rect = (RectTransform)tab.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = TabSize;

        var button = tab.AddComponent<Button>();
        button.targetGraphic = tab.GetComponent<Image>();

        TMP_Text text = tab.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.gameObject.name = "Label";
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            text.text = label;
            text.enableAutoSizing = false;
            text.fontSize = 60f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
        }

        return button;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name)
            {
                return root;
            }
        }

        return null;
    }
}
