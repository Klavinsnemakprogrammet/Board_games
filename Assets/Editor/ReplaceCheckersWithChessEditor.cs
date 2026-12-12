using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ReplaceCheckersWithChessEditor
{
    [InitializeOnLoadMethod]
    private static void ReplaceCheckersWithChess()
    {
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Tools/Replace Checkers With Chess Pieces")]
    private static void RunFromMenu()
    {
        Run();
    }

    private static void Run()
    {
        string scenePath = "Assets/Scenes/Checkers.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject whitePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Chess Set/Prefabs/Chess Pawn White.prefab");
        GameObject blackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Chess Set/Prefabs/Chess Pawn Black.prefab");

        if (whitePrefab == null || blackPrefab == null)
        {
            Debug.LogError("Could not load the chess pawn prefabs.");
            return;
        }

        int replaced = 0;

        foreach (SpriteRenderer spriteRenderer in Object.FindObjectsByType<SpriteRenderer>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            GameObject original = spriteRenderer.gameObject;
            bool isWhite = original.name.StartsWith("Ivory Checker");
            bool isBlack = original.name.StartsWith("Red Checker");

            if (!isWhite && !isBlack)
            {
                continue;
            }

            if (original.transform.Find("Chess Pawn Replacement") != null)
            {
                spriteRenderer.enabled = false;
                continue;
            }

            GameObject pawn = (GameObject)PrefabUtility.InstantiatePrefab(
                isWhite ? whitePrefab : blackPrefab,
                original.scene);

            pawn.name = "Chess Pawn Replacement";
            pawn.transform.SetParent(original.transform.parent, false);
            pawn.transform.localPosition = original.transform.localPosition;
            pawn.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            pawn.transform.localScale = Vector3.one * 0.0045f;

            spriteRenderer.enabled = false;
            original.name = (isWhite ? "White " : "Black ") + "Chess Pawn " +
                            original.name.Substring(original.name.LastIndexOf(' ') + 1);
            replaced++;
        }

        if (replaced > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Replaced {replaced} checker pieces with 3D chess pawns.");
        }
    }
}
