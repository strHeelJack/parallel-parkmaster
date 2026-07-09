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
| Ortho size | **12.5** (half-height m) |

## Code

- `GameScale.cs` — helpers `ToWorld` / `ToMeters`
- Axles: `CarFrameLayout` uses `CompactAxleToEndSpan`
- Physics: `CarController` measures axle distance for L
- Guides: `ParkingGeometryGuides` on player
- Curb: `ParkingCurb` on main game spawn
