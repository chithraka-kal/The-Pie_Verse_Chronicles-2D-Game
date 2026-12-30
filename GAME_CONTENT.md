# The Pie-Verse Chronicles — Game Content & World Plan

> **Creative Bible:** Holds the world map, level progression, story, characters, enemies, and dialogue plans.
> *(Technical decisions, architecture, and dev phases live in [PROJECT_LOG.md](PROJECT_LOG.md).)*

---

## Story So Far (Demo — Levels 1 & 2)

### Overview
- **Protagonist:** **ManiYa (Kapila)** (inspired by Kapila Undukapuchcha), a member of the **SES Team**.
- **Inciting Incident:** On an ordinary day, a rat steals Kapila's technology. Chasing it through the city leads him down into the sewers, uncovering a sprawling underground world, an organized rat resistance, kidnapped workers turned into cyborgs, mysterious blue aliens, and a looming greater threat connected to **Chanux Bro**.
- **Core Theme:** Morally complex conflict — the rats have a real grievance (human refinery pollution destroying their underground water), but their revenge has crossed a line (kidnapping innocent ordinary workers for horrifying cyborg experiments).

### Key Characters & Factions
- **Kapila:** Surface dweller, member of the SES Team. Entered the underground simply to recover his stolen tech.
- **SES Team (Full Real Roster):**
  - **ManiYa (Kapila)** — Protagonist.
  - **ChAbhi** — Meets Kapila after Level 1 (City) and gives the **High-Beam Torch** for the sewers.
  - **myHub LK (Dilshan)** — Meets Kapila after Level 2 (Sewers) and gives the **Kinetic Double-Jump Boots** for the jungle.
  - **LionKolla** — Meets Kapila after Level 3 (Jungle) and gives the **Plasma Dash Module** for the Alien World.
  - **Stories of Niko (Niko)** — Meets Kapila after Level 4 (Alien World) and gives the **Anti-Virus Overclock** for the Digital Realm.
  - **Jonty** — The current SES Team member who went **missing underground** while investigating the chaos; his encrypted distress signal triggers the Level 5 ending twist!
- **Chanux Bro:** An **alien ruler** of the Alien World who wants to conquer and control Earth using his technology. He unleashes the **TipTop Virus** to brainrot humanity so Earth falls without a fight. All level bosses serve under him *except* the Rat Boss.
- **The Rat Resistance & Rat Boss:** Organized underground rats **fighting AGAINST Chanux Bro**. The Rat Boss sends his minions to steal tech gadgets to defend *his own kind* (not humans) from Chanux Bro's coming invasion.
- **Missing SES Team Member (Jonty):** **Jonty**, a current member of Kapila's SES Team, went missing underground while investigating the chaos — tied to the Cultist Rat's warning, tracked in Chanux Bro's Citadel, and revealed alive via an encrypted distress signal in the Level 5 ending twist.

### Story Beats (Demo Arc)
1. **The Stolen Technology (Level 1 — City):** A rat steals Kapila's tech. Kapila chases it through the city; after a confrontation, the rat escapes into the sewer system. Kapila follows it underground.
2. **Entering the Sewers (Level 2 — Early):** Dark, polluted tunnels with polluted water, unstable platforms, spikes, hostile & knife-wielding rats, plus workers and construction areas hinting at a much larger underground network.
3. **Deeper Underground — The Caves (Level 2 — Mid):** Transitions into deep caves with falling spikes, bat colonies, spider webs, and a striking crystal-lit cavern. Kapila meets a **rat asking for help** — shifting the rats from simple enemies to something more complex.
4. **The Strange Encounter (Level 2 — Mid):** Kapila witnesses **three blue aliens and several dead rats** — hinting something else is hunting the rats too. Continues past another crystal/waterfall/underground water source area.
5. **The Rats & Their Resistance:** Kapila reaches organized rat territory — tech theft, cyborg experiments, and anti-human anger driven by refinery water pollution.
6. **The Cultist Rat & SES Team:**
   - **Cultist Rat:** *"Hey, surface dweller... It's rare to see surface people down here."*
   - **Kapila:** *"Rare? You mean 'never'?"*
   - **Cultist Rat:** *"Ooh boy, you know little bit of this world..."*
   - **Cultist Rat:** *"He left behind chaos... His gang is called 'SES Team'."*
   - **Kapila:** *"Hah, SES Team? You know I'm one of them too."*
   - **Cultist Rat:** *"Ooh, I know boy, I know you very well."*
7. **The Refinery & Missing Workers:** Kapila finds drones, industrial machines, and kidnapped refinery workers turned into abandoned failed cyborgs:
   - **Kapila:** *"What the hell are those missing workers?"*
   - **Kapila:** *"Hey, hold on. Are you okay? Can you talk?"*
   - **Worker:** *"I don't know, man. I don't know. I just want to go home."*
8. **Approaching the Rat Boss & Chanux Bro:** Hostile rat squads guard the path (*"Don't let him go any further! Stop him! Attack!"*), followed by a 5-rat guard unit warning each other that Kapila is here. Behind the resistance lies their fear of **Chanux Bro**.
9. **Demo Ending:** Kapila reaches the gate leading to the **Rat Boss**, where the demo ends before the confrontation (*"The Pie Verse Chronicles continues..."*).

### The 9 Main Mysteries Established
1. **The stolen technology:** Why did the rat steal Kapila's tech, and what does the resistance plan to do with it?
2. **The underground resistance:** How did the rats organize, and what is the full purpose of their operation?
3. **The pollution:** What is happening with the refinery system, and how far does the environmental damage extend?
4. **The missing workers:** How many workers were kidnapped, and what other experiments are underway?
5. **The aliens:** Why are the three blue aliens underground, and what happened to the dead rats?
6. **The cultist rat:** Who left behind the chaos, and why does the cultist know Kapila so well?
7. **The SES Team:** What is the SES Team's history underground, and how is Kapila tied to it?
8. **The Rat Boss:** What is his ultimate objective, and what does he know about the larger threat?
9. **Chanux Bro:** Why do the rats fear him, and how is he connected to the underground world (and later realms)?

---

## World Map & 5-Level Progression

```mermaid
flowchart LR
    L1["Level 1: City"] -->|"Sewers Enter"| L2["Level 2: Underground Tunnels & Cave"]
    L2 -->|"Climb / Ascend out of cave"| L3["Level 3: Jungle & Ancient City"]
    L3 -->|"Ancient Temple Portal"| L4["Level 4: Alien World"]
    L4 -->|"Transition (TBD)"| L5["Level 5: Digital Realm"]
```

---

### Level 1 — City
- **Scene:** `Assets/Scenes/Level 1 - City.unity`
- **Dev Status:** Complete (street chase, rooftops, TipTop Virus clues, Street Tech Enforcer Boss Arena, and sewer entrance to Level 2)
- **Theme / Setting:** Urban city environment with early signs of the **TipTop Virus** spreading across screens and citizens (`TikToker` enemies).
- **Level Flow & Transition:**
  - Starts on an ordinary day when a rat steals Kapila's technology.
  - Kapila chases it across city streets and rooftops, spotting eerie **TipTop Virus** warnings & brainrot clues on neon billboards/screens.
  - Defeats the **Street Tech Enforcer** (working under Chanux Bro) blocking the alley, and follows the rat into the **sewers** → **Level 2**.
- **Key Landmarks / Mechanics:** City chase, elevator, rooftops, neon alley & overpass, TipTop Virus clues, Street Tech Enforcer Boss Arena, sewer entrance.
- **Story / Dialogue Beats:** Inciting incident (stolen tech), early TipTop Virus warning clues, Street Tech Enforcer boss fight, pursuit into the sewers.

---

### Level 2 — Underground Tunnels & Cave
- **Scene:** `Assets/Scenes/Level 2 - Underground Tunnels.unity`
- **Dev Status:** Demo release (mostly done; currently ends at the gate before the Rat Boss)
- **Theme / Setting:** Polluted sewer tunnels → worker/construction zones → deep caves & crystal caverns → waterfall/water source → rat resistance territory & refinery/cyborg labs.
- **Level Flow & Transition:**
  - Enters from the Level 1 city sewers.
  - Progresses through tunnels, caves, crystal areas, blue-alien encounter, Cultist Rat, refinery/failed cyborgs, and rat guard squads.
  - **Post-demo continuation:** Confrontation with the **Rat Boss** beyond the gate, followed by a **climb / vertical ascent** out of the cave to the surface, leading into **Level 3 (Jungle)**.
- **Key Landmarks / Mechanics:** Torch light, checkpoints, traps, polluted water, falling platforms, falling spikes, bat colonies, spider webs, drones, NPC dialogue, Rat Boss encounter (to be built).
- **Story / Dialogue Beats:** Rat asking for help, 3 blue aliens & dead rats, Cultist Rat (SES Team mystery), failed cyborg worker (*"I just want to go home"*), Chanux Bro threat reveal, Rat Boss showdown.

---

### Level 3 — Jungle & Abandoned Ancient City
- **Scene:** `Assets/Scenes/Level 3 - Forest.unity` *(kept filename for Build Settings/GUID safety; theme is Jungle & Ancient Mayan/Alien City)*
- **Dev Status:** Playable 3-zone + Temple Climax build ready (generated via `Tools/Pie-Verse/Build Level 3 (Jungle)`)
- **Theme / Setting:** Lush jungle hiding an **abandoned ancient city** with **Mayan-style / alien-linked** ruins, glowing cyan rune monoliths, and a deep temple interior.
- **Level Flow & Transition:**
  1. **Zone 1 — Cave Exit & Sunlit Jungle Edge:** Kapila emerges from the underground cave mouth into sunlit jungle terrain with mossy terraces, hanging vines, and introductory wildlife (`Frog`, `Slime Blue`).
  2. **Zone 2 — Dense Jungle Canopy & River:** Checkpoint 1, jungle river crossing (`WaterSimple`) with collapsing ruin bridges (`FallingPlatform`), spike traps, and an optional upper canopy route (`BatEnemy`, `FlyingEye`, bonus `HealthPickup`).
  3. **Zone 3 — Abandoned Ancient Mayan/Alien City:** Checkpoint 2, stone brick pyramid terraces, glowing cyan-rune Mayan monoliths (`mayan_pillar.png`), sunken spike pits, crumbling chasm bridges, and patrolling guardians.
  4. **Zone 4 — Ancient Temple Interior & Alien Portal:** Checkpoint 3 outside the overgrown `temple_arch.png`, enclosed dim temple chamber with final guardians, leading to the humming **`alien_portal.png`** (`PortalPulse` + `LevelMove_Ref`) transporting Kapila to **Level 4 (Alien World)**.
- **Key Landmarks / Mechanics:** 3 checkpoints, collapsing bridges, spike traps, pit kill-zone respawn, URP 2D point lighting (sunbeam, bioluminescent canopy, cyan alien runes, violet-cyan portal), localized cave/waterfall/portal ambience + `arcane-temple-16802.mp3` BGM.
- **Story / Dialogue Beats:**
  1. **Cave Exit:** Kapila reacts to emerging from the tunnels into an uncharted jungle.
  2. **Ruins Sighting:** Kapila spots centuries-old carved stone pillars buried under jungle roots.
  3. **Alien Glyphs:** Kapila recognizes the glowing blue markings matching the three blue aliens from the underground cave.
  4. **Temple Portal:** Kapila hears the portal hum and steps through to chase the SES Team / alien mystery into Level 4.

---

### Level 4 — Alien World (Chanux Bro's Homeworld)
- **Scene:** `Assets/Scenes/Level 4 - Alien World.unity`
- **Dev Status:** Full 8-chapter build ready (`Tools/Pie-Verse/Build Level 4 (Alien World)`)
- **Theme / Setting:** **Chanux Bro's** violet/indigo alien homeworld — crystal caverns, crashed fleet, floating obsidian archipelagos, Alien Citadel & reactor, and Chanux Bro's Throne Sanctum.
- **Level Flow & Transition:**
  - Arrives via the Level 3 temple portal and fights through Chanux Bro's forces to confront **Chanux Bro — Alien Ruler** himself in Chapter 8!
  - **The Turning Point:** After defeating **Chanux Bro**, Kapila returns to the **City** thinking Earth is saved — only to discover the **TipTop Virus** was already released and people's minds are already brainrotted. To stop the virus at its source, Kapila must enter the **Digital Realm Gateway** → **Level 5**.
- **Story / Dialogue Beats:**
  1. **Alien Arrival:** Realizes this is Chanux Bro's homeworld.
  2. **Invasion Fleet:** Sees the broadcast towers beaming the TipTop Virus toward Earth.
  3. **Alien Citadel:** Uncovers logs proving Chanux Bro triggered the TipTop upload before Kapila arrived.
  4. **Digital Corruption:** The spire walls glitch with the live TipTop Virus signal.
  5. **Chanux Bro Showdown & City Return:** Defeats Chanux Bro, learns the virus is already infecting Earth's minds, and dives into the **Digital Realm Gateway**!

---

### Level 5 — Digital Realm (Serious Epic Finale — Destroying the TipTop Virus)
- **Scene:** `Assets/Scenes/Level 5 - DIgital Relm.unity`
- **Dev Status:** Full 8-chapter Grand Finale build ready (`Tools/Pie-Verse/Build Level 5 (Digital Realm)`)
- **Theme / Setting:** High-stakes cyber mainframe housing the live **TipTop Virus** — emerald/cyan server towers, memory banks, logic gates, crimson firewall gauntlet, and the Central Virus Core Arena.
- **Level Flow & Transition:**
  - Kapila enters the Digital Realm to destroy the **TipTop Virus** itself before humanity's brainrot becomes permanent.
  - Battles through the Crimson Firewall into the Central Core Arena to destroy **The TipTop Virus — Digital Overmind** (Final Boss, 650 HP) and shut down the `PieVerse_VictoryCore`!
- **Ending & Final Twist:**
  - Destroying the TipTop Virus Core purges the brainrot and frees Earth's minds — **ending the main campaign**.
  - **Final Twist:** Just before the Digital Realm shuts down, a faint encrypted distress signal flickers across the terminal — the **missing SES Team member** is still alive, trapped somewhere deeper in the network...
