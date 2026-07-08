# Expert Parkmaster — Design & Physics Sources

Curated references from Eve/Grok planning threads and classic game-engine blogs.  
Use this when tuning car feel, camera, or monetization.

**Local thread exports:** `Desktop\ExpertParkMaster\gamification expert prompt\source\threads\`

---

## Vehicle physics (top-down 2D)

| Source | URL | ParkMaster use |
|--------|-----|----------------|
| **iforce2d — Top-down car physics** | https://www.iforce2d.net/b2dtut/top-down-car | Lateral velocity kill + capped skid; per-surface friction; drive/brake in `FixedUpdate` |
| **Wassimulator — Programming Vehicles in Games** | https://wassimulator.com/blog/programming/programming_vehicles_in_games.html | Feel-first design; engine/tire/chassis loop; don't over-sim for a trainer |
| **MoonBench — 2D Top-Down Vehicle Physics** | http://www.moonbench.xyz/projects/2d-top-down-car-godot-prototype/ | Per-wheel drive/brake/skid; trucks/trailers later ([GitHub](https://github.com/moonbench/2d-vehicles-godot-3)) |
| **Unity — Top-down 2D car physics** | https://discussions.unity.com/t/top-down-2d-car-physics/102182 | Unity `Rigidbody2D` gotchas |
| **Pretty Fly Games — 2D Top-Down Car Controller** | YouTube/Patreon (cited in thread 03) | Arcade grip/drift tuning for mobile |

### iforce2d tips → our code

1. **Kill lateral slip** — project velocity onto car's right axis; apply capped impulse (`maxLateralImpulse`).
2. **Rolling drag** — forward drag when throttle released (`CarController.linearDrag`).
3. **Steer only when moving** — `steerSpeedThreshold` (already in `CarController`).
4. **Surface zones** — `ParkingHazard` / background kinds set friction modifier (planned).

### Wassimulator tips → our design

- Parallel parking = **training experience**, not iRacing sim.
- Ackermann + bicycle yaw (`CarSteeringGeometry`) = deliberate bend of reality.
- Juice (shake, SFX, instructor) sells realism more than extra torque math.

---

## Engine & platform (picked Unity 6)

| Source | URL |
|--------|-----|
| dev.to — Godot vs Unity 2026 | https://dev.to/linou518/godot-vs-unity-in-2026-which-engine-should-indie-developers-choose-50g4 |
| Unity blog — IAP / monetization | https://unity.com/blog/iap-to-hybrid-monetization |
| gamedeveloper.com — indie economics | https://www.gamedeveloper.com/game-platforms/what-can-we-learn-from-the-1-600-highest-earning-indie-developers-on-steam- |
| 8ration — mobile engines 2026 | https://www.8ration.com/blogs/best-game-engines-for-mobile/ |

---

## Parking & competitor references

| Source | URL |
|--------|-----|
| Spacer — parking games that help real parking | https://www.spacer.com/blog/what-are-some-parking-video-games-that-can-help-with-the-real-thing |
| itch.io — parallel parking sim | https://jedaytb.itch.io/pps-paralell-parking-simulator |
| Reddit — parallel parking games | https://www.reddit.com/r/simracing/comments/1fqi7f0/yall_got_any_games_for_parallel_parking/ |

---

## Ackermann steering (real-world limits)

Jack's lock-angle notes (30–45° passenger, inside sharper than outside) are implemented in:

- `CarSteeringSpec.cs` — per-archetype lock limits
- `CarSteeringGeometry.cs` — Ackermann cot relation
- `CarWheelVisualizer.cs` — per-wheel pivot display

---

## Implementation priority (from sources)

1. Lateral grip / capped skid (`CarController`)
2. Zone friction (asphalt vs rally dirt)
3. Smooth camera follow when zoomed in (`ParkingCameraController.FollowPlayer`)
4. Per-wheel forces (MoonBench) when semi/trailer ships

---

*Last updated: 2026-07-05*