using System;

namespace UnDFight
{
    public enum ChristmasThemeMode
    {
        Enabled = 0,
        Disabled = 1,
        AutoDecember = 2
    }

    /// <summary>
    /// Lightweight seasonal theme evaluator backed by SettingsManager.
    /// Computes whether the Christmas theme is currently active and notifies listeners
    /// whenever SettingsManager.ApplySettings changes the effective state.
    /// </summary>
    public static class SeasonalThemeManager
    {
        private static bool _hasCachedState;
        private static ChristmasThemeMode _effectiveMode = ChristmasThemeMode.Enabled;
        private static bool _lastEffectiveActive = true;

        public static event Action<bool> OnChristmasThemeChanged;

        public static ChristmasThemeMode CurrentMode
        {
            get
            {
                EnsureInitialized();
                return _effectiveMode;
            }
        }

        public static bool IsChristmasActive
        {
            get
            {
                EnsureInitialized();
                return EvaluateMode(_effectiveMode, DateTime.Now.Month);
            }
        }

        public static bool EvaluateMode(ChristmasThemeMode mode, int month)
        {
            return mode switch
            {
                ChristmasThemeMode.Enabled => true,
                ChristmasThemeMode.Disabled => false,
                ChristmasThemeMode.AutoDecember => month == 12,
                _ => true
            };
        }

        public static string FormatModeLabel(ChristmasThemeMode mode)
        {
            return mode switch
            {
                ChristmasThemeMode.Enabled => "ATIVADO",
                ChristmasThemeMode.Disabled => "DESATIVADO",
                ChristmasThemeMode.AutoDecember => "AUTO (DEZ)",
                _ => "ATIVADO"
            };
        }

        public static void SyncFromSettings(GameSettingsData data)
        {
            ChristmasThemeMode mode = data != null ? data.christmasThemeMode : ChristmasThemeMode.Enabled;
            if (!Enum.IsDefined(typeof(ChristmasThemeMode), mode))
            {
                mode = ChristmasThemeMode.Enabled;
            }

            _effectiveMode = mode;
            _lastEffectiveActive = EvaluateMode(mode, DateTime.Now.Month);
            _hasCachedState = true;
        }

        public static void NotifySettingsApplied(GameSettingsData data)
        {
            EnsureInitialized();
            bool prevActive = _lastEffectiveActive;

            ChristmasThemeMode mode = data != null ? data.christmasThemeMode : ChristmasThemeMode.Enabled;
            if (!Enum.IsDefined(typeof(ChristmasThemeMode), mode))
            {
                mode = ChristmasThemeMode.Enabled;
            }

            _effectiveMode = mode;
            bool nextActive = EvaluateMode(mode, DateTime.Now.Month);
            _lastEffectiveActive = nextActive;
            _hasCachedState = true;

            if (nextActive != prevActive)
            {
                OnChristmasThemeChanged?.Invoke(nextActive);
            }
        }

        private static void EnsureInitialized()
        {
            if (_hasCachedState)
            {
                return;
            }

            GameSettingsData current = SettingsManager.Current;
            _effectiveMode = current != null && Enum.IsDefined(typeof(ChristmasThemeMode), current.christmasThemeMode)
                ? current.christmasThemeMode
                : ChristmasThemeMode.Enabled;
            _lastEffectiveActive = EvaluateMode(_effectiveMode, DateTime.Now.Month);
            _hasCachedState = true;
        }
    }
}
