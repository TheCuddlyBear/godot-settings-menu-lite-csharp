# Settings Menu Lite pour Godot 4 (version gratuite)

Menu de paramètres prêt à l'emploi en C#, sans aucun asset externe.

- **Audio** : volume par bus (Master, Musique, SFX), appliqué en direct.
- **Graphismes** : résolution, plein écran / fenêtré, VSync.
- **Sauvegarde automatique** : les paramètres sont rechargés et appliqués à chaque lancement du jeu depuis `user://settings.cfg`.
- Interface responsive (Control nodes natifs, `SIZE_EXPAND_FILL`), navigable à la souris, au clavier et à la manette.
- Interface en anglais avec **traduction française intégrée** (utilisée automatiquement pour les joueurs francophones).

Compatibilité : Godot **4.2 .NET et versions suivantes**. Ouvrez le projet avec
l'éditeur Godot .NET et compilez-le avant de le lancer.

## Settings Menu PRO

La version payante **Settings Menu PRO** ajoute l'onglet **Contrôles** :

- réassignation des touches clavier, souris et manette (2 emplacements clavier/souris + 1 manette par action) ;
- détection des conflits avec choix « Échanger » ou « Remplacer » ;
- sauvegarde des touches personnalisées, API pour ajouter des actions depuis le code.

👉 https://exiforever.itch.io/settings-menu-pro

La mise à niveau est immédiate : remplacez le dossier `addons/settings_menu/` par celui de
Settings Menu PRO. Les réglages déjà sauvegardés par vos joueurs sont conservés.

---

## Installation (2 minutes)

1. Utilisez l'éditeur/la version **Godot .NET** (4.2 ou ultérieur) et copiez le dossier `addons/settings_menu/` dans le dossier `addons/` de votre projet.
2. Compilez le projet C#, puis ouvrez **Projet > Paramètres du projet > Plugins** et activez **Settings Menu Lite**.
   Le singleton `SettingsManager` est ajouté automatiquement aux autoloads.
3. (Recommandé) Dans le panneau **Audio** en bas de l'éditeur, créez les bus `Music` et `SFX`
   et assignez-les à vos `AudioStreamPlayer`. S'ils n'existent pas, l'addon les crée au lancement.

**Essayer tout de suite** : ouvrez `addons/settings_menu/demo/Demo.tscn` et lancez-la avec **F6**.

## Ouvrir le menu

```csharp
var menu = GD.Load<PackedScene>("res://addons/settings_menu/SettingsMenu.tscn")
    .Instantiate<SettingsMenu>();
menu.FreeOnClose = true;
AddChild(menu);
menu.Closed += OnSettingsClosed;
```

Vous pouvez aussi glisser `SettingsMenu.tscn` dans votre scène, le cacher, puis appeler `Open()`.

### Options de la scène (Inspecteur)

| Option | Défaut | Effet |
| --- | --- | --- |
| `PauseGameWhileOpen` | `false` | Met le jeu en pause tant que le menu est ouvert. |
| `FreeOnClose` | `false` | Libère le menu à la fermeture (sinon il est caché). |
| `RevertUnsavedOnClose` | `true` | « Close » (« Fermer ») annule les modifications non sauvegardées. |
| `CloseOnCancel` | `true` | Échap / bouton B ferme le menu. |

## Apparence

Le menu est entièrement stylé par un thème généré par code (aucune image ni police externe).
Dans l'Inspecteur de `SettingsMenu`, groupe **Appearance** :

| Option | Rôle |
| --- | --- |
| `ColorPreset` | Palette prête à l'emploi : Night (Nuit), Light (Clair), Ocean (Océan), **Candy** (Bonbon, par défaut), Dusk (Crépuscule), ou « Custom » pour utiliser les couleurs ci-dessous |
| `AccentColor` | Couleur principale (onglet actif, bouton Save, curseurs, interrupteurs) |
| `PanelColor` / `SurfaceColor` | Fond de la fenêtre / fond des cartes |
| `TextColor` / `MutedTextColor` | Texte principal / texte secondaire |
| `OnAccentColor` | Texte posé sur la couleur principale |
| `CornerRadius` | Arrondi des angles |
| `MaxPanelSize` | Taille maximale du panneau (en dessous, il occupe 92 % de l'écran) |
| `Animate` | Animations d'ouverture et de fermeture |
| `CustomTheme` | Votre propre `Theme` : remplace entièrement le thème généré |

Par code : modifiez `ColorPreset` ou les couleurs, puis appelez `menu.ApplyTheme()`.

## Comportement des boutons

- Les réglages s'appliquent **immédiatement** pour que le joueur voie le résultat.
- **Sauvegarder** écrit tout dans `user://settings.cfg`.
- **Par défaut** restaure les valeurs du projet (à sauvegarder ensuite pour les conserver).
- **Fermer** ferme le menu ; les changements non sauvegardés sont annulés (réglable).

## Configuration

`Projet > Paramètres du projet > Settings Menu > audio/buses` : bus affichés dans l'onglet Audio
(par défaut `Master, Music, SFX`). Les valeurs par défaut sont celles de votre projet.
`settings_menu/localization/builtin_french` (activé par défaut) : traduction française intégrée ;
désactivez-la pour un jeu uniquement en anglais. Forcer une langue : `TranslationServer.set_locale("fr")`.

## API du singleton `SettingsManager`

```csharp
var settings = GetNode<SettingsManager>("/root/SettingsManager");
settings.SetVolume("Music", 0.5f); // 0.0 à 1.0
settings.SetResolution(new Vector2I(1920, 1080));
settings.SetFullscreen(true);
settings.SetVsync(false);
settings.SaveSettings();
settings.ResetToDefaults();
```

Signaux exposés comme événements C# : `SettingsLoaded`, `SettingsSaved`, `SettingsReset` et
`SettingChanged(section, key, value)`.

## Licence

MIT (voir `LICENSE.txt`) : utilisable librement, y compris dans des jeux commerciaux.
