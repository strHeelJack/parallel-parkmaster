# ParallelParkmaster's ParkMania

Unity 6 parallel-parking trainer (portrait 2D). Lab repo for [revengie.com](https://revengie.com) / str.Heel(Jack).

| | |
|--|--|
| **Engine** | Unity **6000.5.2f1** |
| **Open this folder in Hub** | `Game/` |
| **Owner** | Jack (`strHeelJack`) |

## TODO when you come back

- [ ] Unity Hub → **Add** this project’s `Game/` folder (path changed 2026-09-04). Old Hub listing is stale.
- [ ] Docs that used to live on Desktop: `DOCS-DESKTOP\` (cheat sheet, total plan, seed PDFs).

## Play in the browser

The phone build is in `docs/`. GitHub Pages serves it at:

https://strheeljack.github.io/parallel-parkmaster/

The same files also run from this PC at `http://192.168.1.116:8080` while that server is on. Same Wi-Fi.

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

## GitHub + LFS

Public repo: [github.com/strHeelJack/ParallelParkmaster](https://github.com/strHeelJack/ParallelParkmaster)

Local git lives at this folder root. Do **not** commit `Game/Library/`.

| File | Role |
|------|------|
| `.gitignore` | Drops Library, Temp, Logs, UserSettings, builds, secrets |
| `.gitattributes` | **Git LFS** for images, sprites, audio, video, 3D, PDF |

**LFS tracks:** `*.png/jpg/tga/psd/…`, `*.wav/mp3/ogg/…`, sprites under `Assets/Sprites/`, design PDFs, etc.  
**Normal git (text):** `*.cs`, `*.meta`, `*.unity`, `*.prefab`, `*.asset`

Requires [Git LFS](https://git-lfs.com/) (`git lfs install` once per machine).

Create the empty **public** repo `ParallelParkmaster` on GitHub (no README), then:

```powershell
cd "C:\Users\str.Heel(Jack)\Desktop\Projects\ExpertParkmaster"
git remote add origin https://github.com/strHeelJack/ParallelParkmaster.git
git branch -M main
git push -u origin main
```

First push uploads LFS objects automatically. GitHub free LFS quota applies.
