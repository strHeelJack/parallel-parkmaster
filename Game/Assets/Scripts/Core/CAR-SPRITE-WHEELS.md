# Car sprite + wheels

## Classes

| Class | Role |
|-------|------|
| `CarSpriteProfile` | Body size + wheel layout for a `CarPixelArchetype` |
| `CarWheelLayout` | Count, diameter, tread size, local centers (by sprite type) |
| `CarWheel` | One tire MonoBehaviour (position, scale, steer) |
| `CarWheelSet` | Builds all wheels for a car; all cars inherit this |
| `CarVehicle` | Body sprite + collider + requires `CarWheelSet` |
| `CarWheelVisualizer` | Thin facade for old call sites → `CarWheelSet` |

## Rules

- Every car has wheels via `CarWheelSet` (not optional art).
- Wheel **count / size / positions** come from sprite type (`CarPixelArchetype`), not freehand.
- Top-down treads = rounded rects; size ≈ 28% of body width (tunable in `GameScale.TireDiameterVsBodyWidth`).

## Rebuild

After code change: **ParkMaster → Play Main Game**.
