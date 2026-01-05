# 🎮 Free 3D Models & Animations for Brandon Horror Game

## Quick Start - Best Resources

### 1. MIXAMO (Adobe) - FREE Characters & Animations
**URL:** https://www.mixamo.com

**Recommended Characters for BrandonAI:**
- **Mutant** - Large hulking creature
- **Vampire A Lusth** - Creepy humanoid
- **Skeletonzombie T Avelange** - Horror zombie
- **Maw J Laygo** - Monster creature  
- **Warzombie F Pedroso** - Aggressive zombie
- **Pumpkinhulk L Shaw** - Large scary monster
- **Demon T Wiezzorek** - Demon character

**Recommended Animations (Search "zombie"):**
- Scary Zombie Pack (12 animations)
- Not So Scary Zombie Pack (24 animations)
- Zombie Idle (Twitching/Standing/Alert/Looking Around)
- Zombie Walk / Creeping Zombie Walk
- Zombie Running / Zombie Run
- Zombie Attack (Swipe/Overhead Two-Hand)
- Zombie Scream
- Zombie Punching/Kicking
- Zombie Biting / Neck Bite
- Zombie Death / Zombie Dying

**How to Download from Mixamo:**
1. Go to https://www.mixamo.com
2. Sign up/Log in (FREE with Adobe account)
3. Select a character OR upload your own FBX model
4. Browse animations and click "Download"
5. Settings for Unity:
   - Format: FBX for Unity (.fbx)
   - Skin: With Skin (first download) or Without Skin (subsequent)
   - Frames per Second: 30
   - Keyframe Reduction: None

---

### 2. Quaternius - FREE CC0 Models & Animations
**URL:** https://quaternius.com

**Recommended Packs:**
- Universal Animation Library (120+ animations)
- Low Poly Characters
- Monster Pack

**License:** CC0 (Public Domain - use freely!)

---

### 3. OpenGameArt - FREE Game Assets
**URL:** https://opengameart.org

**Search for:**
- "horror monster 3D"
- "zombie FBX"
- "humanoid rigged"
- "universal animation library"

---

### 4. Sketchfab - FREE 3D Models
**URL:** https://sketchfab.com/search?features=downloadable&licenses=322a749bcfa841b29dff1571c75f5f0f&sort_by=-likeCount&type=models

**Filter by:**
- Downloadable: Yes
- License: CC0 or CC-BY
- Category: Characters

---

### 5. Characters3D - FREE Rigged Characters
**URL:** https://characters3d.com

**Features:**
- Free rigged humanoids
- Retargetable animations
- FBX/GLB format
- Unity compatible

---

### 6. itch.io - FREE Game Assets
**URL:** https://itch.io/game-assets/free/tag-3d/tag-horror

**Recommended:**
- RancidMilk's Free Character Animations
- Horror environment packs
- Monster character packs

---

### 7. Unity Asset Store - FREE Assets
**URL:** https://assetstore.unity.com/?category=3d&free=true&orderBy=1

**Search for:**
- "horror" (filter: Free)
- "monster character"
- "zombie"
- "creature"

---

## Import Settings for Unity

### FBX Model Import:
```
1. Drag FBX into Assets/Models/Characters/
2. Select the FBX in Project
3. Inspector > Rig tab:
   - Animation Type: Humanoid
   - Avatar Definition: Create From This Model
   - Click "Configure" to verify bone mapping
4. Inspector > Animation tab:
   - Import Animation: ✓
   - Anim. Compression: Optimal
5. Click "Apply"
```

### Animation Import:
```
1. Drag animation FBX into Assets/Animations/Enemy/
2. Select the FBX
3. Inspector > Rig tab:
   - Animation Type: Humanoid
   - Avatar Definition: Copy From Other Avatar
   - Source: Select your character's Avatar
4. Inspector > Animation tab:
   - Select each clip and configure:
     - Loop Time: ✓ (for idle/walk/run)
     - Root Transform Rotation: Bake Into Pose
     - Root Transform Position (Y): Bake Into Pose
     - Root Transform Position (XZ): Based on Original
5. Click "Apply"
```

---

## Recommended File Structure

```
Assets/
├── Models/
│   └── Characters/
│       └── Brandon/
│           ├── Brandon.fbx          <- Main model
│           └── Textures/
│               └── Brandon_Diffuse.png
├── Animations/
│   └── Enemy/
│       ├── Brandon_Idle.fbx
│       ├── Brandon_Walk.fbx
│       ├── Brandon_Run.fbx
│       ├── Brandon_Attack.fbx
│       ├── Brandon_Scream.fbx
│       └── Brandon_Death.fbx
└── Resources/
    └── AnimatorControllers/
        └── BrandonAnimator.controller
```

---

## Animation Controller Setup

Create an Animator Controller with these states mapped to BrandonAI states:

| BrandonAI State | Animation Clip |
|-----------------|----------------|
| Idle | Zombie Idle (Twitching) |
| Patrol | Zombie Walk or Creeping Walk |
| Investigate | Zombie Idle (Looking Around) |
| Stalk | Creeping Zombie Walk |
| Chase | Zombie Running |
| Catch | Zombie Attack + Zombie Biting |
| Teleport | Zombie Scream (or custom effect) |

---

## Additional Free Resources

### Environment Assets:
- **Kenney Graveyard Kit** - https://kenney.nl/assets/graveyard-kit (90 files, CC0, includes animations!)
- **Kenney Modular Dungeon Kit** - https://kenney.nl/assets/modular-dungeon-kit
- **Kenney Nature Kit** - https://kenney.nl/assets/nature-kit
- **Poly.Pizza** - https://poly.pizza (Free 3D models)

### Sound Effects:
- **Freesound.org** - https://freesound.org (CC0/CC-BY audio)
- **Mixkit** - https://mixkit.co/free-sound-effects/ (Free SFX)

### Textures:
- **Polyhaven** - https://polyhaven.com/textures (CC0)
- **AmbientCG** - https://ambientcg.com (CC0)

---

## Your Current Assets

You already have in `Downloads/FreeHorrorGameKit-master`:
- Enemy Model (Slender-style rigged character)
- Battery Model
- Forest Model
- Old House Model
- Glitch Camera Effect
- Player Animations (Idle, Run)
- UI Pages
- Sound Effects

Consider copying these to your main Assets folder if not already done!
