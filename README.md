<div align="center">

# THE PIE-VERSE CHRONICLES

**A story-driven 2D pixel-art action-platformer built in Unity (URP 2D).**

[![Official Game Page](https://img.shields.io/badge/Game%20Page-chithraka--dev.netlify.app-10b981?style=for-the-badge)](https://chithraka-dev.netlify.app/pie-verse)
[![Play on itch.io](https://img.shields.io/badge/Play%20on-itch.io-fa5c5c?style=for-the-badge&logo=itchdotio&logoColor=white)](https://chithraka.itch.io/the-pie-verse-chronicles-2d)
[![Unity](https://img.shields.io/badge/Unity-2021.3.39f1-000000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-URP%202D-6366f1?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/csharp/)

<img src="https://chithraka-dev.netlify.app/pie-verse/hero.jpg" alt="The Pie-Verse Chronicles Banner" width="820" />

</div>

---

## Story

What begins as an ordinary day in the city turns into a multi-realm war for humanity's mind.

A rat steals **ManiYa (Kapila)'s** technology and bolts into the sewers. Chasing it underground uncovers a polluted subterranean empire, kidnapped refinery workers turned into failed cyborgs, a rat resistance arming itself against an alien conqueror, and the disappearance of fellow **SES Team** member **Jonty**.

Behind it all is **Chanux Bro** — an alien ruler unleashing the **TipTop Virus** to brainrot Earth so humanity falls without a fight. To stop him, Kapila must fight across **five interconnected realms**, reunite with the SES Team to unlock new gear after every boss, and dive into the **Digital Realm** to destroy the virus at its core.

---

## The 5-Level Campaign

```mermaid
flowchart LR
    L1["Level 1: City"] -->|"Sewers"| L2["Level 2: Underground Tunnels"]
    L2 -->|"Self-Destruct Escape"| L3["Level 3: Jungle & Ancient City"]
    L3 -->|"Alien Portal"| L4["Level 4: Alien World"]
    L4 -->|"Digital Gateway"| L5["Level 5: Digital Realm"]
```

| # | Realm | Scene | Boss | Highlights |
| :-: | :--- | :--- | :--- | :--- |
| **1** | **City** | `Level 1 - City.unity` | **Street Tech Enforcer** | Rooftop chase, neon streets, early TipTop Virus clues, sewer descent |
| **2** | **Underground Tunnels** | `Level 2 - Underground Tunnels.unity` | **The Rat Boss** *(rogue anti-Chanux faction)* | Crystal caverns, Cultist Rat, refinery cyborg labs, **75s Self-Destruct Escape Run** |
| **3** | **Jungle & Ancient City** | `Level 3 - Forest.unity` | **Ancient Mayan Golem** | Canopy ruins, Koha squads, sunken catacombs, alien rune temple & portal |
| **4** | **Alien World** | `Level 4 - Alien World.unity` | **Chanux Bro** | Violet crystal caverns, crashed fleet, floating citadel, throne sanctum |
| **5** | **Digital Realm** | `Level 5 - Digital Realm.unity` | **The TipTop Virus — Overmind** | Corrupted data highways, glitch firewalls, final boss & encrypted **Jonty** twist |

---

## The SES Team & Progressive Gear

After conquering each level's boss, Kapila meets a real **SES Team** member who equips him with a permanent ability for the next realm:

| Member | Role | Meets After | Tool / Ability Granted |
| :--- | :--- | :--- | :--- |
| **ManiYa (Kapila)** | Protagonist | Start | 3-Hit Melee Combo & Agile Platforming |
| **ChAbhi** | SES Field Tech | Level 1 (City) | **High-Beam Torch** — cuts through sewer darkness |
| **myHub LK (Dilshan)** | SES Mobility Lead | Level 2 (Underground) | **Kinetic Double-Jump Boots** — mid-air second jump |
| **LionKolla** | SES Heavy Assault | Level 3 (Jungle) | **Plasma Dash Module** — high-speed air/ground burst |
| **Stories of Niko (Niko)** | SES Cyber Specialist | Level 4 (Alien World) | **Anti-Virus Overclock** — +50% attack damage |
| **Jonty** | Missing SES Operative | Level 5 Ending | Encrypted underground distress signal (`ID: [JONTY]`) |

---

## Key Features

- **5 Full-Scale Levels + Boss Arenas** — Every level culminates in a dedicated multi-phase boss fight with health bar UI, projectiles, arena lock-in, and post-boss progression.
- **Self-Destruct Escape Sequence** — Defeating the Rat Boss triggers a timed tunnel collapse with flashing emergency lights, falling ceiling rocks, spikes, and collapsing bridges.
- **Dynamic 2D Lighting (URP 2D)** — Atmospheric torches, neon city signs, bioluminescent jungle canopies, alien crystals, and glowing digital grids.
- **Interactive Dialogue System** — Story-driven NPC encounters, lore clues, and boss introductions with fast typewriter pacing and UI-safe input handling.
- **Main Menu Level Map & Unlock Progression** — Interactive world map with persistent level unlocks (`PlayerPrefs`).
- **Offline-First Update Checker** — Built-in Settings Wheel on the Main Menu quietly checks [version.json](https://chithraka-dev.netlify.app/pie-verse/version.json) when online and shows an update badge when a newer build is released, while staying 100% playable offline.

---

## Screenshots

| Level 1 — City | Level 2 — Underground Tunnels |
| :---: | :---: |
| ![Level 1 City](https://chithraka-dev.netlify.app/pie-verse/level1.png) | ![Level 2 Underground](https://chithraka-dev.netlify.app/pie-verse/level2.png) |

---

## Controls

| Action | Input |
| :--- | :--- |
| **Move** | `A` / `D` or `Left` / `Right` Arrow |
| **Jump / Double Jump** | `Space` / `W` *(Double Jump unlocked after Level 2)* |
| **Melee Combo (3-Hit)** | `Left Click` / Attack key |
| **Plasma Dash** | `Shift` *(unlocked after Level 3)* |
| **Interact / Advance Dialogue** | `E` / Click dialogue prompt |
| **Pause** | `Esc` |

---

## Project Structure

```text
The-Pie_Verse_Chronicles-2D-Game/
├── Assets/
│   ├── Art/ & Sprites/         # Pixel-art tilesets, characters, custom bosses & props
│   ├── Audio/                  # BGM, combat SFX, and localized ambient audio
│   ├── Editor/                 # Unity Editor utilities (Level Map wirer & dev unlock tools)
│   ├── Prefabs/                # Player, enemies, checkpoints, hazards, platforms
│   ├── Resources/UI/           # Runtime UI assets (Settings Wheel badge, etc.)
│   ├── Scenes/                 # MainMenu + Levels 1–5 + QuitScene
│   └── Scripts/
│       ├── Boss/               # BossController, BossArenaController, BossHealthBarUI, BossProjectile
│       ├── Environment/        # LevelProgress, EscapeSequence, PortalPulse, FallingPlatform
│       ├── Player/             # PlayerController, PlayerTools, Attack, Combat audio
│       └── UI/                 # MenuManager, DialogueManager, MainMenuSettingsPopup
├── GAME_CONTENT.md             # Full creative bible, canon story, mysteries & level plans
├── PROJECT_LOG.md              # Append-only technical & architecture decision log
└── ProjectSettings/            # Unity 2021.3.39f1 project & build settings
```

---

## Getting Started (Development)

### Requirements
- **Unity Hub** with **Unity `2021.3.39f1` (LTS)** (Universal Render Pipeline 2D)

### Setup
1. **Clone the repository:**
   ```bash
   git clone https://github.com/chithraka-kal/The-Pie_Verse_Chronicles-2D-Game.git
   ```
2. **Open in Unity Hub:**
   Add the cloned folder in Unity Hub and open it with **Unity 2021.3.39f1**.
3. **Run the game:**
   Open `Assets/Scenes/MainMenu.unity` (or any level scene under `Assets/Scenes/`) and press **Play**.
4. **Dev Utility:**
   Use `Tools → Pie-Verse → Unlock All Levels` or `Reset Level Unlocks` in the Unity top menu to test level-map progression.

---

## Links & Credits

- **Official Game Page & Update Hub:** [chithraka-dev.netlify.app/pie-verse](https://chithraka-dev.netlify.app/pie-verse)
- **itch.io Release:** [chithraka.itch.io/the-pie-verse-chronicles-2d](https://chithraka.itch.io/the-pie-verse-chronicles-2d)
- **Developer:** [Chithraka Kalanamith (`chithraka-kal`)](https://github.com/chithraka-kal)
- **Documentation:** [GAME_CONTENT.md](GAME_CONTENT.md) · [PROJECT_LOG.md](PROJECT_LOG.md)

## License

This project is developed as a solo indie game and portfolio project. Please respect the licenses of all included third-party art and audio assets.
