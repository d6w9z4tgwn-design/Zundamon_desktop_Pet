using UnityEngine;

namespace ZundamonDesktopPet
{
    [DisallowMultipleComponent]
    public sealed class ZundamonDragController : MonoBehaviour
    {
        [SerializeField] private Transform modelRoot;
        [SerializeField] private ZundamonHitArea hitArea;
        [SerializeField] private bool keepAnchorInsideScreen = true;
        [SerializeField] private float screenMarginPixels = 36f;

        private readonly EdgeButton _leftButton = new EdgeButton();
        private bool _dragging;
        private Vector3 _dragOffset;
        private Vector3 _previousPosition;
        private Vector3 _worldVelocity;

        public bool IsDragging => _dragging;
        public Vector3 WorldVelocity => _worldVelocity;

        private void Awake()
        {
            if (modelRoot == null) modelRoot = transform;
            if (hitArea == null) hitArea = GetComponent<ZundamonHitArea>();
            _previousPosition = modelRoot.position;
        }

        private void Update()
        {
            var dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            var leftDown = NativeMouse.IsDown(NativeMouse.VkLeftButton);
            var mouse = NativeMouse.GetUnityScreenPosition();

            if (_leftButton.Rising(leftDown)) BeginDrag(mouse);
            if (_dragging && leftDown) ContinueDrag(mouse);
            if (_leftButton.Falling(leftDown)) _dragging = false;

            var rawVelocity = (modelRoot.position - _previousPosition) / dt;
            var alpha = 1f - Mathf.Exp(-dt * 12f);
            _worldVelocity = Vector3.Lerp(_worldVelocity, rawVelocity, alpha);
            _previousPosition = modelRoot.position;
        }

        private void BeginDrag(Vector2 mouse)
        {
            // Desktop icon gets priority when it visually overlaps the pet.
            if (!DesktopInteractionState.CanStartPetInteraction)
            {
                _dragging = false;
                return;
            }

            if (hitArea == null || !hitArea.IsScreenPointOverPet(mouse))
            {
                _dragging = false;
                return;
            }

            if (!hitArea.TryScreenToPlane(mouse, out var world)) return;
            _dragOffset = modelRoot.position - world;
            _dragging = true;
        }

        private void ContinueDrag(Vector2 mouse)
        {
            if (!hitArea.TryScreenToPlane(mouse, out var world)) return;

            var next = world + _dragOffset;
            if (keepAnchorInsideScreen) next = ClampAnchorToScreen(next);
            modelRoot.position = next;
        }

        private Vector3 ClampAnchorToScreen(Vector3 worldPosition)
        {
            var camera = Camera.main;
            if (camera == null) return worldPosition;

            var screen = camera.WorldToScreenPoint(worldPosition);
            screen.x = Mathf.Clamp(screen.x, screenMarginPixels, Screen.width - screenMarginPixels);
            screen.y = Mathf.Clamp(screen.y, screenMarginPixels, Screen.height - screenMarginPixels);

            var distance = Mathf.Abs(worldPosition.z - camera.transform.position.z);
            screen.z = distance;

            var clamped = camera.ScreenToWorldPoint(screen);
            clamped.z = worldPosition.z;
            return clamped;
        }
    }
}
