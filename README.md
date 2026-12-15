# MultiChef: a Rat Game mod

MultiChef lets more than one player be the chef in a Versus round of [Rat Game](https://store.steampowered.com/app/3347910/).

> **Unofficial fan mod.** Sokpop didn't make it and doesn't support it. Please don't report bugs you see while it's installed to Sokpop. Uninstall it first and check the bug still happens.

## What it does

- **Choose how many chefs.** The host sets it, from 1 up to everyone but one player, who always stays a rat.
- **Pick the chefs by name in the lobby.** Any chef slot nobody picked is filled at random when the round starts.
- **Everyone sees the full lineup** in the lobby, for example "Alice, Bob" or "Alice, Random".
- **The normal Chef arrows in Game settings still work for everyone.** They now step through whole lineups.
- **Chef shirt colors.** Each player can pick a shirt color for when they're a chef (Red, Blue, Green, Yellow, Purple or Orange), so you can tell the chefs apart.
- **Co-op and Party modes are unchanged.**

## Who needs to install it

- **Multiple chefs:** only the person hosting the lobby needs it. Friends who join don't need anything installed. Their game shows the lineup and plays the round normally.
- **Seeing the other chefs' heads:** the game hides the chef's own head in first person so you don't see inside it, and that also hid every other chef's head. Each chef needs the mod for their game to show the other chefs' heads.
- **Shirt colors:** everyone who wants to pick a color or see other chefs' colors needs it, and so does the host, who passes the colors around. Players without the mod see every chef in the normal outfit, and nothing breaks for them.

Please use **private or friends-only lobbies**, so strangers aren't surprised by extra chefs.

---

## Install on Windows

1. Download **`MultiChef-windows.zip`** from this repo's [Releases page](../../releases).
2. In Steam, right-click **Rat Game** and choose **Manage**, then **Browse local files**. This opens the game folder, the one that contains `Rat Game.exe`.
3. Open the zip and drag **everything inside it** into that game folder. When it's done, the folder should contain:
   ```
   Rat Game.exe
   winhttp.dll          <- new
   doorstop_config.ini  <- new
   .doorstop_version    <- new
   BepInEx\             <- new
   ```
   If Windows asks, choose **Replace**.
4. Start Rat Game from Steam as usual.

**Check that it worked:** quit the game after it reaches the menu. The game folder should now have `BepInEx\LogOutput.log` with the line `MultiChef loaded`. Then host a Versus lobby and open **Game settings**. The MultiChef panel appears on the left.

## Install on Linux (Proton) and Steam Deck

Rat Game runs on Linux through Proton, so use the **same Windows zip**.

1. Do steps 1–3 of the Windows install. Steam's **Browse local files** opens the game folder. On a Steam Deck, do this in Desktop Mode.
2. In Steam, right-click **Rat Game** and choose **Properties**, then **General**. Paste this into **Launch Options**:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
   Proton loads its own `winhttp.dll` by default. This line makes it load the mod loader's copy first, so the mod starts.
3. Start Rat Game from Steam as usual, and check it worked the same way as on Windows.

---

## Using it

1. Host a lobby and set **Game mode** to **Versus**.
2. Open **Game settings**. The **MultiChef (host)** panel appears on the left:
   - **Chefs − / +** sets how many chefs there are. It's saved for next time.
   - **Tick players** to make them chefs. Any chef slot you leave unticked is filled at random when the round starts.
   - **Lobby shows** is what everyone else sees as the chef.
3. While you walk around the lobby, a small box in the corner shows the current lineup.
4. Press **F8** to hide or show the panel.

The panel only appears for the host, and only in the lobby.

### Chef shirt color

In the lobby, open the rat **customization** screen. A **Chef shirt** box appears next to it. Pick a color, and it's used whenever you're a chef. It's remembered for next time.

With 2 players there's still only 1 chef, because someone has to be a rat. You need at least 3 players for 2 chefs.

## Settings

Start the game once with the mod installed, and it creates `BepInEx\config\local.ratgame.multichef.cfg` in the game folder. You can edit it with Notepad while the game is closed:

| Setting | Default | What it does |
|---|---|---|
| `ChefCount` | 2 | How many chefs per round. The panel changes this too. |
| `AlwaysLeaveAtLeastOneRat` | true | Never makes every player a chef. |
| `TogglePanelKey` | F8 | Key that hides or shows the panel. |
| `PanelScale` | 1 | Makes the panels bigger (for example 1.5) or smaller (for example 0.75). |
| `ChefShirtColor` | 0 | Your chef shirt: 0 Default, 1 Red, 2 Blue, 3 Green, 4 Yellow, 5 Purple, 6 Orange. The customization screen changes this too. |

## Updating

Download the new `MultiChef-windows.zip` and drag its contents into the game folder again, choosing **Replace**. Your settings file is kept.

## Uninstalling

**Quick way:** delete `winhttp.dll` from the game folder. The game then starts without any mods.

**Full removal:** also delete `doorstop_config.ini`, `.doorstop_version` and the `BepInEx` folder.

On Linux, also clear the **Launch Options** line in Steam.

If anything seems off afterwards, right-click Rat Game in Steam and choose **Properties**, then **Installed Files**, then **Verify integrity of game files**.

## If it doesn't load

- **Make sure the files are next to `Rat Game.exe`.** They must not be in a sub-folder. A common mistake is ending up with `Rat Game\MultiChef-windows\BepInEx`.
- **No `BepInEx\LogOutput.log` after starting the game** means the mod loader didn't start. On Windows, check that `winhttp.dll` is in the game folder and that your antivirus didn't remove it. On Linux, check the Launch Options line.
- **A game update can break the mod.** If Rat Game updates and things stop working, uninstall it until there's a new version.

## Notes

- **Windows and Linux/Proton aren't tested yet.** MultiChef was developed and tested on macOS. Please report problems in this repo's [Issues](../../issues), and attach `BepInEx\LogOutput.log`.
- **The release zip contains only** [BepInEx 5](https://github.com/BepInEx/BepInEx) (the open-source mod loader, LGPL-2.1) and MultiChef. None of the game's own files are included or changed.

## Building from source

MultiChef is a BepInEx 5 plugin in `src/MultiChef` (C#, netstandard2.1).

To build it:
1. Point `GameManaged` and `BepInExCore` in `MultiChef.csproj` at your game's `Managed` folder and BepInEx `core` folder.
2. Run `dotnet build -c Release`.
3. Copy `MultiChef.dll` into `BepInEx/plugins/`.
