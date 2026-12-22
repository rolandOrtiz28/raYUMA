raYUMA v1.2 - BILLPOSTER EDITION
================================

This package contains the C# source and Windows build script.

NEW IN v1.2
-----------
- Adds a separate Monster CCTV visual motion-monitor window.
- Shows a live screen preview and highlights regions that change between frames.
- Displays live cursor X/Y coordinates while monitoring.
- Adjustable visual-change sensitivity.
- Keeps the existing four configurable drag steps, local XML settings, and F6/F7/F8 hotkeys.

IMPORTANT LIMITATIONS
---------------------
- The CCTV feature is a basic visual motion detector, NOT an AI monster recognizer.
- It highlights screen regions that change; spell effects, UI animation, camera movement,
  other players, and moving monsters can all trigger highlights.
- It does not know actual game-world coordinates, identify monster names, or automatically
  follow targets.
- Screen capture is intended for windowed or borderless gameplay. Some exclusive-fullscreen
  or protected capture modes may show a black/blank preview.
- The motion monitor is passive. It does not make gameplay decisions or bypass anti-cheat.

BUILD
-----
1. Extract the entire ZIP to a normal folder.
2. Double-click Build-raYUMA.bat.
3. If the Windows .NET Framework C# compiler is available, the EXE is created at:
   publish\raYUMA.exe
4. The Billposter background is embedded in the EXE.

The build script checks compiler exit status and will not claim success if compilation fails.
The application uses Windows APIs and .NET Framework components already present on many
Windows installations. No internet connection is required to run the compiled application.

HOTKEYS
-------
F6: Start/Stop configured drag sequence
F7: Emergency release / stop
F8: Capture the selected start/end coordinate

Use automation only where permitted by the game/server rules.
