# Endless Highway Dodge

*Swipe. Dodge. Don't run dry.*

A small Android endless driving game in Unity 6. You drive down a 3-lane highway, swipe to change lanes around the traffic, and pick up fuel cans before the tank runs out. The speed keeps going up.

## Game (0.1.0)
- **Swipe left/right** to change lanes. Traffic comes in rows, and there is always a lane you can reach.
- **Fuel**: the tank drains as you drive (faster at high speed). Red fuel cans refill it. Run dry and you coast to a stop.
- **Coins** in lines on the road, **near-miss bonus** for passing a car at the last moment, with combos.
- **Power-ups**: Shield (survive one crash), Magnet (pulls coins in), Nitro (speed boost that smashes cars and uses no fuel).
- **Garage**: 6 upgrades (Fuel Tank, Handling, Shield, Magnet, Nitro, Fuel Finder), 5 cars with perks (Rookie, Cabbie +25% coins, Hauler survives one crash, Viper quicker and double near-miss coins, Volt 30% less fuel) and 10 paints.
- **Missions**: 3 at a time, each finished one is replaced by a harder one. **Daily reward** with a 7-day streak.
- **Day/night cycle** (headlights, street lamps) and **rain** (slippery, springy lane changes).
- Everything is procedural (low-poly meshes and synthesised sound), so the only asset is the app icon.

## Controls
| Touch | Keyboard (editor) |
|---|---|
| Swipe left / right: change lane | ← / → or A / D |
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
  Core.cs            boot, save data, cars, paints, upgrades, daily reward
  Sfx.cs             synthesised engine, coins, crash, rain
  MeshKit.cs         low-poly mesh builder
Assets/Highway/Resources/   LowPoly (lit) and Glow (additive) shaders
Assets/Highway/Editor/HighwayBuild.cs   project setup + CI build entry point
tools/make_icon.py          regenerates the app icon
```
