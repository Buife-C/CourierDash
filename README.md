# Courier Dash

A third-person stealth game built solo in **Unity 6.6 (URP)** for CCT382, Fall 2026.

A retired soldier carries a sealed parcel through an abandoned town to a dead drop. Between him and the drop is a storage hall guarded by **WARDEN**, a failed military prototype. He has no weapon: only cover, a crouch, and bottles whose breaking glass lures the guard away.

**Role:** Solo developer (design, C# gameplay programming, AI, level design, UI)
**Tools:** Unity 6, C#, Cinemachine 3, New Input System, AI Navigation (NavMesh), ProBuilder, Shader Graph, TextMeshPro

---

## Mechanics

### Character controller (Milestone 1)

Camera-relative movement on a CharacterController, with acceleration, smooth turning and Animator blend trees driven from code. Cinemachine adds sprint FOV, landing impulse and breathing noise.

| Walk | Run | Sprint |
| --- | --- | --- |
| ![Walk](Docs/Gifs/GIF-PlayerWalk.gif) | ![Run](Docs/Gifs/GIF-PlayerRun.gif) | ![Sprint](Docs/Gifs/GIF-PlayerSprint.gif) |
| Alt walks quietly at 1.5 m/s. | Running (4 m/s) is the default speed. | Shift sprints at 6.5 m/s; the camera widens its field of view and dust kicks up at the feet. |

| Jump | Crouch |
| --- | --- |
| ![Jump](Docs/Gifs/GIF-PlayerJump.gif) | ![Crouch](Docs/Gifs/GIF-PlayerCrouch.gif) |
| Space jumps; hold it for a higher jump. Coyote time and jump buffering make timing forgiving, and the camera shakes on landing. | Hold C to shrink the capsule; the player stays crouched under low cover, and the guard only sees a crouching player at half range. |

### Bottle lure (Milestone 2)
![Bottle throw](Docs/Gifs/GIF-BottleThrow.gif)

Throw a bottle with the left mouse button. On impact it shatters (particles and varied glass audio) and emits a noise sphere; any `NoiseListener` in range turns toward it. Every number lives in a `ThrowableSO` asset, so throws can be tuned without code.

### Enemy AI encounter (Milestone 3)
![Enemy spot and chase](Docs/Gifs/GIF-EnemySpotChase.gif)

WARDEN runs a six-state finite state machine (Dormant, Patrol, Alert, Investigate, Chase, Catch). It sees with a vision cone (`Vector3.Angle`) and a line-of-sight raycast; crouching halves its range. Its eye changes colour by state, a ? or ! floats above it, and a detection meter fills before it chases.

### NavMesh design
![Enemy jump](Docs/Gifs/GIF-EnemyJump.gif)

A custom-baked NavMesh. Modifier Volumes cut the doorways out so the guard stays in its room, a NavMesh Link over a low wall is its only crossing (taken in a scripted jump arc), and the raised dead drop is a safe zone.

---

## Controls

| Action | Keyboard / mouse |
| --- | --- |
| Move | W A S D |
| Look | Mouse |
| Sprint | Left Shift |
| Walk | Left Alt |
| Crouch | Hold C |
| Jump | Space (hold for higher) |
| Interact / pick up | Hold E |
| Read note | R |
| Throw bottle | Left mouse button |

**Goal:** take the gold parcel to the dead drop without being caught.

---

## Architecture

The project keeps data, behaviour and presentation separate. Tunable numbers live in ScriptableObjects, and systems talk through UnityEvents and C# events rather than direct references where possible.

| System | Scripts | Notes |
| --- | --- | --- |
| Player | `PlayerController`, `PlayerAudio`, `DustTrail`, `CameraFeel`, `CameraBreathing` | CharacterController-based; numbers in `MovementSettings` (ScriptableObject) |
| Interaction | `PlayerInteractor`, `Interactable` | `OverlapSphere` on an Interactable layer; each object's reaction is a UnityEvent |
| Bottle lure | `PlayerThrower`, `NoiseProjectile`, `NoiseEmitter`, `NoiseListener`, `ThrowableSO` | Spawn point is checked so bottles never start inside geometry |
| Enemy AI | `EnemyAI`, `EnemyWakeTrigger` | Enum FSM on a NavMeshAgent; gizmos draw the cone and patrol route |
| UI & flow | `DetectionMeterUI`, `MissionNote`, `GameManager` | Objective prompts, the briefing note, win/lose screens and restart |
| Feedback | `HitFlash` (Shader Graph), `FlashOnInteract`, `VariedAudio`, `AudioUtility` | Shader-driven flash and pitch/volume variation |

```
EnemyAI state machine
Dormant ──(player enters hall / hears glass)──▶ Patrol
Patrol  ──(sees player)──▶ Alert ──(meter full)──▶ Chase ──(reaches player)──▶ Catch
Alert   ──(player hides)──▶ Investigate ──(nothing found)──▶ Patrol
Chase   ──(loses sight 3 s)──▶ Investigate
Patrol / Investigate ──(hears bottle)──▶ Investigate
```

---

## Running the build

Builds are hosted on [Google Drive](https://drive.google.com/drive/folders/1iPMwiW_EediB09jKTdT-cPBdPZBPeXkr?usp=drive_link)

**Windows:** download `CourierDash_Final_Windows.zip`, unzip it, and run `CourierDash.exe`. Keep the `_Data` folder next to the `.exe`.

**macOS:** unzip `CourierDash_Mac.zip` and open `CourierDash.app`. If macOS blocks it, right-click the app and choose **Open**.

**From source:**
1. Install **Unity 6.6 (6000.6.0f1)** through Unity Hub.
2. Clone this repository and add the folder in Unity Hub (**Add > Add project from disk**).
3. Open `Assets/Scenes/CourierDash.unity` and press Play.

Required packages (installed through the manifest): AI Navigation, Cinemachine, Input System, ProBuilder, TextMeshPro.

---

## Known issues

- The red flash on the player when spotted does not render on the character's materials.
- The bottle is not yet required to win. A careful player can time the guard's patrol and walk past it, even without crouching.

## Credits

All code, level layout and game design are done by me. These third-party assets were used under their licences:

| Asset | Creator | Source |
| --- | --- | --- |
| Survivalist (player character, with its bundled Animator controller and animations) | mid | [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/survivalist-135755) |
| Crouched Walking, Crouching Idle (animations) | Adobe | [Mixamo](https://www.mixamo.com) |
| Concrete Wall (Eroded) Texture & Material Vol. 11 | Ehsan Vaezi | [Unity Asset Store](https://assetstore.unity.com/packages/package/413242) |
| Rock Texture & Material Vol. 04 | Ehsan Vaezi | [Unity Asset Store](https://assetstore.unity.com/packages/package/409476) |
| Bottle model (APOO_GLB_bottle) | FuNongMesh | [Unity Asset Store](https://assetstore.unity.com/packages/3d/props/cork-glass-bottles-402466) |
| Music and sound effects | Orange Free Sounds | [https://orangefreesounds.com/] |

Development was assisted by Claude (Anthropic); the reflective report describes how.