# Computer Self-Trainer — Jack's Ongoing Notes

Personal cheat sheet for Unity, Expert Parkmaster, and desktop workflow.  
Add macro mappings as you lock them in on your trackball / keyboard.

---

## Unity: Scene tab vs Game tab

| Tab | What it is | You use it to… |
|-----|------------|----------------|
| **Scene** | Editor camera — pan/zoom the whole level while **not** playing | Place objects, inspect Hierarchy |
| **Game** | What the player sees | **Test driving** — always use this when Play (▶) is on |

Panning in **Scene** feels smooth but moves the **editor view**, not your car.  
No middle mouse needed: **Game tab + Play** is the real test.

---

## Expert Parkmaster — first-time Play flow

1. **ParkMaster → Play Main Game** (builds title + parking scene)
2. Click **Game** tab (not Scene)
3. Press **Play** ▶
4. Title logos → **START** → parking lot
5. **PICK VEHICLE** (title) or **ParkMaster → Dev → Vehicle Gallery** → click a car

### Driving (desktop + trackball)

| Action | Default binding | Change in Inspector |
|--------|-----------------|---------------------|
| Gas | **W**, scroll wheel up, trackball button 1 (left) | `GameSystems` → `Desktop Luxury Input` |
| Reverse | **S**, scroll wheel down | same |
| Brake | **Space**, trackball right-click, **or W while rolling reverse / S while rolling forward** (engine brake) | same |
| Steer (discrete) | **Double-tap A** / **Double-tap D** (or ←/→) | `GameSystems` → `Discrete Steering Input` |
| **Park (finish)** | **P** or green **PARK** button (when mostly in bay + stopped) | no auto-win |
| Touch pedals | GAS / REV / BRAKE buttons (left side) | always work in Game view |

### Lives / penalties

| Hit | Overlay | Effect |
|-----|---------|--------|
| **Curb** (or wall) | red **CURB** | instant −1 life, freeze, tap/auto → reset cars |
| **Lead / other car** | red **CRASH!** | same −1 life flow |
| 0 lives | **GAME OVER** | back to vehicle select |

Player-side `PlayerHazardSensor` detects hits (static curb/lead alone do not get collision messages). Console must log `[Parking] Fail #…` on each hit.

### Discrete wheel notches (road wheels)

| Meter | Notch | Steer | Art angles (full) | Input from straight |
|-------|-------|-------|-------------------|---------------------|
| `<LL>` | FULL LEFT | -1.0 | ~48° / 40° | **A,A** then **A,A** |
| `<L>` | HALF LEFT | -0.5 | ~24° / 20° | **A,A** |
| `<0>` | STRAIGHT | 0 | 0° | start |
| `<R>` | HALF RIGHT | +0.5 | ~24° / 20° | **D,D** |
| `<RR>` | FULL RIGHT | +1.0 | ~48° / 40° | **D,D** then **D,D** |

**Double-tap only** (two presses within 0.4s) = one notch. Holding A/D does nothing for notches.  
**Timing:** 1s per notch. Yellow HUD meter + `ART degrees FL/FR` must match.

When FULL LEFT and settled (`AT NOTCH`), FL/FR should read near **-40° / -48°**, not a few degrees.

**Inspector path:** Hierarchy → `GameSystems` → `Desktop Luxury Input` → expand key fields.

### Switch player car (no gallery)

**ParkMaster → Player Vehicle →** pick one of the first four:

- Purple Corolla (Interceptor)
- Yellow Enforcer
- Red Pursuit
- Cyan Roadster

Trucks and limo = **obstacles only** (click in gallery for hint).

### Save cars as prefabs

**ParkMaster → Dev → Bake Vehicle Prefabs**  
→ `Assets/Prefabs/Vehicles/*.prefab` (one file per vehicle id)

---

## Clickable car gallery

In **Vehicle Gallery** scene (`Phase1_ParkingLot`):

- **Click** a car in the **Game** view (needs Play on).
- First **4** cars = player models (highlight yellow when selected).
- **Trucks / limo** = obstacle — console says “park behind this.”

---

## Suggested keyboard macros (fill in your tool)

Use your macro keys for repeat workflows. Example layout:

| Macro | Steps to record | Purpose |
|-------|-----------------|--------|
| **PM-PLAY** | Focus Unity → Game tab → Play | One-key test |
| **PM-BUILD** | ParkMaster → Play Main Game | Rebuild scenes |
| **PM-GAS** | Hold W (or map to trackball btn 1) | Driving test |
| **PM-BRAKE** | Space | Emergency stop test |
| **PM-GALLERY** | ParkMaster → Dev → Build Vehicle Gallery → Play | Pick car fast |

### Elecom Huge Trackball (red) — Jack's device

No middle-mouse button on this model. Use **ELECOM Mouse Assistant** (official driver) to remap side buttons to keys Unity already reads.

| Physical control | ParkMaster default | ELECOM remap idea |
|------------------|-------------------|-------------------|
| Ball spin (mapped as wheel) | Scroll up = gas blip, down = reverse blip | Keep as wheel in driver |
| Left click (button 1) | Gas (hold) — `trackballGasButton` = Mouse0 | Usually no remap needed |
| Right click (button 2) | Brake (hold) — `trackballBrakeButton` = Mouse1 | Usually no remap needed |
| Side button 1 | — | Remap to **A** (steer left) |
| Side button 2 | — | Remap to **D** (steer right) |
| Fn / macro keys | Unity workflow | **PM-PLAY**, **PM-BUILD** (see macro table) |

**Continuous gas/reverse:** hold **W** / **S** on keyboard, or hold left-click for gas. Wheel gives short pulses per notch.

**Inspector:** Hierarchy → `GameSystems` → `Desktop Luxury Input` — change `Trackball Gas Button` / `Trackball Brake Button` if ELECOM uses different virtual keys.

### Trackball-specific ideas (any device)

- **Wheel up/down** → already mapped to gas / reverse (short blips per notch; hold **W**/**S** for continuous)
- **Button 1 (left)** → gas (hold)
- **Button 2 (right)** → brake (hold)
- **Button 3 / 4** → map to **A** / **D** steer if your driver supports button→key remap
- **Macro key F13–F24** → Unity menu items via AutoHotkey / keyboard software:

```text
; Example AutoHotkey idea (install from autohotkey.com if you use AHK):
; F13:: Send, ^+p   ; if you bind ParkMaster Play to a shortcut later
```

Record your **actual** button IDs in the table below as you discover them:

| Physical control | Maps to | Notes |
|------------------|---------|-------|
| Elecom Huge — wheel up | Gas blip | `DesktopLuxuryInput` scroll |
| Elecom Huge — wheel down | Reverse blip | |
| Elecom Huge — left click | Gas (hold) | `trackballGasButton` = Mouse0 |
| Elecom Huge — right click | Brake (hold) | `trackballBrakeButton` = Mouse1 |
| Elecom Huge — side btn 1 | **A** (via ELECOM remap) | steer left |
| Elecom Huge — side btn 2 | **D** (via ELECOM remap) | steer right |
| Macro key 1 | PM-PLAY | Game tab + Play |
| Macro key 2 | PM-BUILD | ParkMaster → Play Main Game |

---

## ParkMaster menu map

| Menu item | What it does |
|-----------|--------------|
| **Play Main Game** | Build title + main game, register build order |
| **Build Title Screen** | Title, logos, Start, Options, testimonials |
| **Build Main Game Scene** | Parking challenge only |
| **Player Vehicle →** | Set saved car (4 choices) |
| **Dev → Vehicle Gallery** | Clickable car row + physics test |
| **Dev → Bake Vehicle Prefabs** | Save each car as `.prefab` |

---

## If fixes were applied but nothing changed

Unity may still be using a **stale compile** from before the script fix.

1. **Close Unity completely** (File → Exit — not just stop Play)
2. Reopen the project from Unity Hub
3. Wait until the **bottom-right spinner** finishes (can take 30–60 seconds)
4. **Console** must show **0 red errors** before Play
5. Menu: **ParkMaster → Force Rebuild All Scenes**
6. **Game** tab → Play → click inside Game view → hold **W**

When Play works, a small **HUD at top-left** shows `W:true S:false … speed:0.00` — if `W:true` but speed stays 0, tell Grok.

## When Play says "All compiler errors must be fixed"

Unity **will not run any scripts** until the Console is clean — WASD, trackball, everything stays dead.

1. Open **Console** (Window → General → Console)
2. Double-click the red **CS####** line — fix that script, save, wait for compile spinner
3. Common fix in this project: `CompassSquareSprites.cs` duplicate variable names (already patched)
4. When Console shows **0 errors**, press Play again on the **Game** tab

**ParkMaster → Play Main Game** rebuilds scenes if yours are stale.

## When the car still won't move

1. **Game** tab active? Play ▶ on? (Scene tab Play only shows the compiler banner — use Game)
2. Console red errors? (see section above)
3. Hierarchy → `PlayerCar` has **Rigidbody 2D** (Dynamic)?
4. `GameSystems` → `Car Input Aggregator` → **Car** field wired to `PlayerCar`?
5. Click **Game** view once so it has keyboard focus (not Scene, not Inspector)
6. Top-left HUD: `W:true … thr:1.0 speed:0.00` means input works but physics stuck — tell Grok
7. Top-left HUD: `W:false` while holding W → Game view has no keyboard focus (click the Game panel)

### 2026-07-08 drive fix (already in scripts)

- Touch pedals no longer write `0` every frame (was killing WASD)
- Aggregator **Max-merges** devices so idle sources cannot clobber active ones
- Player spawn forces **Dynamic** Rigidbody2D + WakeUp
- HUD shows `thr:` (aggregator throttle) as well as raw key flags

After Unity recompiles (bottom-right spinner done):

1. **ParkMaster → Play Main Game**
2. **Game** tab → Play → Title **START** → pick car if asked
3. Click inside Game view → hold **W**
4. Expect HUD `W:true thr:1.0 speed` rising above `0`

### 2026-07-18 feel + win juice

- `CarController` **Feel**: softer launch, longer coast, crawl assist, `yawFeel` scales effective lock (ICR stays consistent)
- Successful park → **PARKED!** overlay with `+score` punch (tap or ~2s)
- HUD tracks session total; parking zone locks until reset (no re-score spam)

After recompile: **ParkMaster → Play Main Game** → Game tab → park slowly in the green bay → expect green **PARKED!** banner.

### 2026-07-18 P-to-Park finish (hardened)

- Drive the **nose into the green box**, slow down, press **P** or green **PARK**
- Ready if car **center** is in/near bay (with padding) **or** ~12%+ overlap, and speed ≲ 1.15
- Console success: `[Park] CONFIRMED …` then `[Parking] Win park …` / `[Banner] Show Win`
- Denied: `[Park] P pressed — not ready: …` (read the reason)
- Bay collider is **unscaled world meters**; art is on child `BayVisual`
- Win notifies session **directly** (not only via score event)
- After code change: **ParkMaster → Play Main Game** so the bay is rebuilt

### 2026-07-18 result banners (win / curb / crash)

- Shared class: `ResultMessageBanner` (+ `UiOverlayFont` — OS font if LegacyRuntime is null)
- **CURB / CRASH / GAME OVER / PARKED!** must show text on the card (not an empty dark box)
- Win holds **~3s** (or tap after min hold) **before** cars reset — no instant next-life blip
- Console: `[Banner] Show …` and `[Parking] Win park … showing PARKED!`
- Rebuild: **ParkMaster → Play Main Game** if overlays are missing from an old scene

### 2026-07-18 camera — always fit whole challenge

- After spawn, camera **auto-frames** lead + player start + green bay + curb
- **Limo / truck leads** zoom out so the bay is **not** cut off at the bottom
- Bottom margin reserved for GAS/REV/BRAKE + PARK UI
- Console: `[Camera] FramePlayable ortho=…`
- **Game tab** aspect: set **9:16 Portrait** or **720×1280** (dropdown on Game view — *not* Unity Hub)

If bay still clips: confirm Game aspect is portrait, then check Console for ortho value (limo/semi should be **> 12.5**).

---

## Related docs

- `SOURCES.md` — vehicle physics blogs
- `MEMORY.md` — project identity
- `Desktop\gamification expert prompt\` — design threads

---

*Last updated: 2026-07-18 — feel tune + ParkSuccessOverlay.*