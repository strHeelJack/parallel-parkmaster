# Open Expert Parkmaster in Unity Hub

## Project path (copy this into Hub → Add project from disk)

```
C:\Users\str.Heel(Jack)\Desktop\Projects\WEBSITES\Revengie Website\CODE\ParallelParkmaster\Game
```

## Quick start

1. **Unity Hub** → **Add** → **Add project from disk** → select the `Game` folder above.
2. Open with **Unity 6000.5.2f1** (Unity 6).
3. In the Editor menu: **ParkMaster → Build Phase 1 Scene** (first time, or after script changes).
4. Press **Play** (use the **Game** tab, not Scene view).

Or double-click **`ParallelParkmaster's ParkMania`** in `Desktop\ExpertParkMaster\` (or run `Start-ExpertParkmaster.ps1` in this project folder) — it copies the path and launches the Editor if installed.

## Controls

| Input | Action |
|-------|--------|
| **GAS** hold / **W** | Accelerator (direction from gear) |
| **BRAKE** hold / **S** / Space | Brake; release gas to **coast** |
| **R/N/D/P** stick / **U I O P** | Reverse · Neutral · Drive · Park |
| **A / D** (double-tap) | Steer notches left / right |
| **PARK** button / **P** | Park gear + confirm when ready in bay |

## What you should see

- Top-down **2D** parking lot (grey tiles, curb on the left).
- **Two cars** in parallel **ready stance** — red player behind, grey lead car ahead.
- **Compass marker** on each car hood (gold on red, silver on grey) showing forward.
- Green **parking bay** outline **behind** the lead car (same lane — finish box).
- Left-side **GAS / REV / BRAKE** touch pedals.

Baseline art is procedural squares (compass + square) — no external assets required.