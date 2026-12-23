# Endless Highway Dodge

*Swipe. Dodge. Don't run dry.*

An Android endless driving game made in Unity 6. You drive down a six-lane highway, swipe between lanes around the traffic, pick up fuel before the tank runs dry, and drive a road trip through nine different places. Everything you see and hear is made in code: meshes, textures, icons, music-free sound effects and the live engine sound.

Current version: **0.8.6** (see `changelog.json`). Published in the **Agora** app store (`HighwayDodge`).

## The game

**Driving**
- Six lanes: three oncoming on the left, three your way. Swipe (or tap the screen halves, or tilt) to move one lane. Traffic always leaves you a lane you can reach.
- Fuel drains as you drive, faster at high speed; red cans refill it. Coins come in lines, near misses pay a bonus and build combos (shown in a small tag under the fuel bar, never over the road). The oncoming side pays double.
- Power-ups: Shield, Magnet, Nitro. Horn makes the car ahead move over.
- Chase camera or driver's view. Day and night, rain, fog, sandstorms, black ice and thunderstorms.

**Road trip** (`Trip.cs`, `World.Regions.cs`)
- Nine places, each with its own landmarks, colours, light, weather and traffic: Home Town, Lakeside, Old Mill, Harbour City, Red Canyon, Frost Peak, Neon Bay, Gold Coast and End of the Road. A tunnel joins each pair.
- Drive each leg (2–6 km) in one run to reach the next place. The tag under the fuel bar shows the next place and how far it is.
- After the End of the Road you drive the trip back. Every finished trip is a prestige lap: the Legend car, a gold plate, prestige paints and light trails. A souvenir from every place sits on the Souvenirs shelf.

**Things to do**
- Daily challenge: same road, car and rule for everyone, a goal to reach in one run (200 coins), the leader's ghost to race, and coins for yesterday's top 10.
- Seasonal events: Christmas, Orthodox Easter, Valentine's Day, Halloween, Chinese New Year and summer decorate the road. Each has a 25-item track (one item every 2 km driven during the event): paints, liveries, rims, underglow, trails, roof toppers, plates, horns and a title theme.
- Road events: rival racer, toll plazas, speed cameras and police chases, forks, pit stops, roadworks, ambulances from behind (a small rear-view panel appears at the top right).
- Ghost races against anyone's best run, online leaderboards (today and all time), friends by code, and cloud save with an account (name + password; the save is encrypted on the phone before upload).
- Garage: 10 cars (Rookie to Apex, plus the Legend), upgrades, tuning, test drives. Car levels: +2% coins per level, signature paint at 5, chrome rims and 1,000 coins at 10 (tap LV to see all levels).
- LOOKS: paint, wheels, body (spoilers, liveries, roof toppers), lights (underglow, trails) and extras (plate, horn, title theme). Tap anything you don't own to try it on first.
- Missions, 46 awards, a free monthly season pass and a daily reward.

**Sound** (`Sfx.cs`, `SoundGen.cs`)
- Live engine synthesis per engine type (4-cylinder, V8, diesel, sports, electric) through a 6-speed gearbox.
- Thunder, rain, storms, wind, road noise, passing cars, horns and the seasonal horns are synthesised on a worker thread at start. Sound off mutes everything; the engine has its own switch too.

**Auto update** (`GameManager.Updater.cs`, `Assets/Plugins/Android/ApkProvider.java`)
- A few seconds after start the game reads `hub/feed.json`. If a newer version is out, it downloads it in the background and the title screen shows **UPDATE x.y.z READY · TAP TO INSTALL**, which opens Android's installer. The first time, Android asks to allow installs from Highway Dodge.
- Offline it simply tries again later. The editor script `UpdaterManifest.cs` adds the install permission and the provider to the generated Android manifest.

## Build the APK on GitHub (no Unity install needed)
1. Repository secrets (Settings → Secrets and variables → Actions):
   - `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`: your Unity Personal licence and login
   - `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`: the permanent signing key. Always the same key, or updates won't install over each other.
2. Bump `version.txt` and add an entry to `changelog.json`.
3. Push to **`preview`** to get a build and screenshots without releasing (artifact `HighwayDodge-shots-<run>`).
4. Push (or merge) to **`main`** to release: the build becomes a GitHub Release (`HighwayDodge.apk`, version code = run number) and updates `hub/feed.json`, which Agora and the in-game updater read.
5. Agora: update the `HighwayDodge` entry in `BoardGames-Android/apps.json` (versionCode, versionName, changelog) and copy screenshots from `hub/shots/` to `Images/HighwayDodge/`. No news posts for updates.

If a build fails with a Maven 429 or an IL2CPP crash, just re-run it.

## Store screenshots
Every build also runs a second job: a Linux desktop build (`HighwayBuild.BuildLinux`) runs under Xvfb at 1080×2340 with `-shots <dir>` (`GameManager.Shots.cs`). It drives itself (autopilot, no crashes, offline) and saves the title, driving, garage, driver's view, map, all nine places, a tunnel, the six events, the LOOKS sections, try-on, the level card and more. On `main` they are committed to `hub/shots/`.

## Open it in Unity
- Unity **6000.0.73f1** (Unity 6 LTS) or newer. Press **Play** in any scene: the game starts itself.
- **Highway Dodge → Configure Project** creates the scene and applies the Android settings (portrait, IL2CPP, ARM64 + ARMv7, minimum Android 7, icon).

## Project layout
```
Assets/Highway/Scripts/
  GameManager.cs           run flow: driving, traffic rows, pickups, power-ups, near misses, fuel, crashes, camera
  GameManager.UI*.cs       UI kit, HUD, title, garage, ranks, map, season, friends, cloud save, tuning
  GameManager.Account.cs   cloud save accounts: create / sign in, sealed (AES + HMAC) saves
  GameManager.Looks.cs     LOOKS sections and try-on
  GameManager.Season.cs    seasonal events screen and title banner
  GameManager.Levels.cs    car level card
  GameManager.Trip.cs      road trip in play, prestige rewards, souvenirs, plate/trail/topper looks
  GameManager.Updater.cs   in-game auto update
  GameManager.Traffic.cs   smart traffic, roadworks, emergency vehicles, rear-view mirror, horn, damage
  GameManager.Events2/3.cs road events: police, forks, pit stops, weather, rival, toll plazas
  GameManager.Daily.cs     daily challenge goals, leader ghost, top-10 rewards
  GameManager.Online.cs    leaderboards and end-of-run progression
  GameManager.Ghost.cs     ghost recording and racing
  GameManager.Shots.cs     store screenshot run
  Trip.cs                  routes, legs, road trip progress
  Festival.cs              event dates, road decorations
  Cosmetics.cs             the 150 seasonal items and roof toppers
  World.cs, World.Regions.cs   the endless road and the nine places
  CarArt.cs                player cars and traffic models
  Visuals.cs               sky, light, fog, shadows, post-processing
  Sfx.cs, SoundGen.cs      engine synth and synthesised sounds
  Core.cs, Progress.cs, Prefs.cs   save data, cars, paints, looks, daily, mastery, tuning, season, cloud save
  Mqtt.cs                  tiny MQTT client for the Agora server (ghosts, leaderboards, cloud save)
  Icons.cs, MeshKit.cs, EventArt.cs, Missions.cs, Achievements.cs, Haptics.cs
Assets/Plugins/Android/ApkProvider.java   hands a downloaded update to Android's installer
Assets/Highway/Editor/   HighwayBuild.cs (setup + CI build), UpdaterManifest.cs (updater manifest entries)
Assets/Highway/Resources/   shaders and fonts (Russo One, Rajdhani; SIL Open Font License)
hub/                        feed.json (latest release) and shots/ (store screenshots)
```
