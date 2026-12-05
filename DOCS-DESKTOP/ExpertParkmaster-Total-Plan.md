# ParallelParkmaster’s ParkMania — Total Plan & Work Notes

**Print this for work.**  
**Project:** ExpertParkmaster (Unity 6, portrait parallel park)  
**Owner:** Jack  
**Date:** 2026-07-22  
**Local Unity project:** `Desktop\Projects\ExpertParkmaster\Game\`  
**Architecture living doc:** `Game\Assets\Scripts\ARCHITECTURE.md`

---

## 1. What we already achieved (do not re-break)

| Outcome | Status |
|---------|--------|
| Object-first design (cars, curb, bay, stage, events) | Live |
| Solid collisions (player ↔ lead, player ↔ curb) | Working |
| Curb full screen height (fit to camera view) | Working |
| Green park bay + “Hit P to Park” | Working |
| PARKED! / CURB / CRASH / GAME OVER cards | Working |
| Stage advance after win; retry after fail | Working |
| Single run brain (`RunDirector` + bus) | Live as of this plan |
| Park grades (Ok / Good / Perfect) + coach lines | Live as of this plan |

**Core rule:** *Everything is an object. Graphics + behaviour together. Events are objects too. No dual brains.*

---

## 2. Live object graph (MainGame)

```
MainGameLevelSetup          ← thin scene entry
  │
  ├─ ParallelParkStage      ← spawn player, lead, curb, bay, camera
  │     ├─ CarVehicle (player Dynamic solid)
  │     ├─ CarVehicle (lead Kinematic solid)
  │     ├─ CarController (bicycle drive + Cast)
  │     ├─ Curb (paint + solid strip + fit-to-camera)
  │     └─ ParkingZone (green bay, P confirm)
  │
  └─ RunDirector            ← sole run brain
        ├─ GameplayBus      ← signals only
        ├─ Lives
        ├─ Points (+ ParkGrade)
        ├─ DrivingGate      ← Halt / Resume drive
        ├─ HudView          ← score / lives / stage / P prompt
        ├─ FailFlow         ← hazard → life → card + coach
        └─ WinFlow          ← park → grade + coach → next stage
```

### Signal paths (single ownership)

```
Car solid hit only  →  Bus.HazardHit  →  FailFlow  →  Lives.LoseOne  →  fail card + coach
                         →  RetryStage  or  GameOverExit

Bay + P ready       →  Points.AwardPark  →  Bus.ParkConfirmed  →  WinFlow
                         →  PARKED! (grade + coach)  →  NextStage
```

**Curb does not raise hazard** (player car is sole raiser — no double life loss).

**Legacy `ParkingSessionController`** is disabled by `RunDirector` and only exists as a bus-forward shell for old scene references.

---

## 3. What we just shipped (this session pack)

### P0 — Single brain cleanup

| Change | Purpose |
|--------|---------|
| `DrivingGate` | One Halt/Resume for input + car |
| `HudView` | One writer for score/lives/stage/P prompt |
| Thin `ParkingSessionController` | No second win/fail/HUD loop |
| Curb hazard raise removed | One fail path |
| `Points` only for park score | No ScoreManager on main park path |
| `RunDirector` disables legacy session | Prevents race conditions |

### Product polish

| Change | Purpose |
|--------|---------|
| `ParkGrade` (Ok / Good / Perfect) | Accuracy ≥90% Perfect, ≥70% Good, else Ok |
| `CoachLines` | Fail tips + win praise (Forge-style) |
| Fail/Win cards show coach text | Teaching through play |
| HUD can show last grade | Light feedback without clutter |

**Grade thresholds (tunable in `Points.GradeFromAccuracy`):**

- **Perfect:** accuracy ≥ 0.90  
- **Good:** accuracy ≥ 0.70  
- **Ok:** valid park below 0.70  

---

## 4. Total backlog — improvements still to make

Use this as the work checklist. Priorities from architecture audit + playtests.

### P0 — Finish single-brain hygiene (remaining)

| # | Task | Notes |
|---|------|--------|
| P0.1 | Scene check: Systems has `RunDirector`; session component disabled | Unity Inspector |
| P0.2 | Remove `PlayerHazardSensor` from any remaining spawn/attach | Dead attach path |
| P0.3 | Wire `LeaderboardManager` to `Points.Changed` | Was on ScoreManager only |
| P0.4 | Confirm no second P-key handler in scene scripts | Bay owns P |
| P0.5 | Delete or archive unused `ParkRoundTimer` if unused | WinFlow owns hold |

### P1 — Structure & naming

| # | Task | Notes |
|---|------|--------|
| P1.1 | Rename `ParkingZone` → `ParkingBay` under Stage/World | Folder matches meaning |
| P1.2 | Rename later: `CarVehicle`→`Car`, `CarController`→`CarDrive` | Optional clarity |
| P1.3 | Delete aliases: `ParkingCurb`, `PhysicsPlaygroundLayout`, Phase1 if unused | Less mental load |
| P1.4 | One layout source: keep `ParallelParkLayout` / `MainGameLayout` only | Drop Phase1 dual |
| P1.5 | One vehicle catalog path: prefer `VehicleCatalogData` SO | Static catalogs = fallbacks only |
| P1.6 | Finish vehicle select: dock/slots; drop `VehicleGalleryPicker` if migrated | |
| P1.7 | One pedal input model (GasBrake **or** PedalTouch) | Not both forever |
| P1.8 | `InputBundle.Configure(player)` once on stage ready | Less Find in WireInput |
| P1.9 | Move bay/hazard out of `Training/` namespace | Training ≠ main park loop |
| P1.10 | Fold `MainGameEngine` into RunDirector docs / remove | Thin bag of refs |

### P2 — Feel, teaching, product (gamification)

| # | Task | Object owner |
|---|------|-------------|
| P2.1 | Difficulty tiers (tighter bay, timer, random lead angle) | `ParallelParkStage` params |
| P2.2 | Geometry guides on/off (train vs test) | `ParkingGeometryGuides` |
| P2.3 | Music stings on fail/win/stage | `MusicCrossfader` ← bus |
| P2.4 | Screen shake / haptics | small `Feedback` object |
| P2.5 | Stars or medals separate from lives | `Stars` or extend `Points` |
| P2.6 | Unlock vehicles after N Perfect parks | Monetization + Points |
| P2.7 | Optional stage clock | `StageTimer` object |
| P2.8 | More coach lines / Forge voice (ElevenLabs later) | `CoachLines` + audio |
| P2.9 | Night lot / alternate backgrounds | `ParkingBackground*` |
| P2.10 | Cinemachine roll zoom (MEMORY Phase 2) | Camera object |

### P2 — Performance / polish

| # | Task |
|---|------|
| P2.11 | Cache player/bay/bus on stage ready (no Find every frame) |
| P2.12 | Shared curb face material (no `Shader.Find` each build) |
| P2.13 | Gate verbose logs behind editor flag |
| P2.14 | Split `CompassSquareSprites` only if art pipeline grows |

### Do **not** do yet

- Big-bang namespace rename of all Core files  
- Second run brain “for safety”  
- New arcade modes (rally, dodger) before MainGame is single-source clean  
- Band-aids that re-introduce dual score/lives owners  

---

## 5. Design pillars (locked — from project MEMORY)

| Pillar | Rule |
|--------|------|
| Orientation | Portrait primary (9:16) |
| Scale | **1 world unit = 1 meter** (`GameScale`) |
| Slice 1 idea | Overhead **parallel parking** only |
| Art | Vector / scalable 2D, crisp at zoom |
| Camera | Fit challenge; later roll zoom IN/OUT |
| Feel | Rear-axle bicycle / ICR; discrete A/D notches |
| Fail | Curb / lead hit → life loss |
| Win | In bay + slow + **P** → score + next stage |
| Narrator | Forge Flugelmeister (instructor copy) |

**Gamification note:** One central idea per game. Parallel park is the loop. Grades + coach lines teach without diluting the arcade core. Unlocks and modes come after the loop is boringly reliable.

---

## 6. Playtest checklist (after each code day)

1. Play Main Game from vehicle select.  
2. Screen is **bright** (no stuck dark overlay).  
3. Drive into **lead** → CRASH + coach line + life −1.  
4. Drive into **curb** (full height strip) → CURB + coach.  
5. Reverse into green bay, stop, **P** → PARKED! + Ok/Good/Perfect + coach.  
6. Hold / Enter → next stage, new lead, driving on.  
7. Console: `[Bus]`, `[FailFlow]` / `[WinFlow]`, `[Points]` — not double life logs.  
8. HUD score/lives/stage match reality.  

---

## 7. File map (where to look)

| Concern | Path |
|---------|------|
| Architecture | `Assets/Scripts/ARCHITECTURE.md` |
| Run brain | `Assets/Scripts/Game/RunDirector.cs` |
| Events bus | `Assets/Scripts/Game/GameplayBus.cs` |
| Lives / Points / Gate / HUD | `Assets/Scripts/Game/` |
| Fail / Win / Coach | `FailFlow`, `WinFlow`, `CoachLines` |
| Stage | `Assets/Scripts/Stage/ParallelParkStage.cs` |
| Car | `Core/CarVehicle.cs`, `Core/CarController.cs` |
| Curb | `Core/Curb.cs` |
| Bay | `Training/ParkingZone.cs` (rename later) |
| Scale | `Core/GameScale.cs` |
| Project memory | `Projects/ExpertParkmaster/MEMORY.md` |
| Gamification sources | `Desktop/ExpertParkMaster/gamification expert prompt/` |

---

## 8. Recommended work order (next 2–4 sessions)

| Session | Focus | Done when |
|---------|--------|-----------|
| **A** | Scene hygiene P0.1–P0.5 + playtest checklist | No legacy dual brain in play |
| **B** | Leaderboard on Points + log cleanup | Score submits on park |
| **C** | Rename bay + delete dead aliases | Cleaner folders |
| **D** | One product feature: difficulty **or** music stings | Feels more “game” |
| **E** | Guides toggle + train/test modes | Teaching loop clear |

---

## 9. Session narrative (for context at work)

1. Collisions / park / banner broken → root causes: dual ownership, velocity overwrite, UI RectTransform/CanvasGroup soft-locks.  
2. Fixed physics ownership + event bus pattern.  
3. Refactored toward objects: Stage, Car, Curb, Bay, Lives, Points, Fail/Win.  
4. Curb length fixed to **camera full height**.  
5. This pack: **single brain + grades + coach lines** + this total plan document.

**Principle going forward:** Prefer a new small object over patching a god class. Prefer one signal path over “backup” paths that fight each other.

---

## 10. Quick copy-paste session openers

**Code day:**  
> Continue expert-parkmaster. Unity 6 only. Read ARCHITECTURE.md. One book — MainGame object graph only. No dual brains.

**Design day:**  
> Parallel park is the one idea. Grades + coach teach. No new modes until P0 hygiene is done.

---

## 11. Print tip

- Word / browser: open this `.md`, print landscape or portrait, **12 pt**, margins 0.5".  
- Or open in VS Code / Notepad, print.  
- File location: **`Desktop\ExpertParkmaster-Total-Plan.md`**

---

*End of total plan — 2026-07-22*  
*Unity: 6000.5.2f1 · Scale 1u=1m · RunDirector is the brain*

---

## Voice backlog (2026-07-23)

Product ideas from Cloud voice *Audio Conversation* (not architecture rework):

See `Desktop\Projects\ExpertParkmaster\notes\2026-07-23-audio-conversation-park-ideas.md`

Garage reverse, pull-in vs back-in, stage angles, SFX/horn/haptics, traffic, pedestrians, scenery, emergency vehicles — **after** core loop + email/site weekend P0.
