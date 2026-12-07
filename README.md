# Board Games

A Unity board-racing game featuring selectable characters, turn-based dice movement, Medusa encounters, and a persistent leaderboard.

## Requirements

- Unity Editor **6000.0.49f1**.
- Open the project with Unity Hub and allow Unity Package Manager to resolve the packages in `Packages/manifest.json`.

## Run the game

1. Open the project folder in Unity Hub with the required Unity version.
2. Open `Assets/Scenes/MainMenu.unity`.
3. Press **Play** in the Unity Editor.

The enabled build scenes are `MainMenu`, `Circus`, `SettingsScene`, and `LeaderboardScene`. `MainMenu` is the first scene in the build order.

## Gameplay and controls

- Choose a character and start a game from the menu.
- Left-click the 3D die to roll. The selected player is controlled by the user; additional players roll automatically.
- Move around the board by the number shown on the die.
- On a Medusa platform, roll again. You must roll higher than Medusa to defeat her and continue; a tie or lower roll ends your movement for that turn. Each player must defeat Medusa separately.
- Press **Escape** during gameplay to open or close the pause menu.
- Use the on-screen buttons to navigate to the main menu, settings, leaderboard, or replay.

## Leaderboard

Each completed game records the local player's name and total dice rolls, including Medusa challenge rolls. Scores rank from fewest rolls to most rolls; ties are ordered by player name. The leaderboard screen displays the top 10 entries.

`Assets/Resources/leaderboard.txt` is the starter file included with the project. At runtime, the game copies it on first use to `Application.persistentDataPath/leaderboard.txt` and updates that writable copy with completed scores. Existing saved scores are not replaced by the starter file.

`Assets/Resources/playernames.txt` contains the names used for additional automatically controlled players.

## Project layout

- `Assets/Scenes/` — menu, gameplay, settings, and leaderboard scenes.
- `Assets/Scripts/` — gameplay, UI, navigation, and persistence scripts.
- `Assets/Resources/` — leaderboard starter data and player-name data.
- `Assets/Prefabs/` and `Assets/Animation/` — character prefabs and animation assets.

## Build

In Unity, open **File > Build Profiles**, choose a target platform, and build the project. Confirm that the scenes listed above are enabled in the build scene list.
