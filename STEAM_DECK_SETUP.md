# Steam Deck Base Setup

## Start Here

This project is set up with a Steam Deck reference size of `1280x800`.

Before building real features, keep these foundation rules:

- Build and test with controller input first.
- Treat `1280x800` as the default UI design resolution.
- Avoid mouse-only flows for menus, pause screens, inventory, and dialogs.
- Avoid Windows-only native plugins unless they also support Linux.
- Test any video playback, file access, or third-party SDKs on Linux early.

## Every Time You Touch UI

Review this checklist before calling a layout pass done:

- Game is readable at `1280x800`.
- Important buttons are reachable with controller navigation.
- No essential action requires hover.
- Focus state is always visible.
- Text does not clip at small sizes.
- Panels still fit when localized text gets longer.
- Menus work at both `16:10` (`1280x800`) and `16:9` (`1280x720`).
- HUD elements stay inside safe edges and do not hug screen borders.
- Popups can be dismissed with controller buttons.
- If a screen needs typing, plan a controller-friendly text entry flow.

## Unity Defaults In This Project

- Standalone default resolution: `1280x800`
- Standalone window is resizable for easier desktop testing
- `SteamDeckCanvasDefaults` script sets future canvases to:
  - `Scale With Screen Size`
  - Reference resolution `1280x800`
  - Width/height match `0.5`

## How To Use The Canvas Helper

When you create a root UI canvas:

1. Add a `CanvasScaler` component if it does not already exist.
2. Add the `SteamDeckCanvasDefaults` component.
3. Leave the reference resolution at `1280x800` unless a specific screen needs something unusual.

## Personal Steam Deck Build Path

For your use case, the clean starting target is:

1. Install Unity's **Linux Build Support (IL2CPP or Mono)** module in Unity Hub.
2. Switch platform to **Linux** in Build Settings.
3. Build a **Linux x86_64** player.
4. Copy the build folder to the Steam Deck.
5. In Desktop Mode on the Deck, mark the executable as allowed to run if needed.
6. Launch directly, or add it to Steam as a **Non-Steam Game**.

## Current Steam Deck Build

This project now has a build helper at `Build > Steam Deck > Linux x86_64`.

It writes the Linux build to:

```text
Builds/SteamDeckLinux/MyProject.x86_64
```

You can also run it from a terminal with Unity 6000.0.37f1 installed:

```powershell
& "D:\Unity\6000.0.37f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod MyProject.Editor.SteamDeckBuild.BuildSteamDeckLinux
```

To test on Steam Deck:

1. Copy the whole `Builds/SteamDeckLinux` folder to the Deck.
2. In Desktop Mode, open a terminal in that folder.
3. Run `chmod +x MyProject.x86_64`.
4. Double-click `MyProject.x86_64`, or add it in Steam with `Games > Add a Non-Steam Game to My Library`.

## Proton Fallback Build

If Unity's Linux Build Support module is not installed, build the Windows fallback and run it through Proton on Steam Deck.

This folder is already supported by the current project setup:

```text
Builds/SteamDeckProton/MyProject.exe
```

To test that build on Deck:

1. Copy the whole `Builds/SteamDeckProton` folder to the Deck.
2. In Desktop Mode, open Steam and choose `Games > Add a Non-Steam Game to My Library`.
3. Browse to `MyProject.exe` inside the copied folder and add it.
4. Open the game's Steam properties, enable `Force the use of a specific Steam Play compatibility tool`, and choose the latest stable Proton.
5. Launch it from Steam.

## Nice Early Checks

- Confirm all menus can be used with an Xbox-style controller.
- Keep the first playable scene lightweight enough to run comfortably on handheld hardware.
- Prefer scalable UI layout groups and anchors over hand-placed pixel offsets.
- Keep save files inside Unity's persistent data path.
