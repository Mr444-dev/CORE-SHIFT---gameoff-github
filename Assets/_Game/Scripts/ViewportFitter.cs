using UnityEngine;

namespace CoreShift
{
    [DisallowMultipleComponent]
    public sealed class ViewportFitter : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField, Min(1f)] private float logicalWidth = 32f;
        [SerializeField, Min(1f)] private float logicalHeight = 18f;

        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;

        public Camera TargetCamera => targetCamera;

        public void Configure(Camera cameraToFit, float width, float height)
        {
            targetCamera = cameraToFit;
            logicalWidth = width;
            logicalHeight = height;
            Apply(true);
        }

        private void Awake()
        {
            if (targetCamera == null)
                targetCamera = GetComponent<Camera>();

            Apply(true);
        }

        private void LateUpdate()
        {
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
                Apply(true);
        }

        public bool ContainsScreenPoint(Vector2 point)
        {
            return targetCamera != null && targetCamera.pixelRect.Contains(point);
        }

        public Vector2 ScreenToWorld(Vector2 point)
        {
            if (targetCamera == null)
                return Vector2.zero;

            float distanceToPlane = Mathf.Abs(targetCamera.transform.position.z);
            Vector3 world = targetCamera.ScreenToWorldPoint(new Vector3(point.x, point.y, distanceToPlane));
            return new Vector2(world.x, world.y);
        }

        private void Apply(bool force)
        {
            if (targetCamera == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            if (!force && Screen.width == lastScreenWidth && Screen.height == lastScreenHeight)
                return;

            targetCamera.orthographic = true;
            targetCamera.orthographicSize = logicalHeight * 0.5f;

            float targetAspect = logicalWidth / logicalHeight;
            float screenAspect = (float)Screen.width / Screen.height;
            Rect viewport = new Rect(0f, 0f, 1f, 1f);

            if (screenAspect > targetAspect)
            {
                viewport.width = targetAspect / screenAspect;
                viewport.x = (1f - viewport.width) * 0.5f;
            }
            else
            {
                viewport.height = screenAspect / targetAspect;
                viewport.y = (1f - viewport.height) * 0.5f;
            }

            targetCamera.rect = viewport;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
        }
    }
}
