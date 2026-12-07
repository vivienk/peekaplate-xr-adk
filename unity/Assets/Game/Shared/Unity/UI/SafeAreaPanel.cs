using UnityEngine;

namespace Game.Shared.Unity.UI
{
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class SafeAreaPanel : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            Apply(force: true);
        }

        private void Update()
        {
            Apply(force: false);
        }

        private void Apply(bool force)
        {
            int width = Screen.width;
            int height = Screen.height;

            if (width <= 0 || height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            var screen = new Vector2Int(width, height);

            if (!force && safeArea == _lastSafeArea && screen == _lastScreen)
            {
                return;
            }

            _lastSafeArea = safeArea;
            _lastScreen = screen;
            _rectTransform.anchorMin = new Vector2(
                safeArea.xMin / width,
                safeArea.yMin / height);
            _rectTransform.anchorMax = new Vector2(
                safeArea.xMax / width,
                safeArea.yMax / height);
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
