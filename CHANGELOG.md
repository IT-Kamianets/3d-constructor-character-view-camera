# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 0.3.0

- VR mode: in a headset (`XRActive`, `FollowHeadsetInXR`) the camera stops placing itself and setting the field of view, follows the head for `Yaw` and `Pitch`, and stays first person with the body hidden.

## 0.2.0

Fixes from the November 2026 code review:

- The camera starts from the character transform's yaw. First-person hiding also hides renderers added later (a loaded model, gear).
- Engine dependencies are declared in `package.json`, so a registry resolves the whole tree.

## [Unreleased]

### Added

- Initial Unity package structure (`Runtime`, `Editor`, `Tests` assemblies).
- `CharacterViewCamera`: first/third-person camera on a `CharacterMotor`, smooth view switching (`ToggleView`), camera collision, field of view, sensitivity, pitch limits, first-person body hiding, cursor locking, `AimRay`.
- Depends on `3d-unity-character`. Namespace `ITKamianets.Engine.CharacterView`, shared with the controls package.
