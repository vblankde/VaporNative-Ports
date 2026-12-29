# Working on the ports

## Layout

| Folder | What it holds |
| :--- | :--- |
| `hollow-knight` | Hollow Knight's bottom screen and inventory touch |
| `silksong` | Silksong's bottom screen and inventory touch |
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
| `CHANGELOG.md` | Every version and what it changed |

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

- Each port has its own version, the top one in its `CHANGELOG.md`. Add a version there for every change players get, and put it in the README's table.
- A change in `shared` needs a new version of every port.
- The Release ports workflow publishes all ports as one release, named by its date. The notes list only the ports with a new version, and it stops if a port changed without one.
- A port is packed as a `.vapor` file, which is a zip with the port's own files inside.
- The launcher refuses a download that doesn't match its SHA-256 checksum in `ports.json`.
