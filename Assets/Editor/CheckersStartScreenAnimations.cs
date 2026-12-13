using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Gives the characters on the Checkers start game screen their idle (blinking) animations.
public static class CheckersStartScreenAnimations
{
    private const string WarriorControllerPath = "Assets/Animation/UI/Warrior1.controller";
    private const string FallenAngelControllerPath = "Assets/Animation/UI/FallenAngel(1).controller";

    [MenuItem("Tools/Board Games/Add Start Screen Idle Animations")]
    private static void AddIdleAnimations()
    {
        GameObject startScreen = FindInScene("startGameScreen");
        if (startScreen == null)
        {
            Debug.LogError("Could not find 'startGameScreen' in the open scene.");
            return;
        }

        var warrior = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(WarriorControllerPath);
        var fallenAngel = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FallenAngelControllerPath);
        if (warrior == null || fallenAngel == null)
        {
            Debug.LogError("Could not load the Warrior1 / FallenAngel(1) animator controllers.");
            return;
        }

        int added = 0;
        foreach (Image image in startScreen.GetComponentsInChildren<Image>(true))
        {
            // The character pictures are the Images showing a Warrior or Fallen Angel sprite.
            string spriteName = image.sprite != null ? image.sprite.name : "";
            RuntimeAnimatorController controller = null;
            if (spriteName.Contains("Warrior"))
            {
                controller = warrior;
            }
            else if (spriteName.Contains("Fallen_Angels"))
            {
                controller = fallenAngel;
            }

            if (controller == null)
            {
                continue;
            }

            Animator animator = image.GetComponent<Animator>();
            if (animator == null)
            {
                animator = Undo.AddComponent<Animator>(image.gameObject);
            }
            else
            {
                Undo.RecordObject(animator, "Set idle animation");
            }

            animator.runtimeAnimatorController = controller;
            // Keep animating even if the game is paused (time scale 0) on this screen.
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            EditorUtility.SetDirty(animator);
            Debug.Log($"Added {controller.name} idle animation to '{GetPath(image.transform)}'.");
            added++;
        }

        if (added == 0)
        {
            Debug.LogWarning("Found no Warrior or Fallen Angel character images on the start game screen.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(startScreen.scene);
    }

    // Adds CheckersStartScreen to the start game screen and links it to the two name boxes
    // and the Play button.
    [MenuItem("Tools/Board Games/Set Up Start Screen")]
    private static void SetUpStartScreen()
    {
        GameObject startScreen = FindInScene("startGameScreen");
        if (startScreen == null)
        {
            Debug.LogError("Could not find 'startGameScreen' in the open scene.");
            return;
        }

        TMP_InputField fallenAngelInput = null;
        TMP_InputField warriorInput = null;
        foreach (TMP_InputField input in startScreen.GetComponentsInChildren<TMP_InputField>(true))
        {
            // Tell the boxes apart by the character picture inside each one.
            foreach (Image image in input.GetComponentsInChildren<Image>(true))
            {
                string spriteName = image.sprite != null ? image.sprite.name : "";
                if (spriteName.Contains("Warrior"))
                {
                    warriorInput = input;
                }
                else if (spriteName.Contains("Fallen_Angels"))
                {
                    fallenAngelInput = input;
                }
            }
        }

        Button playButton = null;
        foreach (Button button in startScreen.GetComponentsInChildren<Button>(true))
        {
            if (button.name.Replace(" ", "").ToLowerInvariant() == "play")
            {
                playButton = button;
            }
        }

        if (fallenAngelInput == null || warriorInput == null || playButton == null)
        {
            Debug.LogError($"Start screen set-up incomplete. Fallen Angel name box: {Describe(fallenAngelInput)}, " +
                           $"Warrior name box: {Describe(warriorInput)}, Play button: {Describe(playButton)}.");
            return;
        }

        CheckersStartScreen screen = startScreen.GetComponent<CheckersStartScreen>();
        if (screen == null)
        {
            screen = Undo.AddComponent<CheckersStartScreen>(startScreen);
        }

        var serialized = new SerializedObject(screen);
        serialized.FindProperty("fallenAngelNameInput").objectReferenceValue = fallenAngelInput;
        serialized.FindProperty("warriorNameInput").objectReferenceValue = warriorInput;
        serialized.FindProperty("playButton").objectReferenceValue = playButton;
        serialized.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(startScreen.scene);
        Debug.Log($"Start screen set up. Fallen Angel name: {Describe(fallenAngelInput)}, " +
                  $"Warrior name: {Describe(warriorInput)}, Play: {Describe(playButton)}.");
    }

    private const string WarriorSpritePath =
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_1/Idle Blinking/0_Warrior_Idle Blinking_000.png";
    private const string FallenAngelSpritePath =
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_1/Idle Blinking/0_Fallen_Angels_Idle Blinking_000.png";

    // Adds CheckersWinScreen to the "Playerwin" window and links its text, character picture and buttons.
    [MenuItem("Tools/Board Games/Set Up Win Screen")]
    private static void SetUpWinScreen()
    {
        GameObject window = FindInScene("Playerwin");
        if (window == null)
        {
            Debug.LogError("Could not find 'Playerwin' in the open scene.");
            return;
        }

        TMP_Text text = null;
        foreach (TMP_Text candidate in window.GetComponentsInChildren<TMP_Text>(true))
        {
            if (candidate.name == "PlayerWinText" || text == null)
            {
                text = candidate;
            }
        }

        Image character = null;
        foreach (Image image in window.GetComponentsInChildren<Image>(true))
        {
            if (image.name == "PlayerCharater")
            {
                character = image;
            }
        }

        Button restart = null;
        Button home = null;
        foreach (Button button in window.GetComponentsInChildren<Button>(true))
        {
            string name = button.name.ToLowerInvariant();
            if (name.Contains("reset") || name.Contains("restart") || name.Contains("replay"))
            {
                restart = button;
            }
            else if (name.Contains("home") || name.Contains("menu"))
            {
                home = button;
            }
        }

        if (text == null || character == null || restart == null || home == null)
        {
            Debug.LogError($"Win screen set-up incomplete. Text: {Describe(text)}, character: {Describe(character)}, " +
                           $"restart button: {Describe(restart)}, home button: {Describe(home)}.");
            return;
        }

        CheckersWinScreen screen = window.GetComponent<CheckersWinScreen>();
        if (screen == null)
        {
            screen = Undo.AddComponent<CheckersWinScreen>(window);
        }

        var serialized = new SerializedObject(screen);
        serialized.FindProperty("winnerText").objectReferenceValue = text;
        serialized.FindProperty("winnerCharacter").objectReferenceValue = character;
        serialized.FindProperty("restartButton").objectReferenceValue = restart;
        serialized.FindProperty("homeButton").objectReferenceValue = home;
        serialized.FindProperty("warriorSprite").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Sprite>(WarriorSpritePath);
        serialized.FindProperty("warriorAnimation").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(WarriorControllerPath);
        serialized.FindProperty("fallenAngelSprite").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Sprite>(FallenAngelSpritePath);
        serialized.FindProperty("fallenAngelAnimation").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FallenAngelControllerPath);
        serialized.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(window.scene);
        Debug.Log($"Win screen set up. Text: {Describe(text)}, character: {Describe(character)}, " +
                  $"restart: {Describe(restart)}, home: {Describe(home)}.");
    }

    // The same cursor pictures the main menu uses (normal, over a button, clicking, over a prop).
    private static readonly string[] CursorTextureGuids =
    {
        "2e71a8202d3b4a3448ec85ced5a40265",
        "8ea795c067613354898068091ffc7130",
        "4766716444a965b449ef86e524455e71",
        "cecad95c851b97f40b105b30b0bfede3",
    };

    // Adds a "Cursor" object with CursorScript, set up like the one in the main menu.
    [MenuItem("Tools/Board Games/Add Game Cursor")]
    private static void AddGameCursor()
    {
        CursorScript cursorScript = Object.FindFirstObjectByType<CursorScript>(FindObjectsInactive.Include);
        if (cursorScript == null)
        {
            GameObject cursorObject = new GameObject("Cursor");
            Undo.RegisterCreatedObjectUndo(cursorObject, "Add game cursor");
            cursorScript = cursorObject.AddComponent<CursorScript>();
        }

        var textures = new Texture2D[CursorTextureGuids.Length];
        for (int i = 0; i < CursorTextureGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(CursorTextureGuids[i]);
            textures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (textures[i] == null)
            {
                Debug.LogError($"Could not load cursor texture {i} ('{path}').");
                return;
            }
        }

        Undo.RecordObject(cursorScript, "Set cursor textures");
        cursorScript.cursor = textures;
        EditorUtility.SetDirty(cursorScript);
        EditorSceneManager.MarkSceneDirty(cursorScript.gameObject.scene);
        Debug.Log($"Game cursor set up on '{GetPath(cursorScript.transform)}' with {textures.Length} cursor pictures.");
    }

    private static string Describe(Component component)
    {
        return component == null ? "NOT FOUND" : $"'{GetPath(component.transform)}'";
    }

    private static GameObject FindInScene(string name)
    {
        foreach (Transform transform in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (transform.name == name)
            {
                return transform.gameObject;
            }
        }

        return null;
    }

    private static string GetPath(Transform transform)
    {
        return transform.parent == null ? transform.name : $"{GetPath(transform.parent)}/{transform.name}";
    }
}
