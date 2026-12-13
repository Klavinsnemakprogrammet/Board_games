using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Copies the pause menu (and the fade overlay it uses) from the Circus scene into the open scene,
// and adds the scripts that run them, set up the same way as in Circus.
public static class CopyPauseMenuFromCircus
{
    private const string CircusScenePath = "Assets/Scenes/Circus.unity";

    [MenuItem("Tools/Board Games/Copy Pause Menu From Circus")]
    private static void CopyPauseMenu()
    {
        Scene target = SceneManager.GetActiveScene();
        if (target.path == CircusScenePath)
        {
            Debug.LogError("Open the scene you want the pause menu in (not Circus) first.");
            return;
        }

        GameObject targetCanvas = FindRoot(target, "Canvas");
        if (targetCanvas == null)
        {
            Debug.LogError("The open scene needs a root object called 'Canvas' to put the pause menu on.");
            return;
        }

        // Anything already in the scene (pause menu, overlay, scripts) is kept; only missing parts are copied.
        Transform existingPause = targetCanvas.transform.Find("PauseMenu");

        Scene circus = EditorSceneManager.OpenScene(CircusScenePath, OpenSceneMode.Additive);
        try
        {
            GameObject circusCanvas = FindRoot(circus, "Canvas");
            Transform circusPause = circusCanvas != null ? circusCanvas.transform.Find("PauseMenu") : null;
            Transform circusOverlay = circusCanvas != null ? circusCanvas.transform.Find("Overlay") : null;
            GameObject pauseMenu;
            if (existingPause != null)
            {
                pauseMenu = existingPause.gameObject;
            }
            else
            {
                if (circusPause == null)
                {
                    Debug.LogError("Could not find Canvas/PauseMenu in the Circus scene.");
                    return;
                }

                pauseMenu = Object.Instantiate(circusPause.gameObject, targetCanvas.transform, false);
                pauseMenu.name = "PauseMenu";
                Undo.RegisterCreatedObjectUndo(pauseMenu, "Copy pause menu");
            }

            // The fade overlay sits on top of everything else on the canvas.
            // Only look in this scene: Circus is open too while copying, and has its own overlay.
            FadeScript fade = null;
            foreach (GameObject root in target.GetRootGameObjects())
            {
                fade = root.GetComponentInChildren<FadeScript>(true);
                if (fade != null)
                {
                    break;
                }
            }

            if (fade == null && circusOverlay != null)
            {
                GameObject overlay = Object.Instantiate(circusOverlay.gameObject, targetCanvas.transform, false);
                overlay.name = "Overlay";
                overlay.transform.SetAsLastSibling();
                Undo.RegisterCreatedObjectUndo(overlay, "Copy fade overlay");
                fade = overlay.GetComponent<FadeScript>();
            }

            // The scripts that open the menu (Escape) and run its buttons.
            GameObject holder = GameObject.Find("ScriptHolder");
            if (holder == null || holder.scene != target)
            {
                holder = new GameObject("ScriptHolder");
                SceneManager.MoveGameObjectToScene(holder, target);
                Undo.RegisterCreatedObjectUndo(holder, "Add ScriptHolder");
            }

            // (Unity objects can't use ??, so check for missing components explicitly.)
            SceneChangeScript sceneChange = holder.GetComponent<SceneChangeScript>();
            if (sceneChange == null)
            {
                sceneChange = Undo.AddComponent<SceneChangeScript>(holder);
            }

            sceneChange.fadeScript = fade;
            EditorUtility.SetDirty(sceneChange);

            PauseSceenScript pause = holder.GetComponent<PauseSceenScript>();
            if (pause == null)
            {
                pause = Undo.AddComponent<PauseSceenScript>(holder);
            }

            var serializedPause = new SerializedObject(pause);
            serializedPause.FindProperty("pauseMenu").objectReferenceValue = pauseMenu;
            serializedPause.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(target);
            Debug.Log($"Pause menu set up in '{target.name}'" +
                      (fade != null ? " with the fade overlay." : ", but found no fade overlay."));
        }
        finally
        {
            // Close Circus again without saving anything in it.
            EditorSceneManager.CloseScene(circus, true);
            SceneManager.SetActiveScene(target);
        }
    }

    // The same songs the music player has in MainMenu, Circus, Settings and Leaderboard.
    private static readonly string[] SongGuids =
    {
        "458dd8822518c4f37bc3edba9b6c57d9",
        "bea93a38b71b64b598109b3a3b1a0048",
        "5b1ed8fbe89154eaf96723b6e5f0aad3",
        "eb7f10105313640a18ce7926041a4d76",
    };

    // Adds the background music player (like the other scenes) and links the fade overlay
    // to the scripts that change scenes.
    [MenuItem("Tools/Board Games/Add Music And Fade")]
    private static void AddMusicAndFade()
    {
        Scene scene = SceneManager.GetActiveScene();

        // Music. MusicScript keeps one player alive between scenes, so this one only plays
        // if the game was started from this scene.
        MusicScript music = Object.FindFirstObjectByType<MusicScript>(FindObjectsInactive.Include);
        if (music == null)
        {
            GameObject musicObject = new GameObject("Music");
            Undo.RegisterCreatedObjectUndo(musicObject, "Add music");
            AudioSource source = musicObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            music = musicObject.AddComponent<MusicScript>();
        }

        var serializedMusic = new SerializedObject(music);
        SerializedProperty songs = serializedMusic.FindProperty("songs");
        songs.arraySize = SongGuids.Length;
        for (int i = 0; i < SongGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(SongGuids[i]);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogError($"Could not load song {i} ('{path}').");
                return;
            }

            songs.GetArrayElementAtIndex(i).objectReferenceValue = clip;
        }

        serializedMusic.ApplyModifiedProperties();

        // Fade.
        FadeScript fade = Object.FindFirstObjectByType<FadeScript>(FindObjectsInactive.Include);
        int linked = 0;
        if (fade == null)
        {
            Debug.LogError("No FadeScript (fade overlay) in this scene. Run 'Copy Pause Menu From Circus' first.");
        }
        else
        {
            foreach (SceneChangeScript sceneChange in Object.FindObjectsByType<SceneChangeScript>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Undo.RecordObject(sceneChange, "Assign fade script");
                sceneChange.fadeScript = fade;
                EditorUtility.SetDirty(sceneChange);
                linked++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Music player set up on '{music.name}' with {SongGuids.Length} songs. " +
                  $"Fade '{(fade != null ? fade.name : "none")}' linked to {linked} SceneChangeScript(s).");
    }

    // Button hover / click / dice sounds, the same as in the main menu.
    private static readonly string[] ButtonSoundGuids =
    {
        "aebae0e89d575dc43ae340319487ef87",
        "e5c0b5435124eee4a9bab0e4dc5c16b7",
        "8c8071df90d6549f8a33726c9a3fdb0a",
    };

    // A wooden "tock" for checkers pieces landing on the board.
    private const string MoveSoundGuid = "c230389cdba1a4d47bda71c4d0e2b6f9";

    // Adds button sounds (like the other scenes) and the checkers move sound.
    [MenuItem("Tools/Board Games/Add Sounds")]
    private static void AddSounds()
    {
        Scene scene = SceneManager.GetActiveScene();

        Soundeffects sounds = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            sounds = root.GetComponentInChildren<Soundeffects>(true);
            if (sounds != null)
            {
                break;
            }
        }

        if (sounds == null)
        {
            GameObject holder = FindRoot(scene, "ScriptHolder");
            if (holder == null)
            {
                holder = new GameObject("ScriptHolder");
                SceneManager.MoveGameObjectToScene(holder, scene);
                Undo.RegisterCreatedObjectUndo(holder, "Add ScriptHolder");
            }

            sounds = Undo.AddComponent<Soundeffects>(holder);
        }

        var clips = new AudioClip[ButtonSoundGuids.Length];
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(ButtonSoundGuids[i]));
            if (clips[i] == null)
            {
                Debug.LogError($"Could not load button sound {i}.");
                return;
            }
        }

        Undo.RecordObject(sounds, "Set button sounds");
        sounds.audioClips = clips;
        EditorUtility.SetDirty(sounds);

        string gameResult = "no CheckersGame in this scene";
        CheckersGame game = Object.FindFirstObjectByType<CheckersGame>(FindObjectsInactive.Include);
        if (game != null)
        {
            AudioClip move = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(MoveSoundGuid));
            var serializedGame = new SerializedObject(game);
            serializedGame.FindProperty("moveSound").objectReferenceValue = move;
            serializedGame.ApplyModifiedProperties();
            gameResult = move != null ? $"move sound '{move.name}'" : "move sound NOT FOUND";
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Sounds set up: button sounds on '{sounds.name}', {gameResult}.");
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
