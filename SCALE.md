# ParkMaster world scale

**1 Unity world unit = 1 meter** (`GameScale.MetersPerUnit`).

## Compact reference (Slice 1)

| Measure | Meters |
|---------|--------|
| Length | 4.55 |
| Width | 1.78 |
| Wheelbase | 2.65 |
| Full lock (outer/inner) | 34° / 40° |
| Expected R at full lock | ≈ 2.65 / tan(34°) ≈ **3.9 m** |

Large vehicles (limo, semi) are **not** scale-authoritative yet.

## Lot

| Item | Meters |
|------|--------|
| Lane gap (player ↔ lead) | 0.35 |
| Bay extra length | +1.0 beyond car |
| Gap lead → bay | 0.9 |
| Curb clearance | 0.25 |
| Ortho size (baseline) | **12.5** (half-height m) |
| Auto-frame | **Always fit whole challenge** — limo/truck leads zoom out |
| Min / max ortho | **10** / **26** (max may stretch slightly for extreme leads) |
| Frame margin | **1.6 m** around playable |
| Bottom UI pad | **2.8 m** so bay sits above GAS/PARK chrome |

## Code

- `GameScale.cs` — helpers `ToWorld` / `ToMeters`, camera pad constants
- `ParkingCameraController.FramePlayable` — fit lead + player + bay + curb
- `MainGameLevelSetup.FrameChallengeCamera` — runs after bay spawn
- Axles: `CarFrameLayout` uses `CompactAxleToEndSpan`
- Physics: `CarController` measures axle distance for L
- Guides: `ParkingGeometryGuides` on player
- Curb: `ParkingCurb` on main game spawn

## Editor playtest

Game tab aspect → **9:16** or **720×1280** (not Unity Hub). See Desktop `ParkMania-CheatSheet.md`.
