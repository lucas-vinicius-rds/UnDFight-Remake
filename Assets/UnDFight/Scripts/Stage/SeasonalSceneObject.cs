using UnityEngine;

namespace UnDFight
{
    /// <summary>
    /// Attached to ChristmasTheme_Root in every scene.
    /// Automatically toggles the seasonal decoration root at scene load and live when
    /// SeasonalThemeManager.OnChristmasThemeChanged fires.
    /// Kept subscribed across inactive states until OnDestroy so re-enabling in Options revives the root immediately.
    /// </summary>
    public class SeasonalSceneObject : MonoBehaviour
    {
        private bool _subscribed;

        private void Awake()
        {
            EnsureSubscribed();
            RefreshFromThemeManager();
        }

        private void OnEnable()
        {
            EnsureSubscribed();
            RefreshFromThemeManager();
        }

        private void OnDestroy()
        {
            if (_subscribed)
            {
                SeasonalThemeManager.OnChristmasThemeChanged -= HandleChristmasThemeChanged;
                _subscribed = false;
            }
        }

        public void RefreshFromThemeManager()
        {
            ApplyThemeState(SeasonalThemeManager.IsChristmasActive);
        }

        public void ApplyThemeState(bool isChristmasActive)
        {
            if (gameObject.activeSelf != isChristmasActive)
            {
                gameObject.SetActive(isChristmasActive);
            }
        }

        private void EnsureSubscribed()
        {
            if (!_subscribed)
            {
                SeasonalThemeManager.OnChristmasThemeChanged += HandleChristmasThemeChanged;
                _subscribed = true;
            }
        }

        private void HandleChristmasThemeChanged(bool isChristmasActive)
        {
            if (this == null || gameObject == null)
            {
                return;
            }

            ApplyThemeState(isChristmasActive);
        }
    }
}
