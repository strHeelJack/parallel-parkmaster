# Curb class object

## Type

`ExpertParkmaster.Core.Curb` — **the only** gameplay curb. Owns size, placement, paint, collision, fail.

| Concern | Owned by `Curb` |
|--------|------------------|
| Graphics | `WorldShape2D.SetSolidColor` (paint = size) |
| Size | thickness / length / clearance (meters) |
| Location | **`PlaceBesideLead(lead)`** (preferred) or `PlaceAlongLane` |
| Collision | Static `BoxCollider2D` via `WorldShape2D` (only after place; no FreezeAll RB) |
| Fail rules | `ParkingHazard("curb")` + `PlayerHit` + session |
| Face cue | cyan `CurbFaceLine` at hit edge |

## Placement rule (preferred)

```
lead Collider2D / sprite bounds
  rightEdge = bounds.max.x     ← right side of parked car
  + clearance (CurbClearanceM)
  = FACE (first contact)
  + thickness/2
  = strip center
```

**Not** lot centerline (0). **Not** background paint. Strip length ~ lead+bay (~12 m), not full ortho height.

## Spawn

```csharp
Curb.SpawnBesideLead(carsRoot, leadVehicle); // MainGameLevelSetup
// numeric fallback:
Curb.SpawnForLeadLane(parent, leadOrigin, leadHalfWidth);
```

Destroys prior gameplay curbs first (disabled immediately). Parent must be **unscaled** (carsRoot).

## Related

- `WorldShape2D` — shared size/visual/collider primitive  
- `ParkingHazard` — label for sensor / overlay (`curb` → CURB)  
- `PlayerHazardSensor` — accepts `Curb` as gameplay hazard only  
- Background paint hazards disabled on main game  

## Rebuild

After code change: **ParkMaster → Play Main Game**.
