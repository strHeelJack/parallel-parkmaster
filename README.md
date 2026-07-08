# ParallelParkmaster's ParkMania

**Private** Unity 6 project — parallel-parking trainer (portrait 2D).

| | |
|--|--|
| **Engine** | Unity **6000.5.2f1** |
| **Open this folder in Hub** | `Game/` |
| **Owner** | Jack (`strHeelJack`) |

## Quick start

1. Unity Hub → **Add** → select `Game/`
2. Editor menu: **ParkMaster → Play Main Game**
3. **Game** tab (not Scene) → **Play**
4. Hold **W/S** gas/reverse, **A/D** steer, **Space** brake

See `COMPUTER-SELF-TRAINER.md` for trackball + troubleshooting.

## Steering & wheels (current design)

- **Ackermann** lock per archetype (`CarSteeringSpec`) — inside tire sharper than outside
- **Yaw** from bicycle model × feel multiplier + low-speed crawl assist (`CarController`)
- **Four overlay tires** pivot on their own centers (`CarWheelVisualizer`); front pair follows wheel state; body art leaves wells empty on three-section cars

## Repo layout

```
ExpertParkmaster/
  Game/                 ← Unity project root
  MEMORY.md             ← durable facts (Grok Cloud upload)
  COMPUTER-SELF-TRAINER.md
  design-sources/
  README.md
```

## Private GitHub

Local git lives at this folder root. Do **not** commit `Game/Library/`.

Create the empty **private** repo on GitHub (or GitHub Desktop), then:

```powershell
cd "C:\Users\str.Heel(Jack)\Desktop\Projects\ExpertParkmaster"
git remote add origin https://github.com/<YOU>/<REPO>.git
git branch -M main
git push -u origin main
```

Replace `<YOU>/<REPO>` with your private repo path.
