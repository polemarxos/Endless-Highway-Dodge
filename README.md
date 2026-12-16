# Endless Highway Dodge

*Swipe. Dodge. Don't run dry.*

A small Android endless driving game in Unity 6. You drive down a 3-lane highway, swipe to change lanes around the traffic, and pick up fuel cans before the tank runs out. The speed keeps going up.

## Game (0.7.0)
- **Swipe left/right** to change lanes. Traffic comes in rows, and there is always a lane you can reach.
- **Fuel**: the tank drains as you drive (faster at high speed). Red fuel cans refill it. Run dry and you coast to a stop.
- **Coins** in lines on the road, **near-miss bonus** for passing a car at the last moment, with combos.
- **Power-ups**: Shield (survive one crash), Magnet (pulls coins in), Nitro (speed boost that smashes cars and uses no fuel).
- **Garage**: 6 upgrades (Fuel Tank, Handling, Shield, Magnet, Nitro, Fuel Finder), 5 cars with perks (Rookie, Cabbie +25% coins, Hauler survives one crash, Viper quicker and double near-miss coins, Volt 30% less fuel) and 10 paints.
- **Missions**: 3 at a time, each finished one is replaced by a harder one. **Daily reward** with a 7-day streak.
- **Day/night cycle** (headlights, street lamps) and **rain** (slippery, springy lane changes).
- **Places**: countryside, city, coast, desert and a snowy pass (2.4 km each), joined by tunnels; bridges over water.
- **Traffic**: cars, vans, trucks, tankers, buses, motorbikes, tractors, SUVs, pickups, police and ambulances. Some change lanes (indicators first) or brake (brake lights). Every move is checked so a lane always stays open.
- **Road events**: roadworks closing a lane (cones and a barrier), emergency vehicles from behind (make way for coins). Horn button makes the car ahead move over.
- **Damage**: surviving a hit dents the body, cracks the windscreen (driver's view) and adds smoke.
- **Cars**: 9, each with perks, stat bars and a 40-second test drive. Looks: paint, rims (4 styles, 4 colours), spoilers, liveries, underglow, plate text.
- **Awards**: 38 medals with coin rewards.
- **Ghost race**: best runs are posted to the Agora server (MQTT, retained `bg/highway/ghost/<id>`); race any ghost or a friend's by code, on the same road seed.
- **More road events** (one at a time, `GameManager.Events2.cs`): speed-camera gantries watching 1–2 lanes start a police chase (escape: 25 s, a tunnel or dropping them in traffic; 3 s on your bumper = busted, 30% fine); forks (left = risky x2 coins, right = safe); pit stops (right lane = full tank + repair).
- **Extreme weather**: fog, sandstorm (desert), black ice patches (snow, the car slides), thunderstorms with lightning (night).
- **Daily challenge** (seed, car and rule from the date), **leaderboards** on the Agora server (retained `bg/highway/lb/<id>`: today / week / all time), **road trip map** (stops by total km, coins and exclusive paints), **car mastery** (levels by metres driven per car).
- **Controls**: swipe, tap halves or tilt; left-handed HUD; vibration pulses. **Crashes**: debris, sparks, slow-motion crash camera.
- **Six lanes** (0.6): lanes 0–2 oncoming (left, `World.Oncoming`), 3–5 your way; `World.LaneX(l) = (l − 2.5)·3.2`, `LaneOf(x)`. Traffic rows are spawned per side (`SpawnRow(side)`, own freeMask/lastRow/timer), so each side always keeps a way through; oncoming cars at −15 m/s; both sides use the same row settings. Oncoming side: coins ×2, head-on near miss ×2 more. Biome every 25 pieces (1 km).
- **Rival racer** (`GameManager.Events3.cs`): purple supercar from behind, rubber-banded, brakes behind traffic, never rams you; ahead of him at the finish banner (1.2 km) = +200. **Toll plaza**: 6 booths, your side 1–2 open, oncoming 1 open; islands and lowered arms are solid statics (`Car.solid`); traffic in closed lanes merges or queues; +25 through.
- **Tutorial** (`GameManager.Tutorial.cs`): 5 steps, light traffic, no events, crashes forgiven in steps 1–3; skip / replay in Settings.
- **Daily challenge** (0.7, `Core.cs` Daily + `GameManager.Daily.cs`): 10 rules (day % 10), each with a goal (distance / coins / near misses / rivals / escapes) that completes the daily when reached in one run (`daily_done`); distance is still the leaderboard score. Leader's ghost on `bg/highway/dghost/<id>` (tagged with the day) is raced in the daily. Yesterday's top 10 (from lb `dk/ds` or `pk/ps`) get 500/400/300/150 once (`daily_rew_key`).
- **View distance**: SpawnZ 240 m, 12 road pieces (~400 m ahead), clear fog 140–330 m.
- **Tuning** (`Progress.cs` Tuning, per car `tune_<car>_<part>`): Engine (+5% nitro boost, +12% pick-up), Tyres (+5% steering, grip on ice/rain), Fuel System (-5% fuel) per level, 5 levels.
- **Season pass** (`Season`): monthly (UTC), 30 tiers x 250 XP; XP = 100/km, 50/mission, 100/daily; coins every tier, a tuning voucher every 5th, 3000 + voucher at 30.
- **Cloud save** (`Prefs.cs` + `GameManager.UI4.cs`): every save key goes through `Prefs`, which remembers the key names; the whole save is posted retained on `bg/highway/save/<10-char private code>` a few seconds after it changes. Restore = subscribe to another code, show coins/best/km, replace.
- **Friends** (`Friends`): 6-char driver codes in `friends`; star toggle in Ranks, friends-only filter, friends first in Ghosts.
- **Two cameras**: chase camera or driver's view (dashboard, steering wheel).
- **Graphics**: physically based shading (glossy paint, glass, chrome), real-time shadows and reflections, gradient sky with sun, stars and distant hills, textured and wet asphalt, bloom + tone mapping. A Low setting turns the expensive parts off.
- **Sound**: live engine synthesis (RPM through a 6-speed gearbox, combustion pulses through resonant filters), tyre/wind/rain loops and layered effects.
- Everything is procedural: meshes, textures, icons and sound are made in code. The only assets are the app icon and two fonts (Russo One, Rajdhani; SIL Open Font License).

## Controls
| Touch | Keyboard (editor) |
|---|---|
| Swipe left / right: change lane | ← / → or A / D |
| Eye button: chase / driver camera | |
| II or Back: pause | Esc |

## Build the APK on GitHub (no Unity install needed)
1. Repository secrets (Settings → Secrets and variables → Actions):
   - `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`: your Unity Personal licence and login
   - `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`: the permanent signing key. Without them the build uses a temporary debug key.
2. Push to `main`, or open **Actions → Build Android APK → Run workflow**.
3. Each build is published as a GitHub Release (`HighwayDodge.apk`) and updates `hub/feed.json` for Agora.

## Open it in Unity
- Unity **6000.0.73f1** (Unity 6 LTS) or newer. Press **Play** in any scene: the game starts itself.
- **Highway Dodge → Configure Project** creates the scene and applies the Android settings (portrait, IL2CPP, ARM64, icon).

## Project layout
```
Assets/Highway/Scripts/
  GameManager.cs     run flow: driving, traffic rows, pickups, power-ups, near misses, fuel, crashes, day/night, rain
  GameManager.UI.cs  shared UI kit, missions, settings, HUD, pause, results
  GameManager.UI2.cs title, garage (cars, looks), ghost race, awards, HUD extras
  GameManager.Traffic.cs  smart traffic, roadworks, emergency vehicles, horn, damage
  GameManager.Ghost.cs    ghost recording, racing and the Agora server
  GameManager.Events2.cs  event scheduler: speed cameras + police chase, forks, pit stops, weather
  GameManager.Online.cs   leaderboards, daily challenge, end-of-run progression
  GameManager.Crash.cs    debris and sparks
  GameManager.UI3.cs      ranks, road trip map, event HUD
  GameManager.UI4.cs      season, friends, cloud save, tuning tab
  Progress.cs        tuning, vouchers, season, friends, cloud code
  Prefs.cs           PlayerPrefs wrapper with key tracking, export/import
  EventArt.cs        gantries, fuel station, signs, black ice, centre line
  Haptics.cs         short vibrations
  Achievements.cs    the awards
  Mqtt.cs            tiny MQTT client for the Agora server
  World.cs           the endless road: biomes, tunnels, bridges, scenery, street lamps
  CarArt.cs          player cars and traffic models
  Missions.cs        rotating missions
  Visuals.cs         sky, sun, fog, shadows, reflection probe, hills, post-processing (PostFX)
  Icons.cs           UI icons and the speedometer dial, drawn from distance fields
  Core.cs            boot, save data, cars, paints, upgrades, daily reward
  Sfx.cs             live engine synth (EngineSynth) and synthesised effects
  MeshKit.cs         low-poly mesh builder
Assets/Highway/Resources/   PBR, Sky, Far (hills), Post and Glow shaders; Fonts/
Assets/Highway/Editor/HighwayBuild.cs   project setup + CI build entry point
tools/make_icon.py          regenerates the app icon
```


## Store screenshots
Each build on main also runs a second job: a desktop Linux build (`HighwayBuild.BuildLinux`) is started under Xvfb at 1080x2340 with `-shots <dir>` (`GameManager.Shots.cs`). It drives itself (autopilot, no crashes, offline), saves `1.jpg` title, `2.jpg` driving, `3.jpg` garage, `4.jpg` driver's view, `5.jpg` road trip map, and the job commits them to `hub/shots/`. Agora uses 1–3 (`Images/HighwayDodge/`).
