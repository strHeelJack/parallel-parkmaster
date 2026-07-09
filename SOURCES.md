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

### Kinematic bicycle model (what we use for turn rate)

Expert formula (automated-driving / robotics notes, e.g. [Thomas Fermi bicycle model](https://thomasfermi.github.io/Algorithms-for-Automated-Driving/Control/BicycleModel.html), [Yan Ding summary](https://dingyan89.medium.com/simple-understanding-of-kinematic-bicycle-model-81cac6420357)):

\[
R = \frac{L}{\tan\delta},\qquad \omega = \dot\theta = \frac{v\tan\delta}{L}
\]

| Symbol | Meaning | ParkMaster |
|--------|---------|------------|
| \(L\) | Wheelbase | `CarWheelAxleLayout.Wheelbase` (min ~0.85) |
| \(\delta\) | Front steer (equivalent Ackermann) | Discrete notch × full lock degrees |
| \(v\) | Longitudinal speed | W/S integrator along body |
| \(\omega\) | Yaw rate | `Rigidbody2D.angularVelocity` |
| \(R\) | Turn radius about rear axle | HUD `R:` + magenta gizmo ICR |

**Real passenger averages** ([gamedev.SE](https://gamedev.stackexchange.com/questions/50022/typical-maximum-steering-angle-of-a-real-car), eng-tips sedan data):

- Road-wheel full lock ≈ **32–40°** (outer ~34°, inner ~40° Ackermann)
- Curb turning circle ≈ **10–11 m** diameter for a typical sedan
- Half lock ≈ half curvature in this angle range (tan nearly linear 0–40°)

**Code path (front-wheel roll):**

1. W/S integrate **front tire roll speed** \(v_f\) along `WheelDriveDirection` (steered heading).
2. \(v_{rear} = v_f\cos\delta\), \(\omega = -v_f\sin\delta / L\) (Unity 2D sign).
3. \(v_{com} = v_{rear}\cdot\hat{f} + \omega\times r\) with rear pure-roll; front axle velocity tracks wheel heading.

Half / full discrete notches scale \(\delta\) (34°/40° full lock ≈ average sedan).

**Do not** re-apply body-lateral kill *after* that reconstruction — it zeros the arc.

### iforce2d tips → our code

1. **Drive along body forward** — W/S along `transform.up` (not along front-tire diagonal).
2. **Bicycle pivot about rear axle** — formula above; rear pure-rolls.
3. **Rolling drag** — `linearDrag` / coast decel.
4. **Surface zones** — planned.

### Why it felt like sliding (2026-07-08)

Thrust was aimed along **front tire heading** + grip perpendicular to that heading. That translates the whole car on a diagonal (skid), instead of **pivoting** about the rear axle. Experts (iforce2d, bicycle model) keep thrust on the body axis and encode turn as yaw about the rear.

### Load transfer → planted rear tire (2026-07-08)

Real chassis (vehicle dynamics lectures / RC weight-transfer notes):

- **Lateral load transfer** ≈ \(m \cdot a_y \cdot h_{cg} / \text{track}\) — outer tires gain normal load in a forward corner.
- **Longitudinal transfer** ≈ \(m \cdot a_x \cdot h_{cg} / \text{wheelbase}\) — accel loads the rear; braking loads the front.
- At **parking speeds** \(a_y\) is small, but **reverse + lock** still *feels* hinged on the **inside rear** of the turn (car “hangs” on that tire while the nose swings). Jack’s note: left reverse → weight on **inner** (left) rear.

**Code (`CarController`):**

1. Compute **plant point** on the rear axle (lerp RL↔RR), not always mid-axle.  
2. **Reverse + lock** → plant **inside** rear (`reverseInsidePlant`).  
3. **Forward + lock** → mild **outside** plant at speed (`forwardOutsidePlant`).  
4. **Drive force at plant** (`AddForceAtPosition`) — multi-tire / rear-drive blog idea.  
5. Bicycle kinematics about that plant: \(v_{com} = v_{plant} + \omega \times r\).

Cyan gizmo (select PlayerCar in Scene while playing) = current plant.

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