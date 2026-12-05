# ParallelParkmaster’s ParkMania — Terms & Camera Cheat Sheet

**Project folder:** `Desktop\Projects\ExpertParkmaster\`  
**Unity project:** `...\ExpertParkmaster\Game\` (open this in Unity Hub)  
**Engine:** Unity **6000.5.2f1** (Unity 6)

Last updated: 2026-07-18

---

## 1. What things are called

| Term | What it means |
|------|----------------|
| **ParkMania / Expert Parkmaster** | The game (folder name may say ExpertParkmaster). |
| **Player car** | The car **you drive** (Corolla / Civic / Camry / Accord class). |
| **Lead car / obstacle car / “car you park behind”** | The parked car in the lane. Limo, truck/semi, or another sedan. **Not** what you drive. |
| **Bay / green bay / parking zone** | The target stall **behind** the lead car. Press **P** (or **PARK**) when ready. |
| **Curb** | The raised strip beside the lane. Hit it → should be a **CURB** fail (−1 life). |
| **Crash** | Hitting the **lead/other car** (or non-curb hazard) → **CRASH!** fail (−1 life). |
| **P-to-Park** | You must **confirm** the park (key **P** or green **PARK** button). No auto-win on overlap. |
| **Lives** | Failures cost 1 life; hit 0 → game over → pick car again. |
| **Session** | One run: lives + score total until game over or you quit. |
| **Fixed Lot camera** | Camera stays put; **you** move. Prefer this for learning the full challenge. |
| **Fit whole challenge** | **Always** zoom/frame so lead + player start + bay + curb work area fit **on screen** (see §3). |
| **Ortho / orthographic size** | How “zoomed” the 2D camera is (half-height of view in **meters**). Bigger = more lot visible. |
| **1 unit = 1 meter** | World scale law (`GameScale`). Compact sedan is the size reference. |
| **Portrait** | Phone-tall screen (**vertical**), design base **9:16** (e.g. 720×1280). |
| **Game tab** | What the player sees. **Always test here** (not the Scene tab). |
| **Scene tab** | Editor map view — pan/zoom here does **not** move your car. |
| **ParkMaster menu** | Unity top menu: rebuild/play tools (e.g. **Play Main Game**). |
| **ICR / bicycle model** | How the car steers (rear-axle pivot, real-ish turn radius). |
| **Notches / discrete steer** | Wheel angles in steps: double-tap **A** / **D** (full / half / straight). |
| **Slice 1** | First shippable loop: reverse parallel park, curb fail, bay win, score. |
| **Juice** | Feedback polish (PARKED! banner, fireworks, crash overlay). |
| **Forge Flugelmeister** | Instructor / narrator character. |

### Vehicles (quick)

| Role | Examples |
|------|----------|
| **You drive** | Interceptor purple, Enforcer yellow, Pursuit red, Roadster cyan (sedan-class). |
| **You park behind** | Other sedans, **limo**, **truck/semi** (obstacles). |
| **Not player cars** | Trucks/limos are props for now — gallery may say so. |

---

## 2. Controls (desktop)

| Action | Input |
|--------|--------|
| Gas | **W**, scroll up, or hold left-click (trackball) |
| Reverse | **S**, scroll down |
| Brake | **Space**, right-click, or opposite throttle (W while reversing / S while rolling forward) |
| Steer | **Double-tap A** / **Double-tap D** (or ←/→) — notches, not hold |
| Confirm park | **P** or green **PARK** (when mostly in bay + stopped) |
| Touch | On-screen **GAS / REV / BRAKE** (left); **PARK** (right) |

**Test path:** `ParkMaster → Play Main Game` → **Game** tab → Play → START → click inside Game view → drive.

---

## 3. Camera rule (locked preference) — **implemented 2026-07-18**

**Always fit the whole challenge** (`ParkingCameraController.FramePlayable`).

- When the **lead** is a **limo or truck**, the camera **zooms out** and re-centers so you can see:
  - lead car  
  - your start position  
  - **entire green bay**  
  - curb working area  
- Bottom of the **playable** area sits **above** the bottom of the Game view (pad for on-screen pedals).
- Stay **Fixed Lot** (framed once per level when the stage loads).
- Console line when it works: `[Camera] FramePlayable ortho=…` (big leads → ortho **above** 12.5).

---

## 4. Portrait aspect ratio — where to set it

**Unity Hub does not set game aspect ratio.**  
Hub only picks the **project** and **Editor version**. Aspect is set in the **Unity Editor → Game view**.

### A) Set portrait in the Game view (do this for playtests)

1. Open the project from Hub: **ExpertParkmaster\Game** with **6000.5.2f1**.
2. Click the **Game** tab (next to Scene).
3. Find the **aspect** dropdown at the top of the Game view  
   (often says **Free Aspect**).
4. Click it → choose a **tall phone** ratio, e.g.:
   - **9:16 Portrait**, or  
   - **720×1280**, or  
   - **1080×1920**
5. If you don’t see one:
   - Aspect dropdown → **+** / **Add…** (wording varies by Unity version)
   - Type: **Fixed Resolution** or **Aspect Ratio**
   - **Width 9 / Height 16**, or **720 × 1280**
   - Name it `Phone Portrait` → OK → select it.
6. Press **Play**. The black bars / tall frame mean you’re seeing phone-like framing.

**Tip:** Leave the Game view on **Phone Portrait** while testing limo/truck leads so framing bugs show up immediately.

### B) Optional: force resolution when building to phone later

- **File → Build Settings → Player Settings → Resolution and Presentation**
- Default orientation: **Portrait**
- (Desktop builds can still be free aspect; mobile should stay portrait.)

### C) What Unity Hub *is* for

| Hub | Editor |
|-----|--------|
| Install Unity **6000.5.2f1** | **Game** tab aspect (9:16) |
| **Add** / open `...\ExpertParkmaster\Game` | Play, Console, ParkMaster menu |
| Pick which Editor version opens the project | Camera, physics, UI |

---

## 5. Fail vs win (what should happen)

| Event | Expected |
|-------|----------|
| Hit **curb** | **CURB** banner, **−1 life**, freeze, then reset |
| Hit **lead / other car** | **CRASH!** banner, **−1 life**, freeze, then reset |
| In bay + stopped + **P** / **PARK** | **PARKED!** + score, then next attempt |
| 0 lives | Game over → vehicle select |

If you **feel** a bump but **no** banner/life change → penalty path is broken (wiring), not “missing feature.”

---

## 6. Key folders & docs

| Path | Purpose |
|------|---------|
| `Desktop\Projects\ExpertParkmaster\Game\` | Unity project root |
| `MEMORY.md` | Durable project facts |
| `PROJECT.md` | Phase / next actions |
| `COMPUTER-SELF-TRAINER.md` | Play flow, controls, troubleshooting |
| `SCALE.md` | Meters, bay, ortho notes |
| `Desktop\ParkMania-CheatSheet.md` | **This file** |

---

## 7. One-line session opener (for Cursor / Grok)

> Continue **ParkMania**. Portrait 9:16. **Always fit the whole challenge** (lead + bay + player start on-screen; limo/truck must not clip). Player drives sedans; limo/truck are **lead** cars. Curb = CURB fail; lead hit = CRASH fail; **P** confirms park. Test on **Game** tab after **ParkMaster → Play Main Game**.

---

## 8. Quick “am I saying this right?” map

| If you say… | We mean… |
|-------------|----------|
| “The parking car is a limo” | **Lead/obstacle** is a limo |
| “Bottom is cut off” | Bay/lot **below** the camera / under UI |
| “Phone vertical” | **Portrait** Game aspect 9:16 |
| “Fit the whole stage” | One frame shows **entire** challenge |
| “Other car” | Lead car you shouldn’t hit |

---

*Keep this on the Desktop. Update the date when terms change.*
