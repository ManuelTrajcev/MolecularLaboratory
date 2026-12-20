using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MolecularLab.Interaction
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class MouseControlCamera : MonoBehaviour
    {
        [Header("Camera Movement")]
        [SerializeField, Min(0.1f)] private float moveSpeed = 3f;
        [SerializeField, Min(0.001f)] private float lookSensitivity = 0.12f;
        [SerializeField, Min(0.1f)] private float movementAcceleration = 20f;
        [SerializeField, Min(0.1f)] private float movementBraking = 30f;
        [SerializeField, Min(1f)] private float sprintMultiplier = 2f;
        [SerializeField, Range(0.05f, 1f)] private float precisionMultiplier = 0.35f;
        [SerializeField] private float minVerticalPosition = 0.6f;
        [SerializeField] private float maxVerticalPosition = 2.4f;
        [SerializeField] private Vector2 horizontalXLimits = new Vector2(-2.35f, 2.35f);
        [SerializeField] private Vector2 horizontalZLimits = new Vector2(-3.7f, 1.6f);

        [Header("Interaction Settings")]
        [SerializeField, Min(0.1f)] private float reachDistance = 20f;
        [SerializeField, Min(0.01f)] private float minHoldDistance = 0.15f;
        [SerializeField, Min(0.01f)] private float maxHoldDistance = 20f;
        [SerializeField, Min(0.01f)] private float scrollDistanceSpeed = 0.35f;
        [SerializeField, Min(0.01f)] private float heldKeyboardMoveSpeed = 3f;
        [SerializeField, Min(1f)] private float heldRotationSpeed = 90f;
        [SerializeField, Min(0f)] private float deleteRayRadius = 0.035f;
        [SerializeField] private LayerMask interactionMask = ~0;
        [SerializeField] private Vector3 heldRoomMin = new Vector3(-2.55f, 0.12f, -3.9f);
        [SerializeField] private Vector3 heldRoomMax = new Vector3(2.55f, 2.6f, 1.8f);

        [Header("Zoom")]
        [SerializeField, Range(10f, 120f)] private float normalFieldOfView = 60f;
        [SerializeField, Range(10f, 80f)] private float zoomFieldOfView = 18f;
        [SerializeField, Min(0.1f)] private float zoomTransitionSpeed = 10f;
        [SerializeField] private bool useCurrentCameraFovAsNormal = true;

        [Header("Crosshair")]
        [SerializeField] private bool showCrosshair = true;
        [SerializeField, Min(4f)] private float crosshairSize = 24f;
        [SerializeField, Min(1f)] private float crosshairThickness = 3f;
        [SerializeField] private Color crosshairColor = new Color(0f, 1f, 0.2f, 0.95f);
        [SerializeField] private Color targetCrosshairColor = new Color(1f, 0.8f, 0.2f, 1f);
        [SerializeField] private Color holdingCrosshairColor = new Color(0.35f, 0.85f, 1f, 1f);
        [SerializeField] private Color placementCrosshairColor = new Color(0.25f, 1f, 0.35f, 1f);
        [SerializeField] private int crosshairSortingOrder = 32000;
        [SerializeField] private string capturePrompt = "Click to control the camera";

        [Header("Debug")]
        [SerializeField] private bool debugLog = false;

        private static Sprite _crosshairSprite;

        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
        private Camera _camera;
        private GameObject _controlOverlay;
        private GameObject _capturePromptPanel;
        private Image _crosshairImage;
        private EventSystem _pointerEventSystem;
        private PointerEventData _pointerEvent;
        private AtomGrabSensor _heldAtom;
        private Collider _reactionChamberTrigger;
        private Collider _smallChamberTrigger;
        private Collider _heldPlacementTrigger;
        private Bounds _heldRoomBounds;
        private Vector3 _holdLocalOffset;
        private Vector3 _heldLocalCentroid;
        private Quaternion _holdRotation;
        private Vector2 _lookAngles;
        private Vector3 _velocity;
        private bool _wasLocked;

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.stickyCursorLock = false;
#endif
            _camera = GetComponent<Camera>();
            if (useCurrentCameraFovAsNormal)
                normalFieldOfView = _camera.fieldOfView;

            var reactionChamber = FindFirstObjectByType<ReactionChamber>();
            if (reactionChamber != null)
                reactionChamber.TryGetComponent(out _reactionChamberTrigger);

            var smallChamber = FindFirstObjectByType<SmallMoleculeChamber>();
            if (smallChamber != null)
                smallChamber.TryGetComponent(out _smallChamberTrigger);

            _heldRoomBounds.SetMinMax(Vector3.Min(heldRoomMin, heldRoomMax), Vector3.Max(heldRoomMin, heldRoomMax));
            CreateControlOverlay();
        }

        private void OnEnable()
        {
            transform.position = ClampCameraPosition(transform.position);
            SetCrosshairVisible(false);
            SetCapturePromptVisible(true);
        }

        private void OnDisable()
        {
            ReleaseCursor();
            _camera.fieldOfView = normalFieldOfView;
            SetCapturePromptVisible(false);
        }

        private void OnDestroy()
        {
            if (_controlOverlay != null)
                Destroy(_controlOverlay);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && isActiveAndEnabled)
                ReleaseCursor();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (!Application.isFocused || keyboard == null || mouse == null)
            {
                ReleaseCursor();
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                ReleaseCursor();
                return;
            }

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            var guidanceClose = LevelManager.Instance != null ? LevelManager.Instance.GuidanceCloseButton : null;
            bool guidanceOpen = guidanceClose != null;
            UpdateZoom(locked && !guidanceOpen && (keyboard.zKey.isPressed || mouse.rightButton.isPressed));
            if (!locked && _wasLocked)
                ClearCapture();

            SetCapturePromptVisible(!locked && !guidanceOpen);
            SetCrosshairVisible(locked && showCrosshair && !guidanceOpen);
            if (guidanceOpen)
            {
                _velocity = Vector3.zero;
                if (locked && mouse.leftButton.wasPressedThisFrame && guidanceClose.IsInteractable())
                    guidanceClose.onClick.Invoke();

                return;
            }

            if (!locked)
            {
                if (mouse.leftButton.wasPressedThisFrame && !HasPointerUI(mouse.position.ReadValue()))
                    Cursor.lockState = CursorLockMode.Locked;

                return;
            }

            if (!_wasLocked)
            {
                Vector3 euler = transform.eulerAngles;
                _lookAngles = new Vector2(euler.y, Mathf.DeltaAngle(0f, euler.x));
                _wasLocked = true;
                Cursor.visible = false;
                UpdateCrosshair(crosshairColor);
                return;
            }

            bool shift = keyboard.shiftKey.isPressed;
            bool fineControl = keyboard.ctrlKey.isPressed;
            float precision = fineControl ? precisionMultiplier : 1f;
            Vector3 movementInput = ReadMovement(keyboard);
            UpdateLook(mouse.delta.ReadValue(), precision);
            UpdateMovement(movementInput, shift, precision);

            if (_heldAtom != null && _heldAtom.IsHeld)
            {
                bool placementPreview = UpdateHold(keyboard, mouse, shift ? movementInput : Vector3.zero,
                    precision, allowPlacementAssist: !shift && !fineControl);
                if (mouse.leftButton.isPressed)
                {
                    UpdateCrosshair(placementPreview ? placementCrosshairColor : holdingCrosshairColor);
                }
                else
                {
                    var held = _heldAtom;
                    _heldAtom = null;
                    held.Release();
                    UpdateCrosshair(crosshairColor);
                }
                return;
            }

            _heldAtom = null;
            UpdateAim(keyboard, mouse);
        }

        private static Vector3 ReadMovement(Keyboard keyboard)
        {
            var movement = new Vector3(
                ReadAxis(keyboard.dKey.isPressed, keyboard.aKey.isPressed),
                ReadAxis(keyboard.spaceKey.isPressed, keyboard.cKey.isPressed),
                ReadAxis(keyboard.wKey.isPressed, keyboard.sKey.isPressed));
            return Vector3.ClampMagnitude(movement, 1f);
        }

        private static int ReadAxis(bool positive, bool negative)
        {
            return (positive ? 1 : 0) - (negative ? 1 : 0);
        }

        private void UpdateLook(Vector2 delta, float precision)
        {
            // Preserve perceived mouse sensitivity as the visible field narrows.
            float fovScale = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad)
                / Mathf.Tan(normalFieldOfView * 0.5f * Mathf.Deg2Rad);
            float sensitivity = lookSensitivity * precision * fovScale;
            _lookAngles.x = Mathf.Repeat(_lookAngles.x + delta.x * sensitivity, 360f);
            _lookAngles.y = Mathf.Clamp(_lookAngles.y - delta.y * sensitivity, -89f, 89f);
            transform.rotation = Quaternion.Euler(_lookAngles.y, _lookAngles.x, 0f);
        }

        private void UpdateMovement(Vector3 input, bool shift, float precision)
        {
            bool movingHeldAtom = shift && _heldAtom != null && _heldAtom.IsHeld;
            if (movingHeldAtom)
            {
                _velocity = Vector3.zero;
                return;
            }

            float speed = moveSpeed * precision * (shift && precision == 1f ? sprintMultiplier : 1f);
            Quaternion heading = Quaternion.Euler(0f, _lookAngles.x, 0f);
            Vector3 target = heading * input * speed;
            float rate = input == Vector3.zero || target.sqrMagnitude < _velocity.sqrMagnitude
                ? movementBraking
                : movementAcceleration;

            _velocity = Vector3.MoveTowards(_velocity, target, rate * Time.deltaTime);
            Vector3 desiredPosition = transform.position + _velocity * Time.deltaTime;
            Vector3 clampedPosition = ClampCameraPosition(desiredPosition);
            transform.position = clampedPosition;
            if (clampedPosition.x != desiredPosition.x) _velocity.x = 0f;
            if (clampedPosition.y != desiredPosition.y) _velocity.y = 0f;
            if (clampedPosition.z != desiredPosition.z) _velocity.z = 0f;
        }

        private Vector3 ClampCameraPosition(Vector3 position)
        {
            position.x = ClampToLimits(position.x, horizontalXLimits);
            position.y = ClampToLimits(position.y, new Vector2(minVerticalPosition, maxVerticalPosition));
            position.z = ClampToLimits(position.z, horizontalZLimits);
            return position;
        }

        private static float ClampToLimits(float value, Vector2 limits)
        {
            return Mathf.Clamp(value, Mathf.Min(limits.x, limits.y), Mathf.Max(limits.x, limits.y));
        }

        private void UpdateZoom(bool zooming)
        {
            float target = zooming ? zoomFieldOfView : normalFieldOfView;
            float blend = 1f - Mathf.Exp(-zoomTransitionSpeed * Time.unscaledDeltaTime);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, target, blend);
        }

        private bool UpdateHold(Keyboard keyboard, Mouse mouse, Vector3 input, float precision, bool allowPlacementAssist)
        {
            int turn = ReadAxis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);
            if (turn != 0)
            {
                Quaternion delta = Quaternion.AngleAxis(turn * heldRotationSpeed * precision * Time.deltaTime, Vector3.up);
                _holdRotation = delta * _holdRotation;
            }

            if (allowPlacementAssist && TryGetPlacementPreview(out var placementPosition))
            {
                _heldAtom.MoveHeld(placementPosition, _holdRotation);
                return true;
            }

            Quaternion cameraRotation = transform.rotation;
            Vector3 movement = new Vector3(input.x, 0f, input.z)
                + Quaternion.Inverse(cameraRotation) * Vector3.up * input.y;
            Vector3 offset = movement * (heldKeyboardMoveSpeed * precision * Time.deltaTime);

            // Input System reports wheel detents in uniform units by default.
            float scroll = Mathf.Clamp(mouse.scroll.ReadValue().y, -3f, 3f);
            offset.z += scroll * scrollDistanceSpeed * precision;

            Vector3 requestedOffset = _holdLocalOffset + offset;

            if (offset.z != 0f)
            {
                float minDepth = Mathf.Max(minHoldDistance, _camera.nearClipPlane + 0.02f);
                float maxDepth = Mathf.Max(minDepth, maxHoldDistance);
                requestedOffset.z = Mathf.Clamp(requestedOffset.z,
                    Mathf.Min(_holdLocalOffset.z, minDepth), Mathf.Max(_holdLocalOffset.z, maxDepth));
            }

            Vector3 position = GetBoundedHoldPosition(requestedOffset);
            if (offset != Vector3.zero)
                _holdLocalOffset = Quaternion.Inverse(cameraRotation) * (position - transform.position);

            _heldAtom.MoveHeld(position, _holdRotation);
            return false;
        }

        private Vector3 GetBoundedHoldPosition(Vector3 localOffset)
        {
            // Keep the grab point within the inner 80 percent of the viewport.
            float halfHeight = localOffset.z * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.8f;
            float halfWidth = halfHeight * _camera.aspect;
            localOffset.x = Mathf.Clamp(localOffset.x, -halfWidth, halfWidth);
            localOffset.y = Mathf.Clamp(localOffset.y, -halfHeight, halfHeight);

            Vector3 cameraPosition = transform.position;
            Vector3 position = cameraPosition + transform.rotation * localOffset;
            if (_heldRoomBounds.Contains(position))
                return position;

            // Shorten the reach along the aim direction to preserve the point on screen.
            Ray inward = new Ray(position, (cameraPosition - position).normalized);
            return _heldRoomBounds.IntersectRay(inward, out float distance)
                ? inward.GetPoint(distance)
                : _heldRoomBounds.ClosestPoint(position);
        }

        private bool TryGetPlacementPreview(out Vector3 position)
        {
            position = default;
            if (_heldPlacementTrigger == null || !_heldPlacementTrigger.enabled ||
                !_heldPlacementTrigger.gameObject.activeInHierarchy ||
                !_heldPlacementTrigger.Raycast(GetCenterRay(), out _, reachDistance))
                return false;

            // Lift the centered preview above the chamber mesh while keeping it inside the trigger.
            Bounds bounds = _heldPlacementTrigger.bounds;
            Vector3 center = bounds.center;
            center.y = Mathf.Lerp(center.y, bounds.max.y, 0.8f);
            position = center - _holdRotation * _heldLocalCentroid;
            return true;
        }

        private void BeginHold(AtomGrabSensor sensor)
        {
            _heldAtom = sensor;
            Vector3 anchor = sensor.transform.position;
            _holdLocalOffset = Quaternion.Inverse(transform.rotation) * (anchor - transform.position);
            _holdRotation = sensor.transform.rotation;
            _heldLocalCentroid = Vector3.zero;

            bool taggedSingleton = sensor.TryGetComponent<MoleculeTag>(out var tag) && tag.Compound != null;
            _heldPlacementTrigger = sensor.IsDraggingWholeMolecule || taggedSingleton
                ? _reactionChamberTrigger
                : _smallChamberTrigger;

            if (sensor.IsDraggingWholeMolecule && sensor.TryGetComponent<Atom>(out var atom))
            {
                // ReactionChamber validates the molecule centroid, which may be far from the grabbed atom.
                var atoms = Molecule.BuildFrom(atom).Atoms;
                Vector3 centroidOffset = Vector3.zero;
                foreach (var member in atoms)
                    centroidOffset += member.transform.position - anchor;

                _heldLocalCentroid = Quaternion.Inverse(_holdRotation) * (centroidOffset / atoms.Count);
            }
        }

        private void UpdateAim(Keyboard keyboard, Mouse mouse)
        {
            if (HasCenteredPointerUI())
            {
                UpdateCrosshair(targetCrosshairColor);
                return;
            }

            var target = FindAimedTarget();
            switch (target)
            {
                case AtomGrabSensor sensor:
                    UpdateCrosshair(targetCrosshairColor);
                    if (keyboard.xKey.wasPressedThisFrame && !sensor.IsHeld &&
                        sensor.TryGetComponent<Atom>(out var atom) && !IsStagedInChamber(atom))
                    {
                        DeleteAtom(atom);
                        return;
                    }

                    if (mouse.leftButton.wasPressedThisFrame && sensor.TryGrab())
                    {
                        BeginHold(sensor);
                        UpdateCrosshair(holdingCrosshairColor);
                    }
                    break;
                case ElementSpawnButton spawnButton:
                    UpdateCrosshair(targetCrosshairColor);
                    if (mouse.leftButton.wasPressedThisFrame)
                        spawnButton.Spawn();
                    break;
                case Button button:
                    UpdateCrosshair(targetCrosshairColor);
                    if (mouse.leftButton.wasPressedThisFrame)
                        button.onClick.Invoke();
                    break;
                default:
                    UpdateCrosshair(crosshairColor);
                    break;
            }
        }

        private Ray GetCenterRay()
        {
            return _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }

        private Behaviour FindAimedTarget()
        {
            Ray ray = GetCenterRay();
            float unobstructedDistance = reachDistance;
            if (Physics.Raycast(ray, out var hit, reachDistance, interactionMask, QueryTriggerInteraction.Ignore))
            {
                var target = GetTarget(hit.collider);
                if (target != null)
                    return target;

                unobstructedDistance = hit.distance;
            }

            // Aim assistance stays in front of the first solid object under the pointer.
            if (deleteRayRadius > 0f &&
                Physics.SphereCast(ray, deleteRayRadius, out hit, unobstructedDistance, interactionMask,
                    QueryTriggerInteraction.Ignore))
            {
                return GetTarget(hit.collider);
            }

            return null;
        }

        private static Behaviour GetTarget(Collider collider)
        {
            var atom = collider.GetComponentInParent<AtomGrabSensor>();
            if (atom != null && atom.isActiveAndEnabled && !atom.IsHeld)
                return atom;

            var spawnButton = collider.GetComponentInParent<ElementSpawnButton>();
            if (spawnButton != null && spawnButton.isActiveAndEnabled)
                return spawnButton;

            var button = collider.GetComponentInParent<Button>();
            return button != null && button.isActiveAndEnabled && button.IsInteractable() ? button : null;
        }

        private bool HasCenteredPointerUI()
        {
            var events = EventSystem.current;
            return events != null &&
                events.currentInputModule is InputSystemUIInputModule module &&
                module.cursorLockBehavior == InputSystemUIInputModule.CursorLockBehavior.ScreenCenter &&
                HasPointerUI(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
        }

        private bool HasPointerUI(Vector2 position)
        {
            var events = EventSystem.current;
            if (events == null || events.currentInputModule == null)
                return false;

            if (_pointerEventSystem != events)
            {
                _pointerEventSystem = events;
                _pointerEvent = new PointerEventData(events);
            }

            _pointerEvent.Reset();
            _pointerEvent.position = position;
            events.RaycastAll(_pointerEvent, _uiHits);
            if (_uiHits.Count == 0 || _uiHits[0].module is not GraphicRaycaster)
                return false;

            var target = _uiHits[0].gameObject;
            return ExecuteEvents.GetEventHandler<IPointerClickHandler>(target) != null
                || ExecuteEvents.GetEventHandler<IPointerDownHandler>(target) != null
                || ExecuteEvents.GetEventHandler<IScrollHandler>(target) != null;
        }

        private void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            ClearCapture();
        }

        private void ClearCapture()
        {
            var held = _heldAtom;
            _heldAtom = null;
            if (held != null && held.IsHeld)
                held.CancelGrab();

            _wasLocked = false;
            _velocity = Vector3.zero;
            Cursor.visible = true;
            SetCrosshairVisible(false);
            SetCapturePromptVisible(true);
        }

        private void UpdateCrosshair(Color color)
        {
            if (_crosshairImage != null && _crosshairImage.color != color)
                _crosshairImage.color = color;
        }

        private void CreateControlOverlay()
        {
            _controlOverlay = new GameObject("Desktop Control Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _controlOverlay.hideFlags = HideFlags.HideInHierarchy;

            var canvas = _controlOverlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = crosshairSortingOrder;
            canvas.pixelPerfect = true;

            var scaler = _controlOverlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            EnsureCapturePrompt(_controlOverlay.transform);

            var imageObject = new GameObject("Crosshair Ring", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(_controlOverlay.transform, false);

            var rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(crosshairSize, crosshairSize);

            _crosshairImage = imageObject.GetComponent<Image>();
            _crosshairImage.sprite = GetCrosshairSprite();
            _crosshairImage.type = Image.Type.Simple;
            _crosshairImage.color = crosshairColor;
            _crosshairImage.raycastTarget = false;
        }

        private void EnsureCapturePrompt(Transform canvas)
        {
            if (string.IsNullOrWhiteSpace(capturePrompt))
                return;

            _capturePromptPanel = new GameObject("Cursor Capture Prompt", typeof(RectTransform), typeof(Image));
            _capturePromptPanel.transform.SetParent(canvas, false);
            var panel = _capturePromptPanel.GetComponent<RectTransform>();
            panel.sizeDelta = new Vector2(340f, 50f);
            var background = _capturePromptPanel.GetComponent<Image>();
            background.color = new Color(0.035f, 0.07f, 0.09f, 0.94f);
            background.raycastTarget = false;

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(panel, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 4f);
            rect.offsetMax = new Vector2(-12f, -4f);
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = capturePrompt;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 19f;
            label.raycastTarget = false;
        }

        private void SetCrosshairVisible(bool visible)
        {
            if (_crosshairImage != null && _crosshairImage.gameObject.activeSelf != visible)
                _crosshairImage.gameObject.SetActive(visible);
        }

        private void SetCapturePromptVisible(bool visible)
        {
            if (_capturePromptPanel != null && _capturePromptPanel.activeSelf != visible)
                _capturePromptPanel.SetActive(visible);
        }

        private static bool IsStagedInChamber(Atom atom)
        {
            var bigChamber = FindFirstObjectByType<ReactionChamber>();
            if (bigChamber != null && bigChamber.IsAtomStaged(atom))
                return true;

            var smallChamber = FindFirstObjectByType<SmallMoleculeChamber>();
            return smallChamber != null && smallChamber.IsAtomStaged(atom);
        }

        private void DeleteAtom(Atom atom)
        {
            var bonds = new List<Bond>(atom.Bonds);
            for (int i = 0; i < bonds.Count; i++)
            {
                if (bonds[i] != null)
                    bonds[i].BreakImmediately();
            }

            if (debugLog) Debug.Log($"[MousePC] Deleted {atom.name}.", atom);
            Destroy(atom.gameObject);
        }

        private Sprite GetCrosshairSprite()
        {
            if (_crosshairSprite != null)
                return _crosshairSprite;

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Runtime_DesktopMouseCrosshair",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float center = (size - 1) * 0.5f;
            float radius = size * 0.32f;
            float halfThickness = Mathf.Clamp(crosshairThickness / Mathf.Max(1f, crosshairSize) * size * 0.5f, 1.5f, 8f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float edgeAlpha = 1f - Mathf.Clamp01(Mathf.Abs(distance - radius) - halfThickness + 1f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, edgeAlpha));
                }
            }

            texture.Apply(false, true);
            _crosshairSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return _crosshairSprite;
        }
    }
}
