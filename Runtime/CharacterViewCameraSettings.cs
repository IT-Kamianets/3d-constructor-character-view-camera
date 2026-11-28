using System;
using UnityEngine;

namespace ITKamianets.Engine.CharacterView
{
    /// <summary>How the Character View camera looks and follows. Distances in meters, angles in degrees.</summary>
    [Serializable]
    public class CharacterViewCameraSettings
    {
        [Header("Look")]
        [Tooltip("Multiplies the look rotation from 3d-unity-input. 1 is the engine default for every device.")]
        public float Sensitivity = 1f;

        public float MinPitch = -85f;
        public float MaxPitch = 85f;
        public float FieldOfView = 75f;

        [Header("View")]
        public CameraView StartView = CameraView.FirstPerson;

        [Tooltip("Let the player switch views with the ToggleView action.")]
        public bool AllowToggle = true;

        [Tooltip("How fast the camera moves between first and third person. Higher is quicker.")]
        public float ViewTransitionSpeed = 6f;

        [Tooltip("Hide the character's own body in first person; it still casts shadows.")]
        public bool HideTargetInFirstPerson = true;

        [Header("Third person")]
        public float Distance = 3.5f;

        [Tooltip("Over-the-shoulder offset from the eyes: x to the right, y up.")]
        public Vector2 ShoulderOffset = new Vector2(0.5f, 0.15f);

        [Header("Collision")]
        [Tooltip("The camera's size when pulled in front of walls, so it never clips into them.")]
        public float CollisionRadius = 0.2f;

        public LayerMask CollisionLayers = ~0;

        [Tooltip("How fast the camera eases back out after a wall stops blocking it. It pulls in instantly.")]
        public float CollisionRecoverySpeed = 5f;

        [Header("Cursor")]
        [Tooltip("Lock and hide the mouse cursor while gameplay input is on, free it while a menu has turned it off.")]
        public bool LockCursor = true;

        [Header("VR")]
        [Tooltip("In a headset, the headset moves the camera (a TrackedPoseDriver or the XR rig): the camera stops placing itself and setting the field of view, reads where the head looks, and stays first person.")]
        public bool FollowHeadsetInXR = true;
    }
}
