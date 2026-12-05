# Expert Parkmaster Mania

**Slug:** `expert-parkmaster`  
**Type:** code — Unity 6 mobile game (C#)  
**Status:** active — Phase 1 playable in `Game/`
**Grok Cloud project name:** `expert-parkmaster`

## Mission

Build a **portrait top-down parallel-parking trainer** with realistic 2D physics, Viking instructor flair, lesson IAPs, and community leaderboard maps. Standalone code entity — not tied to book or creative-writing slugs.

## Current phase

**Phase 1 — playable + feel/juice pass**

- Unity project: `Game/` (6000.5.2f1)
- Drive path: ICR rear-axle bicycle (hardened 2026-07-08)
- Feel: parking speeds, soft throttle, crawl assist, yawFeel on δ (`CarController`)
- Win juice: `ParkSuccessOverlay` (score punch) + crash overlay; zone score lockout

## Next action (Play test)

1. **Game** tab aspect → **9:16** or **720×1280** (not Hub)
2. **ParkMaster → Play Main Game** → Play → START → pick car
3. Console: `[Camera] FramePlayable ortho=…` — limo/truck leads should zoom out; **entire green bay** on-screen above pedals
4. Feel-check: W launch, coast into bay, double-tap A/D
5. Park → **P** / **PARK** → **PARKED!**; curb/lead hits → CURB/CRASH −1 life
6. Further: SFX, instructor lines, art pass

## Key files (hot — safe to load)

| File | Purpose |
|------|---------|
| `MEMORY.md` | Durable facts for Grok Cloud (~80 lines) |
| `PROJECT.md` | Phase tracker + session opener |
| `COMPUTER-SELF-TRAINER.md` | Play flow + input |
| `Game/Assets/Scripts/Core/CarController.cs` | ICR drive + feel knobs |
| `Game/Assets/Scripts/UI/ParkSuccessOverlay.cs` | Win/score juice |

## Session opener

> Continue **expert-parkmaster**. Read PROJECT.md and MEMORY.md. Unity 6 C# — feel tuning then win/score juice. Prefer ParkMaster → Play Main Game, Game tab.

---
*Last updated: 2026-07-18*
