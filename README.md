# IT-Kamianets 3D Engine: Character View Constructor Camera

`3d-constructor-character-view-camera` provides the camera for the **Character View** constructor of the **IT-Kamianets 3D Engine**.

It supports first- and third-person views.

### Install

In Unity open Window > Package Manager > + > Add package from git URL and enter the URL with the version tag:

```text
https://github.com/IT-Kamianets/3d-constructor-character-view-camera.git#v0.3.0
```

or add it to `Packages/manifest.json` of the game (pin a tag, never a branch):

```json
{
  "dependencies": {
    "com.itkamianets.3d-constructor-character-view-camera": "https://github.com/IT-Kamianets/3d-constructor-character-view-camera.git#v0.3.0"
  }
}
```

The versions are the tags `v<version>`, listed on the [releases page](https://github.com/IT-Kamianets/3d-constructor-character-view-camera/releases) with their changelog. Unity needs 6000.6 or newer.

### Logic

The camera follows a `CharacterMotor` from `3d-unity-character` and reads look input from `3d-unity-input`.

It **owns where the player looks** (`Yaw`, `Pitch`). `3d-constructor-character-view-controls` reads them to turn the character and to make "forward" mean "where the camera looks" (`PlanarForward`, `PlanarRight`). Look input is read early in the frame (execution order -50), before controls run; the camera is placed in `LateUpdate`, after the character has moved, so it never lags a frame behind.

First and third person are one camera: the distance behind the eyes and the shoulder offset blend from zero to their third-person values, so switching views is a smooth move rather than a cut. In first person the character's own body is hidden but still casts shadows.

A game built from the Character View constructor gets a working camera without writing one.

### VR

In a headset (`XRSettings.isDeviceActive`, with `FollowHeadsetInXR` on) the headset moves the camera through a TrackedPoseDriver or the XR rig from `3d-unity-xr`. The camera then writes neither its transform nor its field of view: `Yaw` and `Pitch` follow the head, the view stays first person and the body is hidden. `XRActive` tells controls and gameplay which mode is on.

### Status

Version 0.1: `CharacterViewCamera`.

* First-person camera at the character's eye position (follows crouching)
* Over-the-shoulder third-person camera
* Smooth switching with the `ToggleView` action, `ViewChanged` event
* Camera collision: pulls in front of walls at once, eases back out
* Field of view, look sensitivity, pitch limits
* Hides the body in first person (shadows stay)
* Locks the mouse cursor during gameplay, frees it when a menu turns gameplay input off
* `AimRay` through the middle of the screen for aiming in either view

Checked in Play mode: camera exactly at the eyes in first person; 3.5 m behind with a 0.5 m shoulder offset in third person; stops 0.2 m in front of a wall 1.5 m behind the character and returns to 3.5 m once the wall is gone.

```csharp
var view = Camera.main.gameObject.AddComponent<CharacterViewCamera>();
view.Target = playerMotor;
view.SetLook(spawnYaw, 0f);
view.ViewChanged += v => { /* e.g. switch crosshair style */ };
```

### Roadmap

* First-person camera
* Third-person camera
* Switching between views
* Camera collision
* Smoothing
* Field of view settings
* Look sensitivity
* Head bob and landing dip
* Aim zoom
* Spectator / follow another player
* Stable v1 camera API
