# Exit Confirmation

Adds a warning before **Main Menu** and **Exit Game** in the in-game escape menu:

> Progress since your last save will be lost.
>
> Return to Main Menu? / Exit Game?

Choose **Cancel** to return to the menu or the labeled confirmation button to continue. Pressing **Escape** closes both the confirmation and the escape menu, cancelling the pending action. The mod uses the game's standard confirmation popup and then invokes the original handler, preserving its transition and analytics behavior. It does not save or change save data. Exit from the title screen and operating-system close requests are outside its scope.

## Build

```bash
dotnet build projects/ExitConfirmation/ExitConfirmation.csproj -c Release
```

The source project lives in this workspace's `projects/ExitConfirmation/` folder. A Release build automatically installs its DLL and manifest into the game's `Mods/ExitConfirmation/` folder. It also packages only `ExitConfirmation.dll` and `manifest.xml` into `artifacts/ExitConfirmation/` in this workspace. References resolve to the installed game's Managed directory; override `GameManagedPath` with an MSBuild property for another installation. Game and Harmony DLLs are not bundled.

## Install and activate

Build once, then open the game's Mods menu and activate **Exit Confirmation**. In its detail pane, enable **Developer mode** once to trust future rebuilds of this folder. Restart the game to load it. No compilation is needed for subsequent launches unless the code changes; after editing, rebuild and restart. Runtime hot reload is not provided.

The source path is:

```text
/safe_data/Codex/dotnetModding/projects/ExitConfirmation/
```

A Release build installs only `ExitConfirmation.dll` and `manifest.xml` into `Mods/ExitConfirmation/`. It does not change activation or trust settings. If the developer console is available, run `mod-scan exit_confirmation` to verify the installed package.

## Validation

- Built against the installed Assembly-CSharp, UnityEngine.CoreModule, and Harmony assemblies: zero warnings/errors.
- `dotnet run --project tests/ExitConfirmation/ExitConfirmation.Tests.csproj -c Release`: ten flow checks pass using lightweight stand-ins for the game UI. These check blocking until confirmation, cancellation, repeated clicks, destination selection, single execution without recursion, Escape closing both menu and dialog, Cancel keeping the menu open, disable cleanup, and missing-dialog behavior. They do not run Unity or install Harmony patches.
- Pending in-game checks: scanner approval, standard popup visibility above the escape menu, Escape closes both menu and dialog, Cancel preserves the session, both confirmation actions perform the expected transition, and repeat the flow after loading another save.

Harmony prefixes target `EscapeUIManager.OnMainMenu`, `EscapeUIManager.OnExit`, and `EscapeUIManager.CloseEscapeMenu`. The official API currently has no hook for either action. The loader owns patch installation/removal. If the confirmation UI is unavailable, the exit attempt is cancelled and a warning is logged.

Version 1.2.0 restores the standard game popup, with no custom fullscreen background or cloned menu buttons. Escape still closes both the popup and escape menu; Cancel closes only the popup.

## Workshop release folder

`artifacts/ExitConfirmation/` contains `ExitConfirmation.dll`, `manifest.xml`, and `ExitConfirmation.vdf`. Add your image as `preview.png` in that folder; the VDF already points to it. Use the system-installed `steamcmd` to upload this VDF. Keep this VDF after upload because SteamCMD records the Workshop item ID there. Builds update the DLL and manifest without overwriting the VDF.
