# Brandon 🌲👹

A first-person survival horror game where you're chased through a dark forest by a terrifying entity named Brandon.

## Game Overview

You find yourself alone in a dark, foggy forest. Your only goal: survive. But Brandon is hunting you. He's always watching. Always listening. And when he finds you... you'd better run.

## Features

- **Atmospheric Horror**: Dense fog, minimal lighting, and an oppressive atmosphere
- **Dynamic AI**: Brandon uses NavMesh pathfinding with patrol, investigate, and chase behaviors
- **Stamina System**: Can't run forever - manage your stamina wisely
- **Flashlight Mechanics**: Limited battery adds tension to exploration
- **Fear System**: Proximity-based visual/audio effects intensify as Brandon gets closer
- **Procedural Forest**: Randomized tree and obstacle placement for replayability

## Project Structure

```
Brandon/
├── Assets/
│   ├── Animations/        # Player and enemy animations
│   │   ├── Player/
│   │   └── Enemy/
│   ├── Audio/             # Sound assets
│   │   ├── Music/
│   │   ├── SFX/
│   │   └── Ambience/
│   ├── Materials/         # Materials and shaders
│   │   ├── Characters/
│   │   ├── Environment/
│   │   └── VFX/
│   ├── Models/            # 3D models
│   │   ├── Characters/
│   │   ├── Environment/
│   │   └── Props/
│   ├── Prefabs/           # Reusable GameObjects
│   │   ├── Characters/
│   │   ├── Environment/
│   │   ├── UI/
│   │   └── VFX/
│   ├── Resources/         # Runtime-loaded assets
│   │   ├── Data/
│   │   └── Prefabs/
│   ├── Scenes/
│   │   ├── Levels/        # Game levels
│   │   └── Menus/         # UI scenes
│   ├── Scripts/           # C# source code
│   │   ├── Core/          # GameManager, Settings
│   │   ├── Player/        # Player controller, flashlight
│   │   ├── Enemy/         # Brandon AI
│   │   ├── UI/            # HUD, menus
│   │   ├── Audio/         # Audio management
│   │   ├── Utils/         # Utilities, object pooling
│   │   ├── Effects/       # Horror effects
│   │   ├── Environment/   # Forest generation
│   │   └── Editor/        # Editor tools
│   └── Textures/          # Texture assets
│       ├── Characters/
│       ├── Environment/
│       └── UI/
└── ProjectSettings/       # Unity project settings
```

## Architecture

### Namespaces
- `Brandon.Core` - Core game systems (GameManager, GameSettings)
- `Brandon.Player` - Player mechanics (movement, flashlight)
- `Brandon.Enemy` - Enemy AI (Brandon's behavior)
- `Brandon.UI` - User interface components
- `Brandon.Audio` - Audio management
- `Brandon.Effects` - Visual/horror effects
- `Brandon.Environment` - Procedural generation
- `Brandon.Utils` - Utilities (object pooling, singletons)

### Key Scripts

| Script | Purpose |
|--------|---------|
| `GameManager.cs` | Central game state, pause, scene management |
| `GameSettings.cs` | ScriptableObject for tweakable settings |
| `PlayerController.cs` | First-person movement with stamina |
| `PlayerFlashlight.cs` | Flashlight with battery drain |
| `BrandonAI.cs` | Enemy AI with patrol/chase states |
| `AudioManager.cs` | Centralized audio with fear effects |
| `HorrorEffects.cs` | Screen shake, vignette, distortion |
| `ForestGenerator.cs` | Procedural tree/rock placement |

## Controls

| Key | Action |
|-----|--------|
| WASD | Move |
| Mouse | Look |
| Shift | Sprint (drains stamina) |
| F | Toggle flashlight |
| Esc | Pause menu |

## Installation

1. Open Unity Hub
2. Add this project folder
3. Open with Unity 2022.3 LTS or newer
4. Open `Assets/Scenes/Menus/MainMenu.unity`
5. Press Play

## Dependencies

- TextMeshPro (included in Unity)
- AI Navigation package (for NavMesh)
- Post Processing (optional, for effects)

## Included Assets

This project includes assets from:
- **FreeHorrorGameKit** by leandrovieiraa (MIT License)
  - Enemy model and animations
  - Forest environment models
  - Flashlight model
  - Horror sound effects

## Development

### Adding New Features

1. Create scripts in the appropriate namespace folder
2. Use `GameManager.Instance` for game state
3. Subscribe to events for loose coupling
4. Use `GameSettings` ScriptableObject for tweakable values

### Performance Tips

- Use object pooling for frequently spawned objects
- Avoid `Find()` at runtime - cache references
- Use assembly definitions for faster compilation
- Keep Update() methods lean

## Credits

- Game Design & Programming: ScaryMeister Team
- Horror Assets: FreeHorrorGameKit
- Engine: Unity

---

*"In the dark forest, Brandon waits..."* 🌲
