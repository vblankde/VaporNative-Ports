# Vapor Native Ports

The ports for Vapor Native, a launcher for Steam games on the AYN Thor. The launcher has no release yet.

| Port | Games |
| :--- | :--- |
| ShermaDual | **Hollow Knight** and **Hollow Knight: Silksong** |

A port is our own code. It has no game files: the launcher builds each game on the device, from your own copy on Steam.

## Layout

| Folder | What it holds |
| :--- | :--- |
| `ShermaDual/hollow-knight` | Hollow Knight's bottom screen and inventory touch |
| `ShermaDual/silksong` | Silksong's bottom screen and inventory touch |
| `shared` | What both games use: the bottom screen's frame, controller fixes, resolution, vibration and achievements |
| `tests` | Tests for the code above |
| `scripts` | Testing and packing |

## A port

| File | What it holds |
| :--- | :--- |
| `port.json` | What the launcher needs to know: names, Steam ids, saves, Unity version and build options |
| `files.json` | The exact game files it was made for, when the game's layout needs that |
| `entrypoints.json` | The code Unity starts |
| `src` | The code itself |

- **List every new entry point in `entrypoints.json`.** One that is missing there never runs, and nothing reports it.
- `launcher` in `port.json` is the version of the port format it needs. Raise it when a port needs something older launchers don't have.
- Never remove a field from `port.json`: older launchers still read it.

## Building

You need .NET 8 and Python 3.

```sh
make verify    # run every test and pack the ports
```

- The first run downloads 675 MB from Unity into `~/.cache/vapornative`.
- To check the code against a real game, copy its `Managed` folder to `~/.cache/vapornative/games/silksong` or `~/.cache/vapornative/games/hollow-knight`.

## Releases

The Release ports workflow packs every port and publishes them with a list of their SHA-256 checksums. The launcher refuses a download that doesn't match its checksum.

## Credits and licence

These ports are built on [Dual Souls](https://github.com/Darkaxt/HollowKnightAndroid) by Darkaxt and [SilksongAndroid](https://github.com/jakobkhansen/SilksongAndroid) by jakobkhansen, see [`CREDITS.md`](CREDITS.md). MIT, see [`LICENSE`](LICENSE).

Not affiliated with Team Cherry or Valve. Hollow Knight and Hollow Knight: Silksong are © Team Cherry.
