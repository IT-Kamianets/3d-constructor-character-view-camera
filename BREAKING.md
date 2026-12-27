# Breaking changes

What games must change when they move to a new version of this package. Newest first. While the package is
`0.x`, a breaking change is a `minor` bump; list it here in the same pull request.

## 0.4.0

Needs Unity 6000.7 or newer. Upgrade the project first, or stay on the previous tag. No API was removed.

## 0.3.0

None. VR mode is new: `XRActive` and `CharacterViewCameraSettings.FollowHeadsetInXR` (on by default). In a headset
the camera no longer places itself or sets the field of view, and stays first person. Set `FollowHeadsetInXR` to
false to keep the old behaviour.

## 0.2.0

None that games must act on beyond the dependency note: engine dependencies are now declared in `package.json`.
The camera starts from the character transform's yaw.

## 0.1.0

First release; nothing to migrate.
