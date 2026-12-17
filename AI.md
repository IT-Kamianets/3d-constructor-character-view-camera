# AI.md: 3d-constructor-character-view-camera (for coding agents)

`com.itkamianets.3d-constructor-character-view-camera` is the camera of the Character View constructor of the
IT-Kamianets 3D Engine: one camera that follows a `CharacterMotor` in first or third person, blends between the
two, pulls in front of walls, and owns where the player looks (`Yaw`, `Pitch`). It depends on `3d-unity-core`,
`3d-unity-input` (look and `ToggleView` actions), `3d-unity-character` (`CharacterMotor`) and the physics module.
Its pair is `3d-constructor-character-view-controls`, which reads the camera to move the character. Namespace
`ITKamianets.Engine.CharacterView` (shared with the controls package), assembly
`ITKamianets.Engine.CharacterView.Camera` (Runtime), `ITKamianets.Engine.CharacterView.Camera.Editor` (Editor, no
code yet). Unity 6000.6. Version in `package.json`.

## Public API by file

| File | Public API |
| --- | --- |
| `Runtime/CharacterViewCamera.cs` | `CharacterViewCamera` (MonoBehaviour, requires a `Camera`, `DefaultExecutionOrder(-50)`, serialized `target` and `settings`): `Target` (get/set), `Settings`, `View`, `Yaw`, `Pitch`, `LookEnabled` (get/set), `PlanarForward`, `PlanarRight`, `AimRay`, `XRActive`, `SetView(CameraView)`, `SetLook(yaw, pitch)`, event `ViewChanged(CameraView)`. The `ToggleView` action switches views through the settings. |
| `Runtime/CharacterViewCameraSettings.cs` | Serializable `CharacterViewCameraSettings`: `Sensitivity`, `MinPitch`, `MaxPitch`, `FieldOfView`, `StartView`, `AllowToggle`, `ViewTransitionSpeed`, `HideTargetInFirstPerson`, `Distance`, `ShoulderOffset`, `CollisionRadius`, `CollisionLayers`, `CollisionRecoverySpeed`, `LockCursor`, `FollowHeadsetInXR`. Distances in meters, angles in degrees. |
| `Runtime/CameraView.cs` | `enum CameraView { FirstPerson, ThirdPerson }`. |
| `Runtime/ITKamianets.Engine.CharacterView.Camera.asmdef` | Runtime assembly (references Core, Input, Character, Input System). |
| `Editor/`, `Tests/Runtime`, `Tests/Editor` | Editor assembly and NUnit test assemblies. No code or test cases yet. |

## Usage rules

- Put `CharacterViewCamera` on the camera object and set `Target` (or the serialized field). Call
  `SetLook(yaw, pitch)` on spawn; without it the camera starts from the target transform's yaw.
- Read where the player looks from `Yaw`, `Pitch`, `PlanarForward`, `PlanarRight` and `AimRay`. Do not read the
  camera transform for aiming logic that must work in VR, and never write `Yaw`/`Pitch` from outside: use
  `SetLook`.
- A menu or a dialog turns gameplay input off through `3d-unity-input` (`PlayerEnabled`); the camera then stops
  looking and frees the cursor. `LookEnabled = false` stops look only.
- Switch views with `SetView` or the `ToggleView` action; listen to `ViewChanged`, do not poll `View`.
- Settings come from the serialized `CharacterViewCameraSettings`. Keep game tuning in the game's own asset or
  prefab, not in this package.
- No game code here: anything specific to one game belongs to the game. Depend only on engine packages.

## Traps

- Look input is read in `Update` at order -50 and the camera is placed in `LateUpdate`. Controls that need
  `Yaw` must run after the camera (the default order does) and must not move the camera.
- In a headset (`XRSettings.isDeviceActive` with `FollowHeadsetInXR` on, exposed as `XRActive`) the camera does not
  place itself or set the field of view: the headset moves it (a `TrackedPoseDriver` or the `3d-unity-xr` rig).
  `Yaw` and `Pitch` then follow the head, the view is forced to first person and the cursor is not locked.
  Do not set `FieldOfView` or the camera position for VR.
- In first person the body is hidden but still casts shadows; renderers added later (a loaded model, gear) are
  hidden too. Changing `Target` unhides the old target's body.
- Third person pulls in at once in front of walls and eases back out (`CollisionRecoverySpeed`). Set
  `CollisionLayers` to choose what blocks it; the target's own colliders are ignored.
- `Pitch` is clamped to `MinPitch`/`MaxPitch` in `SetLook` and while looking, but the head in VR can exceed
  them (clamped to 90 degrees).
- Every visible file or folder in this package needs its `.meta` with a unique guid, committed. Create C# files
  in Unity (it writes the `.meta`), or copy the guid format by hand and check with
  `node .release/check-package.mjs`. Never rename a file without its `.meta`: references use the guid.

## Verification honesty

CI does not run Unity (no license): C# is not compiled and `Tests/` do not run there. CI checks the changeset,
`package.json`, the `.meta` pairs and the release step. Compile and run the Test Runner (EditMode and PlayMode)
in Unity 6000.6 before opening a pull request, and say so in it.

## Releasing

Not by hand. Add `.changeset/<topic>.md`; the owner merges; the "chore(release): publish" pull request bumps
`package.json` and writes `CHANGELOG.md`; merging it creates the tag `v<version>` and a GitHub release.
See `AGENTS.md` and `CONTRIBUTING.md`.
