using System;
using System.Collections.Generic;
using ITKamianets.Engine.Character;
using ITKamianets.Engine.Input;
using UnityEngine;
using UnityEngine.Rendering;

namespace ITKamianets.Engine.CharacterView
{
    /// <summary>
    /// First- and third-person camera for a <see cref="CharacterMotor"/>. Put it on the camera
    /// object and set <see cref="Target"/>.
    ///
    /// It owns where the player looks (<see cref="Yaw"/>, <see cref="Pitch"/>). The controls
    /// package reads them to turn the character and to make "forward" mean "where the camera
    /// looks". Look input is read early in the frame, before controls run; the camera is placed
    /// in LateUpdate, after the character has moved.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.Camera))]
    [DefaultExecutionOrder(-50)]
    public class CharacterViewCamera : MonoBehaviour
    {
        [SerializeField] private CharacterMotor target;
        [SerializeField] private CharacterViewCameraSettings settings = new CharacterViewCameraSettings();

        public event Action<CameraView> ViewChanged;

        public CharacterViewCameraSettings Settings => settings;

        public CameraView View { get; private set; }

        /// <summary>Look direction around the up axis, in degrees.</summary>
        public float Yaw { get; private set; }

        /// <summary>Look angle up and down, in degrees; positive looks down, as in Unity's rotations.</summary>
        public float Pitch { get; private set; }

        /// <summary>Turn off to freeze the view, e.g. during a cutscene. Gameplay input being off freezes it too.</summary>
        public bool LookEnabled { get; set; } = true;

        /// <summary>Where the camera looks, flattened onto the ground: "forward" for movement.</summary>
        public Vector3 PlanarForward => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;

        public Vector3 PlanarRight => Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;

        /// <summary>The ray through the middle of the screen, for aiming in either view.</summary>
        public Ray AimRay => new Ray(transform.position, transform.forward);

        public CharacterMotor Target
        {
            get => target;
            set
            {
                if (target == value)
                {
                    return;
                }

                SetBodyHidden(false);
                target = value;

                if (target != null)
                {
                    Yaw = StartingYaw(target);
                }
            }
        }

        private UnityEngine.Camera _camera;

        // 0 is first person, 1 is third person; eased between the two when switching.
        private float _blend;
        private float _distance;
        private bool _bodyHidden;
        private bool? _cursorLocked;
        // The body's renderers hidden in first person, with how each cast shadows before.
        private readonly Dictionary<Renderer, ShadowCastingMode> _hiddenRenderers = new Dictionary<Renderer, ShadowCastingMode>();
        private float _nextBodyRefresh;
        private const float BodyRefreshSeconds = 0.5f;
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        private void Awake()
        {
            _camera = GetComponent<UnityEngine.Camera>();
            View = settings.StartView;
            _blend = View == CameraView.ThirdPerson ? 1f : 0f;
            _distance = settings.Distance * _blend;

            if (target != null)
            {
                Yaw = StartingYaw(target);
            }
        }

        // The motor may not have woken yet (its Yaw is still 0): the transform already faces the right way.
        private static float StartingYaw(CharacterMotor motor)
        {
            return motor.transform.eulerAngles.y;
        }

        private void OnDisable()
        {
            SetBodyHidden(false);
            if (_cursorLocked == true)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            _cursorLocked = null;
        }

        /// <summary>
        /// True while a headset is active and <see cref="CharacterViewCameraSettings.FollowHeadsetInXR"/> is on. Then the headset
        /// places the camera; <see cref="Yaw"/> and <see cref="Pitch"/> follow the head, and the view is first person.
        /// </summary>
        public bool XRActive => settings.FollowHeadsetInXR && UnityEngine.XR.XRSettings.isDeviceActive;

        // In VR the head is the view: read it instead of writing it.
        private void FollowHead()
        {
            var euler = transform.rotation.eulerAngles;
            Yaw = Mathf.Repeat(euler.y, 360f);
            Pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), -90f, 90f);
            if (View != CameraView.FirstPerson)
            {
                SetView(CameraView.FirstPerson);
            }
        }

        private void Update()
        {
            var input = EngineInput.Default;

            if (XRActive)
            {
                FollowHead();
                // No mouse look and no locked cursor in a headset.
                UpdateCursor(false);
                return;
            }

            if (input.PlayerEnabled)
            {
                if (settings.AllowToggle && input.Player.ToggleView.WasPressedThisFrame())
                {
                    SetView(View == CameraView.FirstPerson ? CameraView.ThirdPerson : CameraView.FirstPerson);
                }

                if (LookEnabled)
                {
                    var look = input.ReadLookDegrees() * settings.Sensitivity;
                    Yaw = Mathf.Repeat(Yaw + look.x, 360f);
                    Pitch = Mathf.Clamp(Pitch - look.y, settings.MinPitch, settings.MaxPitch);
                }
            }

            UpdateCursor(input.PlayerEnabled);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (XRActive)
            {
                // The headset owns the camera's position, rotation and field of view.
                FollowHead();
                _blend = 0f;
                _distance = 0f;
                SetBodyHidden(settings.HideTargetInFirstPerson);
                RefreshHiddenBody();
                return;
            }

            _camera.fieldOfView = settings.FieldOfView;

            var targetBlend = View == CameraView.ThirdPerson ? 1f : 0f;
            _blend = Mathf.MoveTowards(_blend, targetBlend, settings.ViewTransitionSpeed * Time.deltaTime);
            var t = Mathf.SmoothStep(0f, 1f, _blend);

            var rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            var eye = target.EyePosition;

            // Shoulder offset turns with the view left and right but stays level when looking up or down.
            var shoulder = (PlanarRight * settings.ShoulderOffset.x + Vector3.up * settings.ShoulderOffset.y) * t;
            var pivot = eye + LimitByWalls(eye, shoulder);

            var wanted = settings.Distance * t;
            var allowed = wanted > 0f ? FreeDistance(pivot, rotation * Vector3.back, wanted) : 0f;

            // Pull in at once so walls never cover the view; ease back out so it doesn't jump.
            _distance = allowed < _distance ? allowed : Mathf.MoveTowards(_distance, allowed, settings.CollisionRecoverySpeed * Time.deltaTime);

            transform.SetPositionAndRotation(pivot + rotation * Vector3.back * _distance, rotation);

            SetBodyHidden(settings.HideTargetInFirstPerson && _blend < 0.1f);
            RefreshHiddenBody();
        }

        public void SetView(CameraView view)
        {
            if (view == View)
            {
                return;
            }

            View = view;
            ViewChanged?.Invoke(view);
        }

        /// <summary>Points the view, e.g. on spawn. Pitch is clamped to the settings.</summary>
        public void SetLook(float yaw, float pitch)
        {
            Yaw = Mathf.Repeat(yaw, 360f);
            Pitch = Mathf.Clamp(pitch, settings.MinPitch, settings.MaxPitch);
        }

        // How far from origin the camera can move along direction before touching a wall,
        // ignoring the character's own colliders.
        private float FreeDistance(Vector3 origin, Vector3 direction, float maxDistance)
        {
            var count = Physics.SphereCastNonAlloc(origin, settings.CollisionRadius, direction, _hits, maxDistance, settings.CollisionLayers, QueryTriggerInteraction.Ignore);
            var free = maxDistance;

            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];

                // Distance 0 means the sphere already overlaps the collider at the start: not a wall in the way.
                if (hit.distance <= 0f || hit.collider.transform.IsChildOf(target.transform))
                {
                    continue;
                }

                free = Mathf.Min(free, hit.distance);
            }

            return free;
        }

        private Vector3 LimitByWalls(Vector3 origin, Vector3 offset)
        {
            var length = offset.magnitude;
            if (length < 0.0001f)
            {
                return offset;
            }

            var direction = offset / length;
            return direction * FreeDistance(origin, direction, length);
        }

        private void SetBodyHidden(bool hidden)
        {
            if (hidden == _bodyHidden || target == null)
            {
                return;
            }

            if (hidden)
            {
                HideNewBodyRenderers();
            }
            else
            {
                foreach (var pair in _hiddenRenderers)
                {
                    if (pair.Key != null)
                    {
                        pair.Key.shadowCastingMode = pair.Value;
                    }
                }

                _hiddenRenderers.Clear();
            }

            _bodyHidden = hidden;
        }

        /// <summary>
        /// Hides renderers of the body not hidden yet. Collected again while hidden, so a model that replaces its
        /// placeholder, or gear put on later, is hidden too.
        /// </summary>
        private void HideNewBodyRenderers()
        {
            _nextBodyRefresh = Time.unscaledTime + BodyRefreshSeconds;
            foreach (var renderer in target.GetComponentsInChildren<Renderer>())
            {
                if (renderer == null || _hiddenRenderers.ContainsKey(renderer))
                {
                    continue;
                }

                _hiddenRenderers[renderer] = renderer.shadowCastingMode;
                renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        private void RefreshHiddenBody()
        {
            if (_bodyHidden && target != null && Time.unscaledTime >= _nextBodyRefresh)
            {
                HideNewBodyRenderers();
            }
        }

        private void UpdateCursor(bool gameplay)
        {
            if (!settings.LockCursor || _cursorLocked == gameplay)
            {
                return;
            }

            Cursor.lockState = gameplay ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !gameplay;
            _cursorLocked = gameplay;
        }
    }
}
