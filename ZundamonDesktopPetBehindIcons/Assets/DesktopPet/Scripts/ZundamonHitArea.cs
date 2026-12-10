using UnityEngine;

namespace ZundamonDesktopPet
{
    [DisallowMultipleComponent]
    public sealed class ZundamonHitArea : MonoBehaviour
    {
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Camera targetCamera;
        [SerializeField, Range(0.2f, 0.7f)] private float headHeightFraction = 0.43f;
        [SerializeField] private float boundsPadding = 0.08f;

        private Renderer[] _renderers;

        public Bounds WorldBounds { get; private set; }

        private void Awake()
        {
            if (modelRoot == null) modelRoot = transform;
            if (targetCamera == null) targetCamera = Camera.main;
            RefreshRenderers();
        }

        public void RefreshRenderers()
        {
            if (modelRoot == null) modelRoot = transform;
            _renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            RecalculateBounds();
        }

        private void LateUpdate()
        {
            RecalculateBounds();
        }

        private void RecalculateBounds()
        {
            var hasBounds = false;
            var bounds = new Bounds(modelRoot != null ? modelRoot.position : Vector3.zero, Vector3.zero);

            if (_renderers != null)
            {
                for (var i = 0; i < _renderers.Length; i++)
                {
                    var renderer = _renderers[i];
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;

                    if (!hasBounds)
                    {
                        bounds = renderer.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }
            }

            if (hasBounds)
            {
                bounds.Expand(new Vector3(boundsPadding * 2f, boundsPadding * 2f, boundsPadding * 2f));
            }

            WorldBounds = bounds;
        }

        public bool IsCursorOverPet()
        {
            return IsScreenPointOverPet(NativeMouse.GetUnityScreenPosition());
        }

        public bool IsScreenPointOverPet(Vector2 screenPoint)
        {
            if (!TryScreenToPlane(screenPoint, out var world)) return false;
            var b = WorldBounds;
            return world.x >= b.min.x && world.x <= b.max.x &&
                   world.y >= b.min.y && world.y <= b.max.y;
        }

        public bool IsScreenPointOverHead(Vector2 screenPoint)
        {
            if (!TryScreenToPlane(screenPoint, out var world)) return false;

            var b = WorldBounds;
            var headBottom = Mathf.Lerp(b.max.y, b.min.y, headHeightFraction);

            return world.x >= b.min.x && world.x <= b.max.x &&
                   world.y >= headBottom && world.y <= b.max.y;
        }

        public bool TryScreenToPlane(Vector2 screenPoint, out Vector3 worldPoint)
        {
            worldPoint = modelRoot != null ? modelRoot.position : Vector3.zero;
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return false;

            var z = modelRoot != null ? modelRoot.position.z : WorldBounds.center.z;
            var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
            var ray = targetCamera.ScreenPointToRay(screenPoint);

            if (!plane.Raycast(ray, out var enter)) return false;
            worldPoint = ray.GetPoint(enter);
            return true;
        }

        public Vector2 GetScreenCenter()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            return targetCamera.WorldToScreenPoint(WorldBounds.center);
        }

        /// <summary>
        /// Returns the model renderer bounds as a Unity screen-space rectangle.
        /// Unity screen coordinates use bottom-left as the origin.
        /// </summary>
        public Rect GetUnityScreenRect(float paddingPixels = 0f)
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null)
            {
                return new Rect(0f, 0f, Screen.width, Screen.height);
            }

            var b = WorldBounds;
            var z = b.center.z;

            var p0 = targetCamera.WorldToScreenPoint(new Vector3(b.min.x, b.min.y, z));
            var p1 = targetCamera.WorldToScreenPoint(new Vector3(b.max.x, b.min.y, z));
            var p2 = targetCamera.WorldToScreenPoint(new Vector3(b.min.x, b.max.y, z));
            var p3 = targetCamera.WorldToScreenPoint(new Vector3(b.max.x, b.max.y, z));

            var minX = Mathf.Min(p0.x, p1.x, p2.x, p3.x) - paddingPixels;
            var maxX = Mathf.Max(p0.x, p1.x, p2.x, p3.x) + paddingPixels;
            var minY = Mathf.Min(p0.y, p1.y, p2.y, p3.y) - paddingPixels;
            var maxY = Mathf.Max(p0.y, p1.y, p2.y, p3.y) + paddingPixels;

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }
    }
}
