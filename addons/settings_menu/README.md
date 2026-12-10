# Settings Menu Lite for Godot 4 (free edition)

A ready-to-use settings menu implemented in C#, with no external assets.

- **Audio**: one volume slider per audio bus (Master, Music, SFX), applied live.
- **Graphics**: resolution, fullscreen / windowed, VSync.
- **Auto save & load**: settings are stored in `user://settings.cfg` and re-applied every time the game starts.
- Responsive layout (native Control nodes, `SIZE_EXPAND_FILL`), navigable with mouse, keyboard and gamepad.
- English interface with a **built-in French translation** (used automatically for French-speaking players).

Compatibility: Godot **4.2 .NET and later**. Open the project with the .NET-enabled
Godot editor and build the project before running it.

*Version française : voir `README.fr.md`.*

## Settings Menu PRO

The paid edition, **Settings Menu PRO**, adds the **Controls** tab:

- keyboard, mouse and gamepad rebinding (2 keyboard/mouse slots + 1 gamepad slot per action);
- conflict detection with **Swap** or **Replace**;
- saved custom bindings, and an API to add actions from code.

👉 https://exiforever.itch.io/settings-menu-pro

Upgrading is instant: replace the `addons/settings_menu/` folder with the one from
Settings Menu PRO. Your players' saved settings are kept.

---

## Installation (2 minutes)

1. Use the **Godot .NET** editor/build (4.2 or later) and copy the `addons/settings_menu/` folder into your project's `addons/` folder.
2. Build the C# project, then open **Project > Project Settings > Plugins** and enable **Settings Menu Lite**.
   The `SettingsManager` autoload is added for you.
3. (Recommended) In the **Audio** panel at the bottom of the editor, create the `Music` and `SFX`
   buses and assign them to your `AudioStreamPlayer` nodes. If they don't exist, the addon creates them at startup.

**Try it now**: open `addons/settings_menu/demo/Demo.tscn` and run it with **F6**.

## Opening the menu

```csharp
var menu = GD.Load<PackedScene>("res://addons/settings_menu/SettingsMenu.tscn")
    .Instantiate<SettingsMenu>();
menu.FreeOnClose = true;
AddChild(menu);
menu.Closed += OnSettingsClosed;
```

You can also drop `SettingsMenu.tscn` into your scene, hide it, then call `Open()`.

### Scene options (Inspector)

| Option | Default | Effect |
| --- | --- | --- |
| `PauseGameWhileOpen` | `false` | Pauses the game while the menu is open. |
| `FreeOnClose` | `false` | Frees the menu when it closes (otherwise it is hidden). |
| `RevertUnsavedOnClose` | `true` | "Close" reverts unsaved changes. |
| `CloseOnCancel` | `true` | Esc / B button closes the menu. |

## Appearance

The menu is styled entirely by a theme generated in code (no image or font files).
In the `SettingsMenu` Inspector, **Appearance** group:

| Option | Purpose |
| --- | --- |
| `ColorPreset` | Ready-made palette: Night, Light, Ocean, **Candy** (default), Dusk, or "Custom" to use the colours below |
| `AccentColor` | Main colour (active tab, Save button, sliders, switches) |
| `PanelColor` / `SurfaceColor` | Window background / card background |
| `TextColor` / `MutedTextColor` | Main text / secondary text |
| `OnAccentColor` | Text drawn on the main colour |
| `CornerRadius` | Corner rounding |
| `MaxPanelSize` | Maximum panel size (below it, the panel uses 92% of the screen) |
| `Animate` | Open and close animations |
| `CustomTheme` | Your own `Theme`: fully replaces the generated one |

From code: change `ColorPreset` or the colours, then call `menu.ApplyTheme()`.

## Buttons

- Settings apply **immediately** so the player sees the result.
- **Save** writes everything to `user://settings.cfg`.
- **Defaults** restores your project's values (save afterwards to keep them).
- **Close** closes the menu; unsaved changes are reverted (configurable).

## Configuration

`Project > Project Settings > Settings Menu`:

- `audio/buses`: buses shown in the Audio tab (default `Master, Music, SFX`). Default values come from your project.
- `localization/builtin_french` (on by default): built-in French translation; turn it off for an
  English-only game. To force a language: `TranslationServer.set_locale("fr")`.

## `SettingsManager` API

```csharp
var settings = GetNode<SettingsManager>("/root/SettingsManager");
settings.SetVolume("Music", 0.5f); // 0.0 to 1.0
settings.SetResolution(new Vector2I(1920, 1080));
settings.SetFullscreen(true);
settings.SetVsync(false);
settings.SaveSettings();
settings.ResetToDefaults();
```

Signals are exposed as C# events: `SettingsLoaded`, `SettingsSaved`, `SettingsReset`, and
`SettingChanged(section, key, value)`.

## License

MIT (see `LICENSE.txt`): free to use, including in commercial games.
