# ExpertParkmaster — Object Architecture

## Rule

**Everything is an object.** World things own art + collision.  
**Events are objects too.** One run brain: `RunDirector`.

## Live MainGame graph

```
MainGameLevelSetup
  → ParallelParkStage (cars, curb, bay, camera)
  → RunDirector
       ├─ GameplayBus
       ├─ Lives
       ├─ Points (+ ParkGrade)
       ├─ DrivingGate
       ├─ HudView
       ├─ FailFlow  (+ CoachLines)
       ├─ WinFlow   (+ CoachLines)
       └─ ParkingHapticsDriver (+ HapticDebugHud)
```

## Signal paths

```
Car solid hit (only)  →  Bus.HazardHit  →  FailFlow  →  Lives  →  fail card + coach
                        ↘ ParkingHapticsDriver (curb / crash pulse)
Car speed/throttle    →  ParkingHapticsDriver (engine rumble Full; settle bump)
Bay + P               →  Points.AwardPark → Bus.ParkConfirmed → WinFlow → grade + coach → next stage
```

## Haptics + SFX (driving feel)

| Mode | Feel |
|------|------|
| **OFF** | No vibration (SFX still play) |
| **INFO** | Settle stop + curb + crash only |
| **FULL** | INFO + engine/rolling continuous |

| Event | Haptics | SFX |
|-------|---------|-----|
| **Settle** (coast/brake to halt) | Soft single pulse | Soft thud |
| **Curb** | Abrasive 2-hit burst | Scrapy grit |
| **Crash** | Abrasive 3-hit burst | Longer harsh impact |

Coast physics: rolling resistance + v² drag (`CarController`).  
Intensity 10–100% in title **Options**. Phone only for vibration (Editor = null backend).

## Do not

- Enable `ParkingSessionController` as a second brain (RunDirector disables it).
- Raise curb hazard from both car and curb.
- Award score via `ScoreManager` on the main path.
