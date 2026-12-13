# AR Time Traveller

An augmented-reality game for Android phones. Walk through a time portal into three ancient eras and repair a damaged landmark in each one by digging up its lost stones around your room and fitting them back into place.

Made for the course **Foundations of Immersive Technology**.

## Team

- Anish Bandaru
- Patnam Venkata Thrivikram
- Manikandan Nandigama
- Jiya Peddireddy
- Pannala Dhathrika
- Kamishetty Rishi
- Anchuri Harshith Sai

## How to play

1. **Scan** – sweep the phone across the floor so it can find a flat surface.
2. **Place the ruins** – tap the floor. A life-size stone portal appears; walk through it to travel back in time.
3. **Dig** – five stones are buried around the room. Follow the arrow and the light beams, then tap a stone to dig it up.
4. **Repair** – carry the stone to the glowing gap that has the same shape. It clicks in with a sound and a short vibration.
5. **Restore** – when all five stones are in place, the landmark is restored and a card explains its history.

| Level | Landmark | Era |
|---|---|---|
| 1 | Ancient Egyptian Temple (pylon gateway) | New Kingdom Egypt, c. 1250 BC |
| 2 | Desert Obelisk | Ancient Egypt, c. 1450 BC |
| 3 | Roman Archway (triumphal arch) | Roman Empire, c. AD 100 |

Progress is saved on the phone, so restored landmarks unlock the next stop on the Journey Map.

## Features

- Title screen, How to Play, Credits, and a Journey Map level select
- Room scan, buried stones with a guide arrow and light beams, tap-to-carry stones
- Walk-through time portal with a screen tint for each era and scenery from that time
- Detailed stone landmarks (sloped pylons, carved hieroglyphs, a tapered obelisk, a real stone arch with fluted columns)
- Restoration animation with an era decoration (winged sun disc, gilded obelisk tip, SPQR inscription)
- Sound effects made in code, phone vibration, in-game menu (resume, sound, restart, journey map)

## Built with

- Unity 6 (6000.5.8f1), Universal Render Pipeline
- AR Foundation 6.5 and Google ARCore
- Tested on a Samsung Galaxy S23 Ultra (Android)

## Installing the app (APK)

The ready-built app is in this repository: [`APK/ARTimeTraveller.apk`](APK/ARTimeTraveller.apk) (about 50 MB).

1. Use an Android phone that supports Google ARCore ([list of supported devices](https://developers.google.com/ar/devices)). Google Play Services for AR is installed automatically if it is missing.
2. Download `ARTimeTraveller.apk` from the `APK` folder onto the phone (or copy it over with a USB cable).
3. Open the file and allow **Install unknown apps** for your browser or file manager when Android asks.
4. Open **AR Time Traveller**, allow camera access, and press **Play**. Play in a room with some open floor space and good light.

With a phone connected over USB and USB debugging on, you can also install it from a computer with `adb install APK/ARTimeTraveller.apk`.

## Running the project

1. Install **Unity 6000.5.8f1** with **Android Build Support** (from Unity Hub).
2. Clone this repository and open the folder in Unity Hub. The first open takes a few minutes while Unity rebuilds its `Library` folder.
3. Open the scene `Assets/Scenes/AncientEgypt.unity`.
4. **File > Build Profiles > Android**, connect an ARCore-supported phone with USB debugging on, and press **Build and Run**.

The app ID is `com.foundationsteam.artimetraveller`.

## Project structure

All of the game's own files are in `Assets/ARTimeTraveller`:

| Folder | Contents |
|---|---|
| `Scripts/` | All game code (see below) |
| `Editor/` | `LandmarkBuilder`, `LandmarkPrefab`, `TempleBuilder`, `ObeliskBuilder`, `RomanArchBuilder` and `MeshKit`: an editor tool that builds the three landmark prefabs (menu **AR Time Traveller > Rebuild Landmarks**) |
| `Prefabs/` | The three landmarks: `RepairableTemple`, `RepairableObelisk`, `RepairableRomanGate` |
| `Models/` | Meshes made by the landmark builder |
| `Materials/`, `Textures/` | Stone materials, Poly Haven textures, hieroglyph pictures |
| `Branding/`, `Resources/` | App icon and title-screen emblem |

The other folders in `Assets` (`MobileARTemplateAssets`, `Samples`, `XR`, `XRI`, `TextMesh Pro`, `Settings`) come from Unity's AR Mobile template and packages.

### Main scripts

| Script | What it does |
|---|---|
| `RepairMissionController` | Runs the whole game: creates the screens and helpers, then starts, finishes and advances each level |
| `MissionPanel` | The top panel during a level: instructions, progress bar, status line and the level banner |
| `ARTemplateCleanup` | Hides the AR template's own menus and the dotted floor planes |
| `RepairableStructure` | Tracks a landmark's five stones and fits each one into its glowing gap |
| `RoomScanner` | Step 1: scans the floor before the ruins can be placed |
| `PieceScatterer` | Step 2: buries the stones at random spots around the room |
| `PieceFinder` | Guide arrow, light beams and distance hints towards buried stones |
| `PieceCarrier` | Step 3: tap a stone to pick it up and carry it with the phone |
| `TimeTravel`, `TimePortal`, `PortalTransition`, `PastWorld` | The journey to each landmark, the walk-through portal, the time-travel screen effects and the scenery of each era |
| `RestorationReveal`, `EraDecoration`, `CompletionCard` | The restoration animation, the gold era decoration and the history card |
| `TitleScreen`, `JourneyMap`, `GameMenu` | Title screen, level select (with saved progress), in-game menu |
| `GameSounds`, `Haptics` | Sound effects generated in code, phone vibration |
| `LandmarkInfo`, `UiFactory`, `MaterialTools`, `TimeTravellerPalette`, `Easing` | Shared data, UI helpers, colours and the pop-in animation curve |

## Credits

- Stone textures: [Poly Haven](https://polyhaven.com) (CC0) – Sandstone Blocks 04 and 08, Marble 01, Beige Wall 001, Rock Boulder Cracked. See `Assets/ARTimeTraveller/Textures/PolyHaven/CREDITS.txt`.
- Hieroglyph artwork, landmark models, sounds and code were made by the team.
- Built on Unity's AR Mobile template.
