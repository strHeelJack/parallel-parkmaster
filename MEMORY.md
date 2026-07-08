# Expert Parkmaster — Project Memory

Upload **only this file** to Grok Cloud project **`expert-parkmaster`**.

## Local folders

```
C:\Users\str.Heel(Jack)\Desktop\Projects\ExpertParkmaster\Game\   ← Unity 6 project (open this)
C:\Users\str.Heel(Jack)\Desktop\Projects\ExpertParkmaster\        ← docs + launcher
```

## Identity

- **Slug:** `expert-parkmaster`
- **Title:** **ParallelParkmaster's ParkMania** (narrator: Forge Flugelmeister)
- **Owner:** Jack
- **Engine:** **Unity 6** (6000.5.2f1) + **C#** — confirmed ship target (Godot dropped 2026-07-04)
- **Platform:** **portrait mobile** primary; desktop/editor for dev + luxury wheel
- **Status:** Phase 1 loop in Unity 6 — title → select → parallel park. 2026-07-08: input fix; snappier Ackermann + crawl steer; pivot tire overlays. **Private git** local at `Projects\ExpertParkmaster` (`main` @ initial commit) — push to private GitHub when remote exists.
- **Git:** repo root = `Desktop\Projects\ExpertParkmaster` (not `Game/`). `Library/` ignored.

## Realm (anti-mix)

- Standalone game code only — no KDP / fiction slugs
- Related cold: `old-goat-driving-school` — separate sandbox

## Game design (locked 2026-07-04)

| Pillar | Rule |
|--------|------|
| **Orientation** | Portrait only (720×1280 design base) |
| **Art** | **Vector / scalable 2D** — crisp at any zoom; SVG or procedural sprites |
| **Camera** | **Smooth roll zoom IN/OUT** — parking tight overhead; later modes (lane dodger, top-down racer, endless) zoomed OUT; Cinemachine or eased ortho tween — never snap |
| **Slice 1** | Overhead parallel parking, gas/brake, obstacle car, curb hit = fail + reset, zone = win |
| **Later modes** | All three arcade types as tutorials — each rolls camera OUT |

## Elevator pitch

Portrait top-down parallel-parking trainer with realistic `Rigidbody2D` physics. Forge Flugelmeister narrates. Score → unlock → leaderboards. Dreamcast-era visual floor + chiptune beds.

## Startup (get Editor visible)

1. Run `Start-ExpertParkmaster.ps1` or Desktop shortcut **ParallelParkmaster's ParkMania**
2. First time: Hub **Import project** → paste `...\ExpertParkmaster\Game`
3. In Editor: **ParkMaster → Build Phase 1 Scene** → press **Play**

## Packages in use

`com.unity.feature.2d`, `inputsystem`, `ugui`, `purchasing`, `timeline`, Physics2D

## Planned adds

| Add | When |
|-----|------|
| Cinemachine | Phase 2 — roll zoom |
| `com.unity.vectorgraphics` or SVG pipeline | Phase 2 — vector art |
| `com.unity.2d.pixel-perfect` | Phase 2 — crisp retro |

## Input

Mobile: gas/brake touch zones. Desktop: mousewheel + WASD. PP mode: steering disabled. Luxury: racing wheel via `DesktopLuxuryInput.cs`.

## Session opener

> Continue **expert-parkmaster**. Unity 6 only. Portrait vector parking first; roll zoom; arcade modes later. Read MEMORY.md — no book mixing.

---
*Last updated: 2026-07-05*