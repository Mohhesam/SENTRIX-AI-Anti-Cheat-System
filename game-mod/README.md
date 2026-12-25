# Game changes

These two files make AssaultCube write the data that SENTRIX AI needs. The game itself is not in this repo.

- `sentrix.h` holds all the recording code.
- `clientgame.patch` adds the four lines that call it.

## What it writes

Everything goes to the game's `data` folder. `<player>` is the name the desktop app saves in `data/current_user.txt`.

| File | Content |
| --- | --- |
| `telemetry.csv` | Position, aim, movement, health, weapon and distance to the nearest player, five times per second |
| `events_<player>.csv` | Kills, headshots and deaths |
| `matches_<player>.csv` | Map, main weapon, length and date of each finished match |

## Build it

You need Git and Visual Studio with the C++ desktop tools. Run this in the folder that holds this repo:

```bash
git clone -c core.autocrlf=false https://github.com/assaultcube/AC
cd AC
git checkout 13f0d8ee
cp ../SENTRIX-AI-Anti-Cheat-System/game-mod/sentrix.h source/src/
git apply ../SENTRIX-AI-Anti-Cheat-System/game-mod/clientgame.patch
```

Then open `source/vcpp/assaultcube.sln`, pick your installed toolset if Visual Studio asks, and build the `Release` version. It puts `ac_client.exe` in `bin_win32`. Copy the whole `AC` folder to `Game` next to the desktop app.

## Tested

Built on Linux and played against bots. Kills, deaths, headshots, match length and the player name were compared with the game's own log. The Windows build has not been tested yet.

AssaultCube belongs to its authors and has its own license. This is a changed version and is not connected to them.
