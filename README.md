# Fsh — Meta Quest 3 camera & render tuner

**Made by Roseisonvr.**

A free, sideloaded Quest 3 app with a dark neon UI. You can:

- **Camera tab** — Fsh Cam spectator camera: FOV (40–130°), smoothness, and 4 modes (First-person smooth, Third-person follow, Fixed tripod, Orbit/cinematic), with a live preview.
- **Render tab** — resolution scale, refresh rate (72/80/90/120 Hz), foveation level and dynamic foveation, sharpening, and CPU/GPU levels, applied system-wide with **Apply to headset**.
- **Credits tab** — Fsh v1.0, made by Roseisonvr.
- **Presets tab** — Smooth, Cinematic, Performance and Battery Saver are built in, and you can save your own with **X**.

## Controls
| Input | Action |
|---|---|
| Stick up/down | Pick a row |
| Stick left/right | Change the value |
| A | Press the selected row |
| B | Go to the next tab |
| X | Save the current settings as a preset |
| Grip + stick click | Move the panel in front of you |

## Build (Unity 2022.3 LTS or Unity 6)
1. Create a **3D (Built-in)** project, then copy `Assets/Fsh` and `Packages/manifest.json` into it.
2. Choose **Meta > Tools > Project Setup Tool > Fix All**, then set the platform to **Android**. In Player Settings, set **Internet Access** to **Require** so Fsh can reach the debug port.
3. In the scene, add **Meta > Tools > Building Blocks > Camera Rig**. That's the only scene setup Fsh needs.
4. Choose **Build And Run** with your Quest plugged in, or install the APK with SideQuest.

## Download the APK
Get `Fsh.apk` from the **Releases** page, then install it with SideQuest (or `adb install Fsh.apk`). It shows up in **Library > Unknown Sources**.

### How releases are built (one-time setup)
GitHub Actions builds the APK with Unity. It needs three repo secrets (**Settings > Secrets and variables > Actions**):
- `UNITY_EMAIL` and `UNITY_PASSWORD`: your Unity account login.
- `UNITY_LICENSE`: the contents of your `Unity_lic.ulf` file (Personal licenses are free). On Windows it's in `C:\ProgramData\Unity\`.

Then go to **Actions > Build Fsh APK > Run workflow**, or push a tag like `v1.0.1`.
You can also build locally in Unity with the **Fsh > Build APK** menu.

## Enabling the Render tab (once per headset reboot)
A Quest app isn't allowed to change system settings by itself. Fsh works around this by connecting to the headset's own debug port, the same way Quest Games Optimizer does:
1. Plug the Quest into a PC and run `adb tcpip 5555`.
2. Unplug it, open Fsh, go to **RENDER** and press **APPLY TO HEADSET**.
3. The first time, accept **Allow USB debugging** in the headset and tick **Always allow**.
4. Relaunch your game. The new settings apply to the **next** app you open.

Use **Reset to Meta defaults** to undo everything. Rebooting the headset also clears it.

## Honest limits
- The headset's physical FOV can't be widened. The FOV slider controls the Fsh Cam view.
- Quest doesn't let one app move another game's camera. Fsh Cam runs inside Fsh. To get the same camera inside a game you build or mod (for example Gorilla Tag with BepInEx), drop `FshCam.cs` into that project.
- Sharpening only applies inside Fsh, because Meta has no system-wide setting for it.

## Planned
- Quest Home editor (custom home and photo backgrounds), coming next.
