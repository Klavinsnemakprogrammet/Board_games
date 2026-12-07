using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;

public class LeaderboardScript : MonoBehaviour
{
    private const int DisplayLimit = 10;
    private const float DisplayHeight = 760f;
    private const string FileName = "leaderboard.txt";
    private const string FileHeader = "# Rolls - Player name (fewer rolls rank higher)";

    private TMP_Text leaderboardText;

    private sealed class ScoreEntry
    {
        public string PlayerName;
        public int Rolls;
    }

    private void Awake()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("The leaderboard scene requires a Canvas.", this);
            enabled = false;
            return;
        }

        Transform textTransform = canvas.transform.Find("Images/Playername/Text (TMP)");
        if (textTransform == null)
        {
            Debug.LogError("The leaderboard text object was not found.", this);
            enabled = false;
            return;
        }

        leaderboardText = textTransform.GetComponent<TMP_Text>();
        if (leaderboardText == null)
        {
            Debug.LogError("The leaderboard object must have a TextMeshPro component.", textTransform);
            enabled = false;
            return;
        }

        RectTransform textRect = leaderboardText.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 1f);
        textRect.anchorMax = new Vector2(0.5f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = new Vector2(0f, -10f);
        textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, DisplayHeight);

        leaderboardText.enableAutoSizing = false;
        leaderboardText.fontSize = 50f;
        leaderboardText.alignment = TextAlignmentOptions.Top;
        leaderboardText.richText = false;
        leaderboardText.overflowMode = TextOverflowModes.Overflow;
    }

    private void Start()
    {
        RefreshLeaderboard();
    }

    public static void RecordScore(string playerName, int rolls)
    {
        if (rolls < 0)
        {
            Debug.LogError("A leaderboard score cannot have a negative roll count.");
            return;
        }

        if (!TryLoadScores(out List<ScoreEntry> scores))
        {
            return;
        }

        scores.Add(new ScoreEntry
        {
            PlayerName = NormalizePlayerName(playerName),
            Rolls = rolls
        });
        SortScores(scores);
        TrySaveScores(scores);
    }

    private void RefreshLeaderboard()
    {
        if (!TryLoadScores(out List<ScoreEntry> scores))
        {
            leaderboardText.text = "Leaderboard could not be loaded.";
            return;
        }

        if (scores.Count == 0)
        {
            leaderboardText.text = "No scores yet.\nFinish a game to add the first score.";
            return;
        }

        StringBuilder text = new StringBuilder();
        int displayedCount = Mathf.Min(DisplayLimit, scores.Count);
        for (int i = 0; i < displayedCount; i++)
        {
            if (i > 0)
            {
                text.AppendLine();
            }

            text.Append(i + 1)
                .Append(". ")
                .Append(scores[i].PlayerName)
                .Append(" - ")
                .Append(scores[i].Rolls.ToString(CultureInfo.InvariantCulture))
                .Append(" rolls");
        }

        leaderboardText.text = text.ToString();
    }

    private static bool TryLoadScores(out List<ScoreEntry> scores)
    {
        scores = new List<ScoreEntry>();
        string filePath = GetFilePath();

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            if (!File.Exists(filePath))
            {
                TextAsset resourceFile = Resources.Load<TextAsset>("leaderboard");
                if (resourceFile == null)
                {
                    Debug.LogError("Assets/Resources/leaderboard.txt could not be loaded.");
                    return false;
                }

                File.WriteAllText(filePath, resourceFile.text, new UTF8Encoding(false));
            }

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int separator = line.IndexOf('\t');
                if (separator < 0
                    || !int.TryParse(
                        line.Substring(0, separator),
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int rolls)
                    || rolls < 0)
                {
                    Debug.LogWarning("Skipping malformed leaderboard entry on line " + (i + 1) + ".");
                    continue;
                }

                string playerName = line.Substring(separator + 1).Trim();
                if (playerName.Length == 0)
                {
                    Debug.LogWarning("Skipping leaderboard entry without a player name on line " + (i + 1) + ".");
                    continue;
                }

                scores.Add(new ScoreEntry { PlayerName = playerName, Rolls = rolls });
            }
        }
        catch (IOException exception)
        {
            Debug.LogError("Could not read the leaderboard file at " + filePath + ": " + exception.Message);
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError("Access to the leaderboard file was denied at " + filePath + ": " + exception.Message);
            return false;
        }

        SortScores(scores);
        return true;
    }

    private static bool TrySaveScores(List<ScoreEntry> scores)
    {
        string filePath = GetFilePath();
        List<string> lines = new List<string> { FileHeader };
        foreach (ScoreEntry score in scores)
        {
            lines.Add(
                score.Rolls.ToString(CultureInfo.InvariantCulture)
                + "\t"
                + score.PlayerName);
        }

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllLines(filePath, lines, new UTF8Encoding(false));
            Debug.Log("Leaderboard scores saved to " + filePath);
            return true;
        }
        catch (IOException exception)
        {
            Debug.LogError("Could not save the leaderboard file at " + filePath + ": " + exception.Message);
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError("Access to the leaderboard file was denied at " + filePath + ": " + exception.Message);
            return false;
        }
    }

    private static void SortScores(List<ScoreEntry> scores)
    {
        scores.Sort((left, right) =>
        {
            int rollComparison = left.Rolls.CompareTo(right.Rolls);
            return rollComparison != 0
                ? rollComparison
                : StringComparer.OrdinalIgnoreCase.Compare(left.PlayerName, right.PlayerName);
        });
    }

    private static string NormalizePlayerName(string playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName))
        {
            return "Player";
        }

        return playerName
            .Replace('\t', ' ')
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
    }

    private static string GetFilePath()
    {
        return Path.Combine(Application.persistentDataPath, FileName);
    }
}
