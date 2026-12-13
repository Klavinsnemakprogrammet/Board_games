using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardScript : MonoBehaviour
{
    private const int DisplayLimit = 10;
    // Each player gets their own copy of the black "Playername" box, stacked downwards.
    private const float RowGap = 0.12f;           // gap between rows, as a share of each row's slot
    private const float BottomMargin = 40f;       // space left above the bottom of the leaderboard
    private const string FileName = "leaderboard.txt";
    private const string FileHeader = "# Rolls - Player name (fewer rolls rank higher)";

    // Checkers: how many games each player has won, saved as "wins<TAB>name" lines.
    private const string CheckersFileName = "checkers_wins.txt";
    private const string CheckersFileHeader = "# Wins - Player name (more wins rank higher)";

    public enum GameBoard { Circus, Checkers }

    [Header("Game tabs (optional)")]
    [SerializeField] private Button circusTab;
    [SerializeField] private Button checkersTab;
    [SerializeField] private Color selectedTabColor = Color.white;
    [SerializeField] private Color otherTabColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    // Remembered while the game is running, so coming back shows the same board.
    private static GameBoard shownBoard = GameBoard.Circus;

    private RectTransform rowTemplate;
    private readonly List<RectTransform> rows = new List<RectTransform>();
    private float rowStep;
    private float rowHeight;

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

        rowTemplate = canvas.transform.Find("Images/Playername") as RectTransform;
        if (rowTemplate == null || rowTemplate.GetComponentInChildren<TMP_Text>(true) == null)
        {
            Debug.LogError("The leaderboard row (Images/Playername with a TextMeshPro text) was not found.", this);
            enabled = false;
            return;
        }

        // Fit DisplayLimit rows between the top of the first box and the bottom of the leaderboard.
        float top = rowTemplate.anchoredPosition.y + rowTemplate.rect.height * (1f - rowTemplate.pivot.y);
        float bottom = top - DisplayLimit * rowTemplate.rect.height;
        RectTransform background = canvas.transform.Find("Images/LeaderboardBackgroud") as RectTransform;
        if (background != null && background.parent == rowTemplate.parent)
        {
            bottom = background.anchoredPosition.y - background.rect.height * background.pivot.y + BottomMargin;
        }

        rowStep = Mathf.Min(rowTemplate.rect.height, (top - bottom) / DisplayLimit);
        rowHeight = rowStep * (1f - RowGap);

        rowTemplate.pivot = new Vector2(rowTemplate.pivot.x, 1f);
        rowTemplate.anchoredPosition = new Vector2(rowTemplate.anchoredPosition.x, top);
        rowTemplate.sizeDelta = new Vector2(rowTemplate.sizeDelta.x, rowHeight);

        TMP_Text templateText = rowTemplate.GetComponentInChildren<TMP_Text>(true);
        RectTransform textRect = templateText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(30f, 4f);
        textRect.offsetMax = new Vector2(-30f, -4f);
        templateText.enableAutoSizing = true;
        templateText.fontSizeMin = 18f;
        templateText.fontSizeMax = rowHeight * 0.6f;
        templateText.alignment = TextAlignmentOptions.Center;
        templateText.richText = false;
        templateText.overflowMode = TextOverflowModes.Ellipsis;
        templateText.textWrappingMode = TextWrappingModes.NoWrap;

        rows.Add(rowTemplate);
    }

    // Shows each line of text in its own row box; unused rows are hidden.
    private void ShowLines(string text)
    {
        string[] lines = text.Replace("\r", "").Split('\n');
        int count = Mathf.Min(lines.Length, DisplayLimit);

        while (rows.Count < count)
        {
            RectTransform row = Instantiate(rowTemplate, rowTemplate.parent, false);
            row.name = "Playername " + (rows.Count + 1);
            row.SetSiblingIndex(rowTemplate.GetSiblingIndex() + rows.Count);
            row.anchoredPosition = rowTemplate.anchoredPosition - new Vector2(0f, rowStep * rows.Count);
            rows.Add(row);
        }

        for (int i = 0; i < rows.Count; i++)
        {
            bool used = i < count;
            rows[i].gameObject.SetActive(used);
            if (used)
            {
                rows[i].GetComponentInChildren<TMP_Text>(true).text = lines[i];
            }
        }
    }

    private void Start()
    {
        if (circusTab != null)
        {
            circusTab.onClick.AddListener(() => ShowBoard(GameBoard.Circus));
        }

        if (checkersTab != null)
        {
            checkersTab.onClick.AddListener(() => ShowBoard(GameBoard.Checkers));
        }

        ShowBoard(shownBoard);
    }

    public void ShowCircus()
    {
        ShowBoard(GameBoard.Circus);
    }

    public void ShowCheckers()
    {
        ShowBoard(GameBoard.Checkers);
    }

    private void ShowBoard(GameBoard board)
    {
        shownBoard = board;
        TintTab(circusTab, board == GameBoard.Circus);
        TintTab(checkersTab, board == GameBoard.Checkers);

        if (board == GameBoard.Checkers)
        {
            RefreshCheckersLeaderboard();
        }
        else
        {
            RefreshLeaderboard();
        }
    }

    private void TintTab(Button tab, bool selected)
    {
        if (tab != null && tab.targetGraphic != null)
        {
            tab.targetGraphic.color = selected ? selectedTabColor : otherTabColor;
        }
    }

    // Adds one win for this player in checkers_wins.txt.
    public static void RecordCheckersWin(string playerName)
    {
        string name = NormalizePlayerName(playerName);
        Dictionary<string, int> wins = LoadCheckersWins();

        string existing = null;
        foreach (string key in wins.Keys)
        {
            // "anna" and "Anna" count as the same player.
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                existing = key;
                break;
            }
        }

        if (existing != null)
        {
            wins[existing]++;
        }
        else
        {
            wins[name] = 1;
        }

        string filePath = GetFilePath(CheckersFileName);
        List<string> lines = new List<string> { CheckersFileHeader };
        foreach (KeyValuePair<string, int> entry in SortedByWins(wins))
        {
            lines.Add(entry.Value.ToString(CultureInfo.InvariantCulture) + "\t" + entry.Key);
        }

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllLines(filePath, lines, new UTF8Encoding(false));
            Debug.Log("Checkers win saved to " + filePath);
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogError("Could not save the checkers wins file at " + filePath + ": " + exception.Message);
        }
    }

    private void RefreshCheckersLeaderboard()
    {
        List<KeyValuePair<string, int>> wins = SortedByWins(LoadCheckersWins());
        if (wins.Count == 0)
        {
            ShowLines("No checkers wins yet.\nWin a game of checkers to get on the board.");
            return;
        }

        StringBuilder text = new StringBuilder();
        int displayedCount = Mathf.Min(DisplayLimit, wins.Count);
        for (int i = 0; i < displayedCount; i++)
        {
            if (i > 0)
            {
                text.AppendLine();
            }

            int count = wins[i].Value;
            text.Append(i + 1)
                .Append(". ")
                .Append(wins[i].Key)
                .Append(" - ")
                .Append(count.ToString(CultureInfo.InvariantCulture))
                .Append(count == 1 ? " win" : " wins");
        }

        ShowLines(text.ToString());
    }

    private static Dictionary<string, int> LoadCheckersWins()
    {
        var wins = new Dictionary<string, int>();
        string filePath = GetFilePath(CheckersFileName);
        if (!File.Exists(filePath))
        {
            return wins;
        }

        try
        {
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
                    || !int.TryParse(line.Substring(0, separator), NumberStyles.None,
                        CultureInfo.InvariantCulture, out int count))
                {
                    Debug.LogWarning("Skipping malformed checkers wins entry on line " + (i + 1) + ".");
                    continue;
                }

                string name = line.Substring(separator + 1).Trim();
                if (name.Length > 0)
                {
                    wins[name] = wins.TryGetValue(name, out int previous) ? previous + count : count;
                }
            }
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogError("Could not read the checkers wins file at " + filePath + ": " + exception.Message);
        }

        return wins;
    }

    private static List<KeyValuePair<string, int>> SortedByWins(Dictionary<string, int> wins)
    {
        var sorted = new List<KeyValuePair<string, int>>(wins);
        sorted.Sort((left, right) =>
        {
            int byWins = right.Value.CompareTo(left.Value);
            return byWins != 0 ? byWins : StringComparer.OrdinalIgnoreCase.Compare(left.Key, right.Key);
        });
        return sorted;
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
            ShowLines("Leaderboard could not be loaded.");
            return;
        }

        if (scores.Count == 0)
        {
            ShowLines("No scores yet.\nFinish a game to add the first score.");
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

        ShowLines(text.ToString());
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

    private static string GetFilePath(string fileName = FileName)
    {
        return Path.Combine(Application.persistentDataPath, fileName);
    }
}
