# Working on the ports

## Layout

| Folder | What it holds |
| :--- | :--- |
| `games/hollow-knight` | Hollow Knight's bottom screen and inventory touch |
| `games/hollow-knight-silksong` | Silksong's bottom screen and inventory touch |
| `games/valheim` | Valheim's connection to the launcher |
| `games/cat-mail-co` | How Cat Mail Co.'s code is translated, and its bottom screen |
| `shared` | What several games use: the bottom screen's frame, controller fixes, resolution, vibration and achievements |
| `converters.json` | The converters that ports use, with their checksums |
| `tests` | Tests for the code above |
| `scripts` | Testing and packing |

## A port

| File | What it holds |
| :--- | :--- |
| `port.json` | What the launcher needs to know: names, Steam ids, saves and build options, and where its Unity engine is downloaded from |
| `settings.json` | The settings the launcher shows for this game, when it has any |
| `entrypoints.json` | The code Unity starts |
| `fixes.json` | Calls in the game's own code to replace, when it needs any |
| `fixes` | The code those calls go to |
| `src` | The code itself |
| `shared.txt` | The files from `shared/src` this port needs, one on each line. Without it, a port gets all of them |
| `code.json` | How the code of a game without readable code is translated |
| `code` | C++ that takes the place of functions in that code |
| `companion` | A page for the bottom screen, for a game whose code is translated |
| `CHANGELOG.md` | Every version and what it changed |

- **List every new entry point in `entrypoints.json`.** One that is missing there never runs, and nothing reports it.
- `launcher` in `port.json` is the version of the port format it needs. Raise it when a port needs something older launchers don't have.
- `converter` in `port.json` is the version of [the converter](https://github.com/vblankde/VaporNative-Converter) the port was tested with. Packing puts exactly that one into the port, and checks it against `converters.json`. Name a newer one only together with a new test of the game.
- `contentFolder` in `port.json` is the folder the game opens by itself, such as `StreamingAssets/SoftRef`. What is in its own folders stays as files and isn't packed. Without it, that is `StreamingAssets/aa`.
- `largestVideo` in `port.json` is the longest side a video may have, in pixels. Larger ones are made smaller during the install, because a device may not play them. This works for VP8 videos. Without it, all videos stay as they are.
- Each setting in `settings.json` has an `id`, a `name`, its `choices` and the `default` one. Add `"companion": true` when it only does something with the companion on. The code reads the choice with `PortSettings.GetString("port.<id>")`.
- Each fix in `fixes.json` has the `assembly` to change, the static method to `replace`, and the one in `fixes` to call `with`, both as `Namespace.Type.Method`. The arguments must match, and an `object` takes any class of the game. A generic call needs a generic method. The code in `fixes` can use Unity, but none of the game's types. A fix that finds no call to replace stops the install.
- Each entry in `libraries.json` is an Android library that the game asks for and has only for PCs. `url` is a zip from its maker, `archive` the `.aar` in it, `sha256` the checksum of that `.aar` and `library` the file in it. `usedBy` is the game's assembly that calls it, and `startedBy` the content provider that starts it. Leave both out when the game finds the library by its name and it has no Java. It is downloaded during the install and never packed.
- With a `code.json`, the game's own `GameAssembly.dll` is translated during the install, and the port needs no `patchAssembly`. `replaced` lists the functions that `code` brings itself, by their place in that file: `g_<place>` is the new one and `o_<place>` the original.
- `companion/index.html` is shown on the bottom screen of a game that has a `code.json`. It works without the internet. `game.tell(text)` sends text to the port's own code, which reads it with `page::hear` and answers with `page::say`. The answer arrives in the page's `heard(text)`. Pictures come from the running game: the code writes them to `page::folder()`, and the page finds them in `pictures/`.
- Never remove a field from `port.json`: older launchers still read it.

## What a port needs

Vapor Native works with games made in Unity.

### Every port

| What | How it should work | Where |
| :--- | :--- | :--- |
| Close game | Saves first and says when it can't. It never closes with unsaved progress without asking | `src/GameExit.cs` |
| Achievements | Unlock exactly when they do on Steam, with the game's own achievement names | `src/SteamOnline.cs` |
| Saves | Every save file is synced, and the same save works on PC | `saves` in `port.json` |
| Controller | Every button works, and the whole game can be played without touch | `shared/src/Input` |
| In-game settings | A change in the in-game menu works while the game runs | `PortSettings.Changed` |
| Single screen | The whole game can be played with the companion off | `dualscreen_enabled` |
| Game details | Names, Steam ids, download size and the exact game version it was made for | `port.json` |

### The companion

The companion is what the port shows on the bottom screen. A port can do without one.

- Show only what the game itself shows, with its own art and text.
- Never take anything off the top screen by default. Moving something to the bottom screen has to be a setting the player can turn on and off.
- Show nothing before the player has unlocked it in the game.

### Never in a port

- Game files
- Code from a project whose licence doesn't allow it. List every project you use in `CREDITS.md`
- Cheats, mods or skins

### Test it on a device

| Do this | Should happen |
| :--- | :--- |
| Install the game from the launcher and press Play | It starts |
| Load a save from PC, play, and use Close game | The new save works on PC |
| Use Close game where the game can't save, such as a cutscene | It asks before closing |
| Earn an achievement | It pops up once and is on Steam |
| Play with a controller only | Every menu and action works |
| Turn Single screen on and off in the in-game menu | The companion goes away and comes back |
| Leave the game for the home screen and come back | It goes on where you left it |

## Building

You need .NET 8 and Python 3.

```sh
make verify    # run every test and pack the ports
```

- The first run downloads 675 MB from Unity into `~/.cache/vapornative`.
- To check the code against a real game, copy its `Managed` folder to `~/.cache/vapornative/games/`, in a folder named like the port's.

## Releases

- Each port has its own version, the top one in its `CHANGELOG.md`. Add a version there for every change players get, and put it in the README's table.
- A change in `shared` needs a new version of every port.
- The Release ports workflow publishes one release for every port with a new version, named like `valheim-1.0.0`. It stops if a port changed without a new version. Each release also has `ports.json`, the list of all ports, and the launcher reads the one in the latest release.
- A port is packed as a `.vapor` file, which is a zip with the port's own files and its converter inside.
- The launcher refuses a download that doesn't match its SHA-256 checksum in `ports.json`.
