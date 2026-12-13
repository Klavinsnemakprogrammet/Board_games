using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneChangeScript : MonoBehaviour
{
    // Scenes where Settings / Leaderboard open on top of the paused game instead of replacing it.
    private static readonly string[] GameplaySceneNames = { "Circus", "Checkers" };
    private static SceneChangeScript gameplaySceneChangeScript;
    private static Scene gameplayScene;
    private static FadeScript gameplayFadeScript;
    private static Camera[] gameplayCameras;
    private static bool[] gameplayCameraEnabledStates;
    private static Canvas[] gameplayCanvases;
    private static bool[] gameplayCanvasEnabledStates;
    private static EventSystem[] gameplayEventSystems;
    private static bool[] gameplayEventSystemEnabledStates;
    private static float gameplayTimeScale;
    private static bool returningToGameplay;

    public SaveLoadScript saveLoadScript;
    public FadeScript fadeScript;

    private void Start()
    {
        WireNamedButtons();
    }

    public void CloseGame()
    {
        StartCoroutine(Delay("quit", -1, "", -1));
    }
   public IEnumerator Delay(string action, int charIndex, string playerName, int playerCount)
    {
        if (string.Equals(action, "quit", StringComparison.OrdinalIgnoreCase))
        {
            yield return new WaitForSeconds(0.8f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            yield return fadeScript.FadeOut(0.3f);
            Application.Quit();
#endif


        }else if(string.Equals(action, "play", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.3f);
            saveLoadScript.SavePlayerData(charIndex, playerName, playerCount);
            SceneManager.LoadScene(1, LoadSceneMode.Single);
        } else if(string.Equals(action, "menu", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.3f);
            SceneManager.LoadScene(0, LoadSceneMode.Single);


        }else if(string.Equals(action, "settings", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.3f);
            saveLoadScript.SavePlayerData(charIndex, playerName, playerCount);
            SceneManager.LoadScene(1, LoadSceneMode.Single);
        }
        
    }
    public void ToMainMenu()
    {
        StartCoroutine(Delay("menu", -1, "", -1));
    }

    public void ExitGame()
    {
        StartCoroutine(Exit());
    }

    public void LoadSettings()
    {
        StartCoroutine(LoadAuxiliaryScene("SettingsScene"));
    }

    public void LoadCheckers()
    {
        StartCoroutine(LoadSceneAfterFade("Checkers"));
    }

    public void LoadLeaderboard()
    {
        StartCoroutine(LoadAuxiliaryScene("LeaderboardScene"));
    }

    public void LoadMainMenu()
    {
        if (returningToGameplay)
        {
            if (gameplaySceneChangeScript == null)
            {
                Debug.LogError("Cannot return to gameplay because its SceneChangeScript is unavailable.", this);
                return;
            }

            gameplaySceneChangeScript.StartCoroutine(gameplaySceneChangeScript.ReturnToGameplay(fadeScript));
            return;
        }

        StartCoroutine(LoadSceneAfterFade("MainMenu"));
    }

    public void ResumeGame()
    {
        PauseSceenScript pauseScript = FindFirstObjectByType<PauseSceenScript>(FindObjectsInactive.Include);
        if (pauseScript == null)
        {
            Debug.LogError("Cannot resume because no PauseSceenScript is present in the scene.", this);
            return;
        }

        pauseScript.ResumeGame();
    }

    private void WireNamedButtons()
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (button.onClick.GetPersistentEventCount() > 0)
            {
                continue;
            }

            switch (button.name.Replace(" ", "").Replace("_", "").ToLowerInvariant())
            {
                case "resume":
                    button.onClick.AddListener(ResumeGame);
                    break;
                case "mainmenu":
                case "mainmenubutton":
                case "backtohome":
                    button.onClick.AddListener(LoadMainMenu);
                    break;
                case "settings":
                    button.onClick.AddListener(LoadSettings);
                    break;
                case "checkers":
                case "checkersbutton":
                case "playcheckers":
                    button.onClick.AddListener(LoadCheckers);
                    break;
                case "leaderboard":
                case "leaderboardbutton":
                    button.onClick.AddListener(LoadLeaderboard);
                    break;
                case "replaybutton":
                case "replay":
                    button.onClick.AddListener(ReplayCurrentScene);
                    break;
                case "exit":
                case "exitbutton":
                case "quit":
                    button.onClick.AddListener(ExitGame);
                    break;
            }
        }
    }

    private void ReplayCurrentScene()
    {
        StartCoroutine(LoadSceneAfterFade(SceneManager.GetActiveScene().name));
    }

    private IEnumerator LoadSceneAfterFade(string sceneName)
    {
        if (fadeScript == null)
        {
            Debug.LogError("Cannot load scene because no FadeScript is assigned.", this);
            yield break;
        }

        yield return fadeScript.FadeOut(0.3f);
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator LoadAuxiliaryScene(string sceneName)
    {
        if (fadeScript == null)
        {
            Debug.LogError("Cannot load the scene because no FadeScript is assigned.", this);
            yield break;
        }

        yield return fadeScript.FadeOut(0.3f);
        Scene currentScene = SceneManager.GetActiveScene();
        if (System.Array.IndexOf(GameplaySceneNames, currentScene.name) < 0)
        {
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            yield break;
        }

        StoreGameplayState(currentScene);
        SetGameplayVisible(false);
        Time.timeScale = 0f;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (loadOperation == null)
        {
            Debug.LogError($"Could not start loading scene '{sceneName}'.", this);
            RestoreGameplayState();
            returningToGameplay = false;
            yield break;
        }

        yield return loadOperation;
        Scene auxiliaryScene = SceneManager.GetSceneByName(sceneName);
        if (!auxiliaryScene.IsValid() || !auxiliaryScene.isLoaded)
        {
            Debug.LogError($"Scene '{sceneName}' did not load.", this);
            RestoreGameplayState();
            returningToGameplay = false;
            yield break;
        }

        if (!SceneManager.SetActiveScene(auxiliaryScene))
        {
            Debug.LogError($"Could not make scene '{sceneName}' active.", this);
            yield return SceneManager.UnloadSceneAsync(auxiliaryScene);
            RestoreGameplayState();
            returningToGameplay = false;
        }
    }

    private IEnumerator ReturnToGameplay(FadeScript auxiliaryFadeScript)
    {
        if (auxiliaryFadeScript == null)
        {
            Debug.LogError("Cannot return to gameplay because no FadeScript is assigned.", this);
            yield break;
        }

        if (!gameplayScene.IsValid() || !gameplayScene.isLoaded)
        {
            Debug.LogError("Cannot return to gameplay because the gameplay scene is no longer loaded.", this);
            returningToGameplay = false;
            yield break;
        }

        yield return auxiliaryFadeScript.FadeOut(0.3f);
        Scene auxiliaryScene = SceneManager.GetActiveScene();
        if (!SceneManager.SetActiveScene(gameplayScene))
        {
            Debug.LogError("Could not make the gameplay scene active.", this);
            yield break;
        }

        AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(auxiliaryScene);
        if (unloadOperation == null)
        {
            Debug.LogError($"Could not unload scene '{auxiliaryScene.name}'.", this);
            yield break;
        }

        yield return unloadOperation;
        RestoreGameplayState();
        returningToGameplay = false;
    }

    private void StoreGameplayState(Scene scene)
    {
        gameplaySceneChangeScript = this;
        gameplayScene = scene;
        gameplayFadeScript = fadeScript;
        gameplayTimeScale = Time.timeScale;

        GameObject[] rootObjects = scene.GetRootGameObjects();
        gameplayCameras = GetSceneComponents<Camera>(rootObjects);
        gameplayCameraEnabledStates = new bool[gameplayCameras.Length];
        for (int i = 0; i < gameplayCameras.Length; i++)
        {
            gameplayCameraEnabledStates[i] = gameplayCameras[i].enabled;
        }

        gameplayCanvases = GetSceneComponents<Canvas>(rootObjects);
        gameplayCanvasEnabledStates = new bool[gameplayCanvases.Length];
        for (int i = 0; i < gameplayCanvases.Length; i++)
        {
            gameplayCanvasEnabledStates[i] = gameplayCanvases[i].enabled;
        }

        gameplayEventSystems = GetSceneComponents<EventSystem>(rootObjects);
        gameplayEventSystemEnabledStates = new bool[gameplayEventSystems.Length];
        for (int i = 0; i < gameplayEventSystems.Length; i++)
        {
            gameplayEventSystemEnabledStates[i] = gameplayEventSystems[i].enabled;
        }

        returningToGameplay = true;
    }

    private static T[] GetSceneComponents<T>(GameObject[] rootObjects) where T : Component
    {
        List<T> components = new List<T>();
        foreach (GameObject rootObject in rootObjects)
        {
            components.AddRange(rootObject.GetComponentsInChildren<T>(true));
        }

        return components.ToArray();
    }

    private static void SetGameplayVisible(bool isVisible)
    {
        if (gameplayCameras != null)
        {
            for (int i = 0; i < gameplayCameras.Length; i++)
            {
                if (gameplayCameras[i] != null)
                {
                    gameplayCameras[i].enabled = isVisible && gameplayCameraEnabledStates[i];
                }
            }
        }

        if (gameplayCanvases != null)
        {
            for (int i = 0; i < gameplayCanvases.Length; i++)
            {
                if (gameplayCanvases[i] != null)
                {
                    gameplayCanvases[i].enabled = isVisible && gameplayCanvasEnabledStates[i];
                }
            }
        }

        if (gameplayEventSystems != null)
        {
            for (int i = 0; i < gameplayEventSystems.Length; i++)
            {
                if (gameplayEventSystems[i] != null)
                {
                    gameplayEventSystems[i].enabled = isVisible && gameplayEventSystemEnabledStates[i];
                }
            }
        }
    }

    private static void RestoreGameplayState()
    {
        SetGameplayVisible(true);
        Time.timeScale = gameplayTimeScale;
        if (gameplayFadeScript != null)
        {
            gameplaySceneChangeScript.StartCoroutine(gameplayFadeScript.FadeIn(0.3f));
        }
    }

    IEnumerator Exit()
    {
        yield return new WaitForSecondsRealtime(0.8f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
