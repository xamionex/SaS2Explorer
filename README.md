# SaS2Explorer

An in-game runtime inspector, debug console, and object explorer for
**Salt and Sacrifice** (a MonoGame game, not Unity). This is a port of
[UnityExplorer](https://github.com/sinai-dev/UnityExplorer) re-targeted to the
game's MonoGame-based engine and its Common/CommonMonoGame abstraction layer.

> This project was vibecoded. It was built through an interactive AI-assisted
> loop: port, test in-game, fix what broke, repeat. Expect rough edges, but the
> core features work.

## Features

- **Object Explorer** - search live game entities (characters, players,
  particles, managers), singletons, and classes; inspect any result.
- **Inspector** - reflection-based member browser with filters (name, scope,
  member type), auto-update toggle, inspect/copy/paste per member, and
  expandable interactive editors for strings, numbers, bools, enums, colors,
  structs, lists and dictionaries.
- **Method argument editor** - expand a method or constructor with parameters
  to fill in typed arguments, then Run it with the parsed values.
- **C# Console** - interactive C# REPL using Mono.CSharp. Typed input with a
  block caret, history, autocomplete, syntax highlighting, and startup scripts
  in `SaS2Explorer/Scripts/startup.cs`.
- **Hooks** - create temporary Harmony hooks on any method with dynamic patch
  source editing and on/off toggling.
- **Log** - filtered in-game log viewer (Log / Warning / Error) with search
  and auto-scroll.
- **Mouse Inspect** - hover the world and left-click to inspect the character
  or particle under the cursor.
- **Options** - rebind the toggle hotkey and tweak explorer behavior.

While the explorer is open, typing and clicking stay in it. In split screen (SaS2SplitScreen), mouse inspect uses the camera of the half under the pointer.

## Requirements

- Salt and Sacrifice (ProjectMage, MonoGame build)
- BepInEx 6 (the game already ships a BepInEx 6 dev build)

## Installation

1. Build or grab the release zip.
2. Copy `amione.SaS2Explorer.dll` and `Mono.CSharp.dll` into
   `BepInEx/plugins/SaS2Explorer/`.
3. Launch the game. Press **F4** to open the explorer (rebindable in
   Options; the default avoids DevTools F5-F8 and Tweaks F1-F3).

## Building

```sh
dotnet build src/SaS2Explorer.csproj -c Release
```

The csproj follows the conventions of the other SaS2 mods (net452, BepInEx 6
`BasePlugin`). If a `.gamelocation` file pointing at the game folder exists,
the build also copies the plugin into `BepInEx/plugins/SaS2Explorer/`.

### Layout

```
src/
  CacheObject/     reflection cache + interactive value editors
  CSConsole/       C# REPL (Mono.CSharp evaluator, lexer, autocomplete)
  Config/          explorer settings
  Hooks/           Harmony hook manager + patch editor
  Inspectors/      reflection inspector, inspector manager, mouse inspector
  ObjectExplorer/  entity / singleton / class search
  Runtime/         runtime helpers (blacklist, wrappers)
  UI/              game-native widget toolkit (replaces UnityEngine UI)
  Utility/         reflection, parsing, signature highlighting helpers
lib/               game + BepInEx reference assemblies
```

## Notes

- The game is MonoGame, not Unity: there is no UnityEngine, so the Unity
  object model (GameObjects, scenes, physics raycasts) is replaced with the
  game's own entities.
- `Mono.CSharp.dll` comes from the Mono.CSharp NuGet package (net45) so the
  REPL runs on the game's .NET Framework runtime.
- Expanded rows grow dynamically and scrolled lists support variable row
  heights.

## License

UnityExplorer is MIT licensed (see LICENSE). This port keeps that license and
adds nothing beyond it. SaS2Explorer is not affiliated with Salt 2 / Ska
Studios; it is a modding tool for a single-player game.
