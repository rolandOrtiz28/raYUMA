raYUMA v1.2 - BILLPOSTER EDITION
================================

A Windows app that runs a repeating farm / teleport / return cycle by sending
mouse and keyboard input. This package contains the C# source and build script.

BUILD
-----
1. Download or clone the project to a normal folder.
2. Close raYUMA if it is running.
3. Double-click Build-raYUMA.bat.
4. The program is created at publish\raYUMA.exe

It uses the C# compiler that comes with the Windows .NET Framework.
No .NET 8 SDK or internet connection is needed.

HOTKEYS
-------
F6  Start / stop
F7  Emergency stop (releases all held keys and buttons)
F8  Capture the screen position for the button you last chose

THE CYCLE
---------
 1. Farm: repeats the four drag actions from the FARM LOOP tab for the
    farming duration.
 2. Break.
 3. Stop fighting: presses Escape, then holds W.
 4. Clicks the Flaris teleport.
 5. Waits, then clicks OK on the "Would you like to leave?" prompt.
 6. Clicks the farm-site teleport, then selects the channel.
 7. Waits for the farm site to load, then clicks Buffs.
 8. Navigation (if ticked): clicks Nav 1, holds D so the camera follows,
    then runs each ticked Nav 2 to Nav 8 click.
 9. With navigation on: walks straight with W for the "Hold W duration"
    (0 skips it). With navigation off: walks with W, and turns with D and
    tries again if the screen stops changing.
10. Starts the next cycle.

SETUP
-----
1. On the CYCLE SETTINGS tab, press Capture next to each position, move the
   mouse to the spot in the game, and press F8.
2. Capture the OK button while the leave prompt is open.
3. For navigation, capture Nav 1 on the game's compass / navigation icon.
   Capture Nav 2 onwards on the path to the farm site, with the camera in the
   position it has after Nav 1.
4. Set each wait long enough for the game to respond. The app does not detect
   the prompt, loading screens or arrival. It only waits the time you set.
5. Test one cycle with a short farming duration.

The OK click always happens. If the prompt is not open, it clicks the game
world at that position.

FILES
-----
Next to the program:
  raYUMA-settings.xml    your saved settings
  raYUMA-walk-log.txt    log of the W walk, for troubleshooting

Captured positions are screen coordinates. Capture them again if you move or
resize the game window, or change the screen resolution or scaling.

Use automation only where the game and server rules permit it.
