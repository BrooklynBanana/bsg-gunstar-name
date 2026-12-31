# BSG Gunstar Name

<p align="center">
  <img src="https://img.shields.io/badge/game-1.1.3-1f6feb" alt="Game version 1.1.3">
  <img src="https://img.shields.io/badge/BepInEx-5_x64-orange" alt="BepInEx 5 x64">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="License: MIT"></a>
</p>

**Your ship, your name.** A small mod for *Battlestar Galactica: Scattered Hopes* that lets you rename your gunstar. Press <kbd>F2</kbd>, type, <kbd>Enter</kbd>, done.

> [!NOTE]
> Unofficial fan mod, not affiliated with or endorsed by the developers or rights holders.

**⬇️ Download the latest version:** [GitHub](https://github.com/BrooklynBanana/bsg-gunstar-name/releases/latest) or [Nexus Mods](https://www.nexusmods.com/battlestargalacticascatteredhopes/mods/8)

![The rename window over the fleet view](docs/images/rename-window.jpg)

## 📋 Requirements

|  |  |
| --- | --- |
| Game | *Battlestar Galactica: Scattered Hopes* on Windows, tested with **1.1.3** |
| Mod loader | [BepInEx 5](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5) **x64**, tested with **5.4.23.5** |

## 🚀 Installation

1. **Install BepInEx** if you do not have it yet: extract the contents of `BepInEx_win_x64_5.4.23.5.zip` into the game folder, start the game once, quit.
2. **Install the mod:** extract the contents of `BsgGunstarName-<version>.zip` from the [latest release](https://github.com/BrooklynBanana/bsg-gunstar-name/releases/latest) into the game folder too.

The game folder is the one with `BattlestarGalacticaScatteredHopes.exe`. In Steam: right-click the game, **Manage → Browse local files**. The mod is in the right place if this file exists:

```
BepInEx\plugins\BsgGunstarName\BsgGunstarName.dll
```

**Update:** extract the new ZIP over the old files. **Uninstall:** delete the folder `BepInEx\plugins\BsgGunstarName`. Your gunstar keeps its name.

## ✏️ Usage

During a run, press <kbd>F2</kbd>. The game pauses and a Colonial Fleet form with the current name opens.

| Key | Action |
| --- | --- |
| <kbd>Enter</kbd> | Save the name |
| <kbd>Esc</kbd> | Cancel |

This works in the fleet view, in the rooms of your ship, in conversations and in fights. In menus the key does nothing.

The new name shows up on the ship, in the interface and wherever the game mentions your gunstar in conversations.

![The renamed gunstar in the fleet view](docs/images/renamed.jpg)

## ⚙️ Settings

Start the game once with the mod, then edit `BepInEx\config\dev.bsgsh.gunstarname.cfg` and restart the game.

| Setting | Default | Meaning |
| --- | --- | --- |
| `RenameKey` | `F2` | Key that opens the window. For a combination, put the main key first: `N + LeftControl` |
| `DefaultName` | empty | Name for the gunstar of every new run. Empty means a random name from the game. Existing runs are not changed. |

## 💡 Good to know

- Names can have up to 24 characters. Very wide ones wrap to a second line.
- `< > { } | \ § £` are removed, because the game would read them as formatting. The window shows the result before you save.
- Umlauts, common accents such as é and ñ, and Cyrillic letters work. The game's font can lack other characters, such as Greek, Chinese and Japanese letters or emoji.
- In the fleet view the game saves right away. Anywhere else, the name is saved the next time the game saves by itself.
- A line of dialogue that is already on screen keeps the old name.
- The fleet selection and the save slots show the name of the fleet setup, not of your ship. That is how the game works, and the mod does not change it.

## 🩹 Troubleshooting

Look into `BepInEx\LogOutput.log` after starting the game. You should find:

```
[Info   :BSG Gunstar Name] Ready. Press F2 during a run to rename your gunstar.
```

- **No such file:** BepInEx did not start. `winhttp.dll` and the `BepInEx` folder must be next to the `.exe`, and you need the x64 build of BepInEx 5.
- **No such line:** the DLL is not in the folder shown above.
- **Errors after a game update:** the update may have broken the mod. Check for a new version or remove the mod.

## 🛠️ Development

With the .NET SDK (built with version 10) and the game with BepInEx installed:

```powershell
dotnet build src -c Release
```

This also copies the DLL into the game. If the game is not in the default Steam folder, copy `GamePath.props.example` to `GamePath.props` and set your path. Add `-t:PackRelease` to create the ZIP in the `release` folder.

## ⚠️ Disclaimer

Use this mod at your own risk. It is provided as is, without any warranty. To the extent permitted by law, the author is not liable for damaged or lost saves, crashes or any other damage caused by using it. The [license](LICENSE) has the full terms.

Back up your saves before you install or update mods. They are in this folder:

```
%USERPROFILE%\AppData\LocalLow\Alt Shift\Battlestar Galactica Scattered Hopes\Saves
```

## 📄 License

Code and documentation: [MIT License](LICENSE). The screenshots show the game and are not covered by it. Apart from them, the repository contains no files of the game. The emblem and the paper of the rename window are loaded from your installed game while it runs.

## 🤖 AI Disclosure

Code and documentation were written with the help of Claude Code.
