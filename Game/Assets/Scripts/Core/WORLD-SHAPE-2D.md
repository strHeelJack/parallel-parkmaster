# WorldShape2D — one class for size, art edges, collision

## Why

Curb, lead props, green bay, walls, cones all need the same three things:

1. **Authoritative size** (meters, 1u = 1m)
2. **Visual** (sprite / edges you see)
3. **Collision / contact** (what ends a life or scores a park)

Previously these were assembled ad‑hoc (`BoxCollider2D` + `SpriteRenderer` + optional `Rigidbody2D` + `ParkingHazard`). That drifted (thin curb, fat lead) and caused “I hit the curb but no penalty.”

## Class

`ExpertParkmaster.Core.WorldShape2D`

| Concern | How |
|--------|-----|
| Dimensions | `WorldSize` / `Configure(sizeMeters, …)` |
| Bounds | `WorldBounds` (matches collider) |
| Visual | `SetSprite` / `SetSolidColor` (sliced size or child scale) |
| Collision | `BoxCollider2D` size = world meters, root scale **1** |
| Physics body | `ColliderOnly` / `Kinematic` / `Dynamic` |
| Events | `ContactEntered` / `ContactExited` |
| Hazard reuse | `hazard: "curb"` / `"crash"` → attaches `ParkingHazard` |

## Reuse examples

```csharp
// Curb (already via ParkingCurb.Spawn)
WorldShape2D.Create("Curb", parent, pos, new Vector2(0.35f, 22f))
    .Configure(..., hazard: "curb");
shape.SetSolidColor(curbColor);

// Future: cone / wall / dumpster
var cone = WorldShape2D.Create("Cone", parent, pos, new Vector2(0.4f, 0.4f),
    contact: WorldShape2D.ContactMode.Solid,
    bodyKind: WorldShape2D.BodyMode.Kinematic);
cone.Configure(cone.WorldSize, hazard: "crash");
cone.SetSprite(coneSprite);

// Future: parking bay (trigger)
var bay = WorldShape2D.Create("Bay", parent, bayCenter, baySize,
    contact: WorldShape2D.ContactMode.Trigger,
    bodyKind: WorldShape2D.BodyMode.Kinematic);
```

## Cars

`CarVehicle` still owns archetype art + wheel layout. It can later call into the same **size → collider** idea (`SyncColliderToWorldSize` pattern) without becoming a curb.

## Rule of thumb

> **One object, one `WorldShape2D`, one size in meters.**  
> Visual and hitbox both derive from that size — never scale the root to “fix” the art.
