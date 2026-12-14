# Endless Highway Dodge

*Swipe. Dodge. Don't run dry.*

A small Android endless driving game in Unity 6. You drive down a 3-lane highway, swipe to change lanes around the traffic, and pick up fuel cans before the tank runs out. The speed keeps going up.

## Game (0.2.0, beta)
- **Swipe left/right** to change lanes. Traffic comes in rows, and there is always a lane you can reach.
- **Fuel**: the tank drains as you drive (faster at high speed). Red fuel cans refill it. Run dry and you coast to a stop.
- **Coins** in lines on the road, **near-miss bonus** for passing a car at the last moment, with combos.
- **Power-ups**: Shield (survive one crash), Magnet (pulls coins in), Nitro (speed boost that smashes cars and uses no fuel).
- **Garage**: 6 upgrades (Fuel Tank, Handling, Shield, Magnet, Nitro, Fuel Finder), 5 cars with perks (Rookie, Cabbie +25% coins, Hauler survives one crash, Viper quicker and double near-miss coins, Volt 30% less fuel) and 10 paints.
- **Missions**: 3 at a time, each finished one is replaced by a harder one. **Daily reward** with a 7-day streak.
- **Day/night cycle** (headlights, street lamps) and **rain** (slippery, springy lane changes).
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
  GameManager.UI.cs  all screens and the HUD (IMGUI)
  World.cs           the endless recycled road, scenery, street lamps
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
