# The Hollow Pact

> *Every alliance has a price. Every companion has a secret.*

**The Hollow Pact** is a narrative action-RPG built in Unity 6 URP where your companions are powered by a hidden trust system and an LLM dialogue engine. No two playthroughs are the same — your choices reshape companion loyalty, unlocking soft betrayals, agenda-driven deception, and climactic hard betrayals that change the ending.

---

## 🎮 Core Gameplay Loop

```
Hub (Saltmere) → Zone Exploration → Combat Encounters → Dialogue / Decisions
        ↑                                                         ↓
  Return / Save ←←←←←←← Trust Shifts / Betrayal Triggers ←←←←←←←←
```

## 🧠 Hidden Trust System

Companions carry a secret **Trust Score** (0–100) that the player never sees directly. Instead, trust bleeds into:
- Dialogue **tone and evasiveness**
- Combat willingness (sandbagging at Hostile tier)
- Loot-pocketing and soft betrayals
- Narrative beat triggers (hard betrayal at defined thresholds)

| Band | Range | Companion Behaviour |
|---|---|---|
| Devoted | 80–100 | Openly warm, shares secrets, full combat |
| Loyal | 60–79 | Professional, reliable |
| Neutral | 40–59 | Guarded, clipped answers |
| Suspicious | 20–39 | Wary, may sandbag |
| Hostile | 0–19 | Cold, pockets loot, seeks exit |

## 🗡️ Companions

| Companion | Archetype | Hidden Agenda |
|---|---|---|
| Brann Ironveil | Disgraced Knight | Recover his stolen banner |
| Lyra Nightwhisper | Forest Witch | Protect the Thornwood above all |
| Ossian Vex | Reformed Assassin | Locate the Pale Compass before you |
| The Echo | Cursed Remnant | Return to the cursed opera house |

## 🏗️ Tech Stack

| Layer | Technology |
|---|---|
| Game Engine | Unity 6 (URP 17) |
| Scripting | C# (.NET 9, Unity 2024) |
| AI Dialogue | Anthropic Claude API (Sonnet + Haiku) |
| Vector Memory | pgvector (Postgres) |
| Voice Input | Unity Microphone API + Whisper STT |
| Voice Output | ElevenLabs TTS |
| Backend | FastAPI (Python 3.12) |
| Infrastructure | Docker Compose |

## 📁 Project Structure

```
Assets/HollowPact/
├── Scripts/
│   ├── Core/           # GameManager, GameState, phase FSM
│   ├── Companion/      # TrustSystem, BehaviorTree, CompanionPersonality
│   ├── Player/         # PlayerCharacter, PlayerInputHandler, PlayerCombat
│   ├── Combat/         # EnemyBase, CombatManager, BetrayalSystem
│   ├── Dialogue/       # DialogueManager (push-to-talk LLM)
│   ├── Quest/          # Quest ScriptableObject, QuestManager
│   ├── World/          # ZoneManager, LootSystem, InteractableObject
│   ├── Audio/          # BarkPlayer, MusicManager
│   ├── UI/             # HUDManager, CompanionPortraitUI, MainMenuUI
│   └── Save/           # JSON save system
├── Data/
│   └── Quests/         # Quest ScriptableObject instances
└── Art/                # URP-ready materials, VFX
```

## 🚀 Getting Started

### Prerequisites
- Unity 6 (6000.x LTS) with URP package
- Python 3.12+ (for the AI backend)
- Docker Desktop (for Postgres/pgvector and Redis)

### Running the AI Backend
```bash
cd server/
docker compose up -d
uvicorn orchestration.main:app --reload
```

### Unity Setup
1. Open project in Unity Hub (select Unity 6 editor)
2. Open `Assets/Scenes/HubScene.unity`
3. Press Play — companion dialogue requires the AI backend running locally

## 🎨 Art Direction

The visual language draws from **dark fantasy ink-wash** aesthetics:
- **URP**: Post-processing with bloom, vignette, and chromatic aberration
- **Lighting**: Baked + mixed lighting, warm lantern light contrasted with cold blue moonlight  
- **Palette**: Deep navy, ash grey, ember orange, and bone white

## 📜 License

MIT — see `LICENSE` for details.
