using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace UnDFight
{
    /// <summary>
    /// MKX-styled in-fight Pause Menu (Esc / Gamepad Start), automatic MatchOver post-fight menu
    /// (both standard modes and Arcade Tower intermediate victory / champion / defeat panels),
    /// and shared Options modal inside combat scenes.
    /// </summary>
    public class FightMenuController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private FightSimulation simulation;
        [SerializeField] private MatchManager matchManager;
        [SerializeField] private CombatVfxController vfxController;
        [SerializeField] private Sprite whiteSprite;
        [SerializeField] private Sprite undfEmblemSprite;
        [SerializeField] private Sprite diamondSprite;

        [Header("UI Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private MenuNavigationGroup pauseNavigation;
        [SerializeField] private GameObject matchOverPanel;
        [SerializeField] private MenuNavigationGroup matchOverNavigation;
        [SerializeField] private TextMeshProUGUI matchOverTitleText;
        [SerializeField] private TextMeshProUGUI matchOverSubtitleText;
        [SerializeField] private UnityEngine.UI.Image matchOverTopAccent;
        [SerializeField] private OptionsPanelController optionsPanel;

        private readonly List<UnityEngine.UI.Button> _pauseButtons = new List<UnityEngine.UI.Button>();
        private RectTransform _pauseBoxRect;
        private TextMeshProUGUI _hitboxButtonLabel;
        private bool _isPaused;
        private int _escCooldownFrames;
        private Sprite _runtimeFallbackSprite;

        // Dynamic Arcade Tower post-fight modal
        private GameObject _towerMatchOverPanel;
        private RectTransform _towerMatchOverBox;
        private UnityEngine.UI.Image _towerTopAccent;
        private TextMeshProUGUI _towerTitleText;
        private TextMeshProUGUI _towerSubtitleText;
        private Transform _towerBodyContainer;
        private GameObject _towerUnlockBanner;
        private TextMeshProUGUI _towerUnlockBannerText;
        private Transform _towerButtonsContainer;
        private MenuNavigationGroup _towerMatchOverNavigation;

        public bool IsPaused => _isPaused;
        public bool IsPauseOpen => pausePanel != null && pausePanel.activeSelf;
        public bool IsOptionsOpen => optionsPanel != null && optionsPanel.IsOpen;
        public bool IsStandardMatchOverOpen => matchOverPanel != null && matchOverPanel.activeSelf;
        public bool IsMatchOverMenuOpen =>
            (matchOverPanel != null && matchOverPanel.activeSelf) ||
            (_towerMatchOverPanel != null && _towerMatchOverPanel.activeSelf);
        public bool IsTowerMatchOverOpen => _towerMatchOverPanel != null && _towerMatchOverPanel.activeSelf;
        public bool IsAnyModalOpen => IsPaused || IsPauseOpen || IsOptionsOpen || IsMatchOverMenuOpen || IsTowerMatchOverOpen;
        public string StandardMatchOverTitle => matchOverTitleText != null ? matchOverTitleText.text : string.Empty;
        public string StandardMatchOverSubtitle => matchOverSubtitleText != null ? matchOverSubtitleText.text : string.Empty;
        public string TowerMatchOverTitle => _towerTitleText != null ? _towerTitleText.text : string.Empty;
        public bool IsBossUnlockBannerVisible => _towerUnlockBanner != null && _towerUnlockBanner.activeSelf;
        public string TowerUnlockBannerText => _towerUnlockBannerText != null ? _towerUnlockBannerText.text : string.Empty;

        private void Awake()
        {
            if (simulation == null) simulation = FindAnyObjectByType<FightSimulation>();
            if (matchManager == null) matchManager = FindAnyObjectByType<MatchManager>();
            if (vfxController == null) vfxController = FindAnyObjectByType<CombatVfxController>();

            if (transform.Find("PausePanel") == null && whiteSprite != null)
            {
                BuildUI(transform, whiteSprite);
            }
            else
            {
                BindExistingPanels();
            }

            SetPauseMenuVisible(false);
            SetMatchOverMenuVisible(false);
            if (optionsPanel != null)
            {
                optionsPanel.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (matchManager != null)
            {
                matchManager.OnMatchStateChanged -= HandleMatchStateChanged;
                matchManager.OnMatchStateChanged += HandleMatchStateChanged;
            }
        }

        private void OnDisable()
        {
            if (matchManager != null)
            {
                matchManager.OnMatchStateChanged -= HandleMatchStateChanged;
            }
        }

        public void Configure(FightSimulation sim, MatchManager mm, CombatVfxController vfx, Sprite sprite)
        {
            simulation = sim;
            matchManager = mm;
            vfxController = vfx;
            whiteSprite = sprite;
        }

        public void ConfigureThemeSprites(Sprite emblem, Sprite diamond = null)
        {
            if (emblem != null) undfEmblemSprite = emblem;
            if (diamond != null) diamondSprite = diamond;
        }

        public void BuildUI(Transform canvasRoot, Sprite sprite)
        {
            whiteSprite = sprite;

            for (int i = canvasRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = canvasRoot.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
            _towerMatchOverPanel = null;

            // Pause Panel (Matte Graphite + Official UnDF Palette + Logo_UnDF_Emblem)
            RectTransform pauseOverlay = MenuUiFactory.CreatePanel("PausePanel", canvasRoot, new Color(0.027f, 0.039f, 0.059f, 0.76f), whiteSprite, raycastTarget: true);
            MenuUiFactory.StretchFull(pauseOverlay, 0f, 0f, 0f, 0f);
            pausePanel = pauseOverlay.gameObject;

            RectTransform pauseBox = MenuUiFactory.CreatePanel("PauseBox", pauseOverlay, MenuUiFactory.ObsidianBg, whiteSprite, raycastTarget: true);
            pauseBox.anchorMin = new Vector2(0.5f, 0.5f);
            pauseBox.anchorMax = new Vector2(0.5f, 0.5f);
            pauseBox.pivot = new Vector2(0.5f, 0.5f);
            pauseBox.sizeDelta = new Vector2(580f, 650f);
            MenuUiFactory.AddBorder(pauseBox, MenuUiFactory.SlateBorderDark, whiteSprite, 2f);

            RectTransform pauseTop = MenuUiFactory.CreatePanel("PauseAccent", pauseBox, MenuUiFactory.UnDFBlue, whiteSprite);
            pauseTop.anchorMin = new Vector2(0f, 1f);
            pauseTop.anchorMax = new Vector2(1f, 1f);
            pauseTop.pivot = new Vector2(0.5f, 1f);
            pauseTop.sizeDelta = new Vector2(0f, 3.5f);

            if (undfEmblemSprite != null)
            {
                var pEmb = new GameObject("PauseEmblem", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                pEmb.transform.SetParent(pauseBox, false);
                var pEmbRt = (RectTransform)pEmb.transform;
                pEmbRt.anchorMin = new Vector2(0.5f, 1f);
                pEmbRt.anchorMax = new Vector2(0.5f, 1f);
                pEmbRt.pivot = new Vector2(0.5f, 1f);
                pEmbRt.anchoredPosition = new Vector2(-132f, -24f);
                pEmbRt.sizeDelta = new Vector2(58f, 34f);
                var img = pEmb.GetComponent<UnityEngine.UI.Image>();
                img.sprite = undfEmblemSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            TextMeshProUGUI pauseTitle = MenuUiFactory.CreateText("PauseTitle", pauseBox, "PAUSADO", 38f, FontStyles.Bold, TextAlignmentOptions.Center, MenuUiFactory.TextActive, characterSpacing: 8f);
            pauseTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            pauseTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            pauseTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            pauseTitle.rectTransform.anchoredPosition = new Vector2(undfEmblemSprite != null ? 24f : 0f, -18f);
            pauseTitle.rectTransform.sizeDelta = new Vector2(-40f, 52f);

            pauseNavigation = pauseBox.gameObject.AddComponent<MenuNavigationGroup>();
            string[] pauseLabels =
            {
                "CONTINUAR",
                "REINICIAR LUTA",
                "HITBOXES (F1): OFF",
                "CONFIGURAÇÕES",
                "TROCAR MAPA",
                "TROCAR PERSONAGENS",
                "MENU PRINCIPAL"
            };

            for (int i = 0; i < pauseLabels.Length; i++)
            {
                MenuItemEntry entry = MenuUiFactory.CreateMenuButton($"PauseBtn_{i}", pauseBox, pauseLabels[i], whiteSprite, 22f, TextAlignmentOptions.Center, characterSpacing: 5f);
                RectTransform rt = entry.Button.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -96f - i * 72f);
                rt.sizeDelta = new Vector2(476f, 58f);
                pauseNavigation.AddItem(entry);
            }

            // MatchOver Post-Fight Modal (Fullscreen matte dimmer + centered box with internal winner header)
            RectTransform moOverlay = MenuUiFactory.CreatePanel(
                "MatchOverPanel",
                canvasRoot,
                new Color(0.027f, 0.039f, 0.059f, 0.70f),
                whiteSprite,
                raycastTarget: true);
            MenuUiFactory.StretchFull(moOverlay, 0f, 0f, 0f, 0f);
            matchOverPanel = moOverlay.gameObject;

            RectTransform moBox = MenuUiFactory.CreatePanel("MatchOverBox", moOverlay, MenuUiFactory.ObsidianBg, whiteSprite, raycastTarget: true);
            moBox.anchorMin = new Vector2(0.5f, 0.5f);
            moBox.anchorMax = new Vector2(0.5f, 0.5f);
            moBox.pivot = new Vector2(0.5f, 0.5f);
            moBox.anchoredPosition = Vector2.zero;
            moBox.sizeDelta = new Vector2(560f, 474f);
            MenuUiFactory.AddBorder(moBox, MenuUiFactory.SlateBorderDark, whiteSprite, 2f);

            RectTransform moLine = MenuUiFactory.CreatePanel("MOAccent", moBox, MenuUiFactory.UnDFBlue, whiteSprite);
            moLine.anchorMin = new Vector2(0f, 1f);
            moLine.anchorMax = new Vector2(1f, 1f);
            moLine.pivot = new Vector2(0.5f, 1f);
            moLine.sizeDelta = new Vector2(0f, 3.5f);
            matchOverTopAccent = moLine.GetComponent<UnityEngine.UI.Image>();

            if (undfEmblemSprite != null)
            {
                var moEmb = new GameObject("MatchOverEmblem", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                moEmb.transform.SetParent(moBox, false);
                var moEmbRt = (RectTransform)moEmb.transform;
                moEmbRt.anchorMin = new Vector2(0.5f, 1f);
                moEmbRt.anchorMax = new Vector2(0.5f, 1f);
                moEmbRt.pivot = new Vector2(0.5f, 1f);
                moEmbRt.anchoredPosition = new Vector2(0f, -16f);
                moEmbRt.sizeDelta = new Vector2(54f, 32f);
                var img = moEmb.GetComponent<UnityEngine.UI.Image>();
                img.sprite = undfEmblemSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            float titleTopY = undfEmblemSprite != null ? -54f : -26f;
            matchOverTitleText = MenuUiFactory.CreateText(
                "MatchOverTitle",
                moBox,
                "FIM DE LUTA",
                32f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                MenuUiFactory.TextActive,
                characterSpacing: 5f);
            matchOverTitleText.enableAutoSizing = true;
            matchOverTitleText.fontSizeMin = 20f;
            matchOverTitleText.fontSizeMax = 32f;
            matchOverTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            matchOverTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            matchOverTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            matchOverTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            matchOverTitleText.rectTransform.anchoredPosition = new Vector2(0f, titleTopY);
            matchOverTitleText.rectTransform.sizeDelta = new Vector2(-48f, 44f);

            matchOverSubtitleText = MenuUiFactory.CreateText(
                "MatchOverSubtitle",
                moBox,
                "2 - 0  \u2022  VS CPU",
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                MenuUiFactory.TextSubtitle,
                characterSpacing: 2.8f);
            matchOverSubtitleText.enableAutoSizing = true;
            matchOverSubtitleText.fontSizeMin = 11.5f;
            matchOverSubtitleText.fontSizeMax = 15f;
            matchOverSubtitleText.textWrappingMode = TextWrappingModes.NoWrap;
            matchOverSubtitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            matchOverSubtitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            matchOverSubtitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            matchOverSubtitleText.rectTransform.anchoredPosition = new Vector2(0f, titleTopY - 46f);
            matchOverSubtitleText.rectTransform.sizeDelta = new Vector2(-48f, 26f);

            RectTransform moDivider = MenuUiFactory.CreatePanel("MODivider", moBox, MenuUiFactory.SlateBorderDark, whiteSprite);
            moDivider.anchorMin = new Vector2(0f, 1f);
            moDivider.anchorMax = new Vector2(1f, 1f);
            moDivider.pivot = new Vector2(0.5f, 1f);
            moDivider.anchoredPosition = new Vector2(0f, titleTopY - 82f);
            moDivider.sizeDelta = new Vector2(-72f, 1.5f);

            matchOverNavigation = moBox.gameObject.AddComponent<MenuNavigationGroup>();
            string[] moLabels =
            {
                "REVANCHE",
                "TROCAR MAPA",
                "TROCAR PERSONAGENS",
                "MENU PRINCIPAL"
            };

            float moStartY = titleTopY - 106f;
            for (int i = 0; i < moLabels.Length; i++)
            {
                MenuItemEntry entry = MenuUiFactory.CreateMenuButton($"MatchOverBtn_{i}", moBox, moLabels[i], whiteSprite, 21f, TextAlignmentOptions.Center, characterSpacing: 5f);
                RectTransform rt = entry.Button.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, moStartY - i * 70f);
                rt.sizeDelta = new Vector2(464f, 58f);
                matchOverNavigation.AddItem(entry);
            }

            // Shared Options Modal (Matte UnDF)
            var optGo = new GameObject("OptionsPanel", typeof(RectTransform));
            optGo.transform.SetParent(canvasRoot, false);
            optionsPanel = optGo.AddComponent<OptionsPanelController>();
            optionsPanel.SetWhiteSprite(whiteSprite);
            optionsPanel.BuildUI(whiteSprite);
            optGo.SetActive(false);

            BindExistingPanels();
        }

        private void BindExistingPanels()
        {
            if (pauseNavigation != null)
            {
                _pauseBoxRect = pauseNavigation.GetComponent<RectTransform>();
                _pauseButtons.Clear();
                var btns = pauseNavigation.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                for (int i = 0; i < btns.Length; i++)
                {
                    _pauseButtons.Add(btns[i]);
                }
                ConfigurePauseMenuForCurrentMode();
            }

            if (matchOverPanel != null)
            {
                Transform moBoxTr = matchOverPanel.transform.Find("MatchOverBox") ?? matchOverPanel.transform;
                if (matchOverTitleText == null) matchOverTitleText = moBoxTr.Find("MatchOverTitle")?.GetComponent<TextMeshProUGUI>();
                if (matchOverSubtitleText == null) matchOverSubtitleText = moBoxTr.Find("MatchOverSubtitle")?.GetComponent<TextMeshProUGUI>();
                if (matchOverTopAccent == null) matchOverTopAccent = moBoxTr.Find("MOAccent")?.GetComponent<UnityEngine.UI.Image>();
            }

            if (matchOverNavigation != null)
            {
                var btns = matchOverNavigation.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                matchOverNavigation.ClearItems();
                for (int i = 0; i < btns.Length; i++)
                {
                    int idx = i;
                    matchOverNavigation.AddItem(BuildMenuItem(btns[i], () => ExecuteMatchOverAction(idx)));
                }
            }

            if (optionsPanel != null)
            {
                optionsPanel.OnClosed -= HandleOptionsClosed;
                optionsPanel.OnClosed += HandleOptionsClosed;
            }
        }

        private void ConfigurePauseMenuForCurrentMode()
        {
            if (pauseNavigation == null || _pauseButtons.Count == 0)
            {
                return;
            }

            bool isTower = GameSessionState.CurrentMode == GameMode.ArcadeTower;
            pauseNavigation.ClearItems();
            _hitboxButtonLabel = null;

            int visibleSlot = 0;
            for (int i = 0; i < _pauseButtons.Count; i++)
            {
                UnityEngine.UI.Button btn = _pauseButtons[i];
                if (btn == null) continue;

                // In Arcade Tower, hide "Trocar Personagens" (slot 5) and repurpose "Trocar Mapa" (slot 4) into "ABANDONAR TORRE"
                bool visible = !(isTower && i == 5);
                btn.gameObject.SetActive(visible);
                if (!visible)
                {
                    continue;
                }

                var label = btn.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (i == 2)
                {
                    _hitboxButtonLabel = label;
                }
                else if (i == 4 && label != null)
                {
                    label.text = isTower ? "ABANDONAR TORRE" : "TROCAR MAPA";
                }
                else if (i == 5 && label != null)
                {
                    label.text = "TROCAR PERSONAGENS";
                }

                RectTransform rt = btn.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(0f, -96f - visibleSlot * 72f);
                }

                int capturedOriginalIdx = i;
                pauseNavigation.AddItem(BuildMenuItem(btn, () => ExecutePauseAction(capturedOriginalIdx)));
                visibleSlot++;
            }

            if (_pauseBoxRect != null)
            {
                _pauseBoxRect.sizeDelta = new Vector2(580f, isTower ? 568f : 640f);
            }

            pauseNavigation.OnCancel = () => SetPaused(false);
        }

        private static MenuItemEntry BuildMenuItem(UnityEngine.UI.Button btn, System.Action onSubmit)
        {
            return new MenuItemEntry
            {
                Button = btn,
                Background = btn.GetComponent<UnityEngine.UI.Image>(),
                AccentBar = btn.transform.Find("AccentBar")?.GetComponent<UnityEngine.UI.Image>(),
                AccentGlow = btn.transform.Find("AccentGlow")?.GetComponent<UnityEngine.UI.Image>(),
                Label = btn.transform.Find("Label")?.GetComponent<TextMeshProUGUI>(),
                OnSubmit = onSubmit
            };
        }

        private void Update()
        {
            if (_escCooldownFrames > 0)
            {
                _escCooldownFrames--;
                return;
            }

            if (optionsPanel != null && optionsPanel.IsOpen)
            {
                return;
            }

            if (IsPauseInputPressed())
            {
                if (matchManager == null || matchManager.Phase != MatchPhase.MatchOver)
                {
                    SetPaused(!_isPaused);
                }
            }
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            simulation?.SetPaused(paused);
            if (paused)
            {
                ConfigurePauseMenuForCurrentMode();
            }
            RefreshHitboxLabel();
            SetPauseMenuVisible(paused);
            if (paused)
            {
                pauseNavigation?.SetSelectedIndex(0);
                pauseNavigation?.SetInputLocked(false);
            }
        }

        public void OpenOptionsFromPause()
        {
            if (optionsPanel == null) return;
            pauseNavigation?.SetInputLocked(true);
            optionsPanel.Open();
        }

        private void HandleOptionsClosed()
        {
            _escCooldownFrames = 2;
            pauseNavigation?.SetInputLocked(false);
            RefreshHitboxLabel();
        }

        public void HandleMatchStateChanged(MatchManager manager)
        {
            bool showMatchOver = manager != null && manager.Phase == MatchPhase.MatchOver;
            if (!showMatchOver)
            {
                SetMatchOverMenuVisible(false);
                return;
            }

            if (GameSessionState.CurrentMode == GameMode.ArcadeTower && GameSessionState.ActiveTowerRun != null)
            {
                if (matchOverPanel != null) matchOverPanel.SetActive(false);
                ShowTowerMatchOverPanel(manager, GameSessionState.ActiveTowerRun);
            }
            else
            {
                if (_towerMatchOverPanel != null) _towerMatchOverPanel.SetActive(false);
                PopulateStandardMatchOverHeader(manager);
                if (matchOverPanel != null) matchOverPanel.SetActive(true);
                matchOverNavigation?.SetSelectedIndex(0);
            }
        }

        private void PopulateStandardMatchOverHeader(MatchManager manager)
        {
            if (manager == null)
            {
                return;
            }

            string winnerTitle;
            Color accentColor = MenuUiFactory.UnDFBlue;
            if (manager.WinnerPlayerIndex == 0)
            {
                string p1Name = ResolveFighterDisplayName(0);
                winnerTitle = $"VITÓRIA DE {p1Name}";
                accentColor = MenuUiFactory.UnDFBlue;
            }
            else if (manager.WinnerPlayerIndex == 1)
            {
                string p2Name = ResolveFighterDisplayName(1);
                winnerTitle = $"VITÓRIA DE {p2Name}";
                accentColor = MenuUiFactory.UnDFBlue;
            }
            else
            {
                winnerTitle = "EMPATE";
                accentColor = MenuUiFactory.SlateBorderLight;
            }

            string modeLabel = GameSessionState.CurrentMode switch
            {
                GameMode.VersusCpu => "VS CPU",
                GameMode.Training => "TREINO",
                _ => "VS JOGADOR"
            };

            string stageLabel = ResolveCurrentStageDisplayLabel();
            string subtitle = string.IsNullOrEmpty(stageLabel)
                ? $"{manager.P1RoundsWon} - {manager.P2RoundsWon}  \u2022  {modeLabel}"
                : $"{manager.P1RoundsWon} - {manager.P2RoundsWon}  \u2022  {modeLabel}  \u2022  {stageLabel}";

            if (matchOverTitleText != null)
            {
                matchOverTitleText.text = winnerTitle;
                matchOverTitleText.color = MenuUiFactory.TextActive;
            }
            if (matchOverSubtitleText != null)
            {
                matchOverSubtitleText.text = subtitle;
                matchOverSubtitleText.color = MenuUiFactory.TextSubtitle;
            }
            if (matchOverTopAccent != null)
            {
                matchOverTopAccent.color = accentColor;
            }
        }

        private string ResolveFighterDisplayName(int playerIndex)
        {
            FighterController fighter = simulation != null
                ? (playerIndex == 0 ? simulation.Fighter1 : simulation.Fighter2)
                : null;
            if (fighter != null && fighter.Data != null && !string.IsNullOrWhiteSpace(fighter.Data.fighterName))
            {
                return fighter.Data.fighterName.ToUpperInvariant();
            }

            FighterData sessionFighter = playerIndex == 0
                ? GameSessionState.SelectedFighterP1
                : GameSessionState.SelectedFighterP2;
            if (sessionFighter != null && !string.IsNullOrWhiteSpace(sessionFighter.fighterName))
            {
                return sessionFighter.fighterName.ToUpperInvariant();
            }

            return playerIndex == 0 ? "JOGADOR 1" : "JOGADOR 2";
        }

        private static string ResolveCurrentStageDisplayLabel()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName))
            {
                sceneName = GameSessionState.SelectedStageSceneName;
            }

            return sceneName switch
            {
                "Arena_Favela" => "FAVELA CARIOCA",
                "Arena_UnDF" => "FRENTE DA UnDF",
                "Arena_Cadeia" => "BLOCO DE CELAS",
                "Training" => "SALA DE TREINO",
                _ => string.Empty
            };
        }

        private void ShowTowerMatchOverPanel(MatchManager manager, ArcadeTowerRun run)
        {
            EnsureTowerMatchOverPanel();
            if (_towerMatchOverPanel == null)
            {
                return;
            }

            bool playerWon = manager.WinnerPlayerIndex == 0;
            bool isBossMatch = run.IsCurrentMatchBoss || !run.HasNextMatch;

            if (playerWon && isBossMatch)
            {
                // Ensures boss victory & unlock are recorded exactly once
                manager.TryRecordTowerBossVictoryIfNeeded();
                PopulateTowerChampionPanel(run);
            }
            else if (playerWon)
            {
                PopulateTowerIntermediateVictoryPanel(run);
            }
            else
            {
                PopulateTowerDefeatPanel(run);
            }

            _towerMatchOverPanel.SetActive(true);
            _towerMatchOverNavigation?.SetSelectedIndex(0, notifyAudio: false);
            _towerMatchOverNavigation?.SetInputLocked(false);
        }

        private void EnsureTowerMatchOverPanel()
        {
            if (_towerMatchOverPanel != null)
            {
                return;
            }

            Sprite sprite = ResolveWhiteSprite();
            RectTransform overlay = MenuUiFactory.CreatePanel(
                "TowerMatchOverPanel",
                transform,
                new Color(0.027f, 0.039f, 0.059f, 0.76f),
                sprite,
                raycastTarget: true);
            MenuUiFactory.StretchFull(overlay, 0f, 0f, 0f, 0f);
            _towerMatchOverPanel = overlay.gameObject;

            _towerMatchOverBox = MenuUiFactory.CreatePanel("TowerBox", overlay, MenuUiFactory.ObsidianBg, sprite, raycastTarget: true);
            _towerMatchOverBox.anchorMin = new Vector2(0.5f, 0.5f);
            _towerMatchOverBox.anchorMax = new Vector2(0.5f, 0.5f);
            _towerMatchOverBox.pivot = new Vector2(0.5f, 0.5f);
            _towerMatchOverBox.anchoredPosition = Vector2.zero;
            _towerMatchOverBox.sizeDelta = new Vector2(700f, 620f);
            MenuUiFactory.AddBorder(_towerMatchOverBox, MenuUiFactory.SlateBorderDark, sprite, 2f);

            RectTransform topLine = MenuUiFactory.CreatePanel("TowerTopAccent", _towerMatchOverBox, MenuUiFactory.UnDFBlue, sprite);
            topLine.anchorMin = new Vector2(0f, 1f);
            topLine.anchorMax = new Vector2(1f, 1f);
            topLine.pivot = new Vector2(0.5f, 1f);
            topLine.sizeDelta = new Vector2(0f, 3.5f);
            _towerTopAccent = topLine.GetComponent<UnityEngine.UI.Image>();

            if (undfEmblemSprite != null)
            {
                var embGo = new GameObject("TowerModalEmblem", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                embGo.transform.SetParent(_towerMatchOverBox, false);
                var embRt = (RectTransform)embGo.transform;
                embRt.anchorMin = new Vector2(0f, 1f);
                embRt.anchorMax = new Vector2(0f, 1f);
                embRt.pivot = new Vector2(0f, 1f);
                embRt.anchoredPosition = new Vector2(30f, -20f);
                embRt.sizeDelta = new Vector2(56f, 34f);
                var embImg = embGo.GetComponent<UnityEngine.UI.Image>();
                embImg.sprite = undfEmblemSprite;
                embImg.preserveAspect = true;
                embImg.raycastTarget = false;
            }

            _towerTitleText = MenuUiFactory.CreateText(
                "TowerTitle",
                _towerMatchOverBox,
                "VITÓRIA NA TORRE!",
                34f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                MenuUiFactory.TextActive,
                characterSpacing: 6f);
            _towerTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _towerTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _towerTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _towerTitleText.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            _towerTitleText.rectTransform.sizeDelta = new Vector2(-128f, 44f);

            _towerSubtitleText = MenuUiFactory.CreateText(
                "TowerSubtitle",
                _towerMatchOverBox,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                MenuUiFactory.TextSubtitle,
                characterSpacing: 2.4f);
            _towerSubtitleText.enableAutoSizing = true;
            _towerSubtitleText.fontSizeMin = 11.5f;
            _towerSubtitleText.fontSizeMax = 15f;
            _towerSubtitleText.textWrappingMode = TextWrappingModes.NoWrap;
            _towerSubtitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _towerSubtitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _towerSubtitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _towerSubtitleText.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            _towerSubtitleText.rectTransform.sizeDelta = new Vector2(-56f, 28f);

            RectTransform headerDivider = MenuUiFactory.CreatePanel("TowerHeaderDivider", _towerMatchOverBox, MenuUiFactory.SlateBorderDark, sprite);
            headerDivider.anchorMin = new Vector2(0f, 1f);
            headerDivider.anchorMax = new Vector2(1f, 1f);
            headerDivider.pivot = new Vector2(0.5f, 1f);
            headerDivider.anchoredPosition = new Vector2(0f, -104f);
            headerDivider.sizeDelta = new Vector2(-76f, 1.5f);

            var bodyGo = new GameObject("TowerBody", typeof(RectTransform));
            bodyGo.transform.SetParent(_towerMatchOverBox, false);
            var bodyRt = (RectTransform)bodyGo.transform;
            bodyRt.anchorMin = new Vector2(0.5f, 1f);
            bodyRt.anchorMax = new Vector2(0.5f, 1f);
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.anchoredPosition = new Vector2(0f, -118f);
            bodyRt.sizeDelta = new Vector2(624f, 330f);
            _towerBodyContainer = bodyRt;

            // Boss Unlock celebration banner (matte official UnDF blue-slate frame, zero neon)
            RectTransform unlockBanner = MenuUiFactory.CreatePanel("BossUnlockBanner", _towerMatchOverBox, new Color(0.094f, 0.145f, 0.235f, 0.96f), sprite);
            unlockBanner.anchorMin = new Vector2(0.5f, 1f);
            unlockBanner.anchorMax = new Vector2(0.5f, 1f);
            unlockBanner.pivot = new Vector2(0.5f, 1f);
            unlockBanner.anchoredPosition = new Vector2(0f, -270f);
            unlockBanner.sizeDelta = new Vector2(624f, 88f);
            MenuUiFactory.AddBorder(unlockBanner, MenuUiFactory.UnDFBlue, sprite, 2f);
            _towerUnlockBanner = unlockBanner.gameObject;

            _towerUnlockBannerText = MenuUiFactory.CreateText(
                "UnlockText",
                unlockBanner,
                "NOVO LUTADOR DESBLOQUEADO: INGANEIS!",
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                MenuUiFactory.UnDFSky,
                characterSpacing: 3.5f);
            _towerUnlockBannerText.enableAutoSizing = true;
            _towerUnlockBannerText.fontSizeMin = 14f;
            _towerUnlockBannerText.fontSizeMax = 21f;
            _towerUnlockBannerText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _towerUnlockBannerText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _towerUnlockBannerText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _towerUnlockBannerText.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            _towerUnlockBannerText.rectTransform.sizeDelta = new Vector2(-24f, 36f);

            TextMeshProUGUI unlockSub = MenuUiFactory.CreateText(
                "UnlockSub",
                unlockBanner,
                "CHEFE FINAL LIBERADO EM TODOS OS MODOS DE JOGO",
                13.5f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                MenuUiFactory.TextActive,
                characterSpacing: 2.5f);
            unlockSub.rectTransform.anchorMin = new Vector2(0f, 0f);
            unlockSub.rectTransform.anchorMax = new Vector2(1f, 0f);
            unlockSub.rectTransform.pivot = new Vector2(0.5f, 0f);
            unlockSub.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            unlockSub.rectTransform.sizeDelta = new Vector2(-24f, 24f);
            _towerUnlockBanner.SetActive(false);

            var btnGo = new GameObject("TowerButtons", typeof(RectTransform));
            btnGo.transform.SetParent(_towerMatchOverBox, false);
            var btnRt = (RectTransform)btnGo.transform;
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 24f);
            btnRt.sizeDelta = new Vector2(540f, 200f);
            _towerButtonsContainer = btnRt;
            _towerMatchOverNavigation = btnGo.AddComponent<MenuNavigationGroup>();

            _towerMatchOverPanel.SetActive(false);
        }

        private void ClearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        private void PopulateTowerIntermediateVictoryPanel(ArcadeTowerRun run)
        {
            Sprite sprite = ResolveWhiteSprite();
            Sprite dia = diamondSprite != null ? diamondSprite : sprite;
            ClearContainer(_towerBodyContainer);
            ClearContainer(_towerButtonsContainer);
            _towerMatchOverNavigation.ClearItems();
            if (_towerUnlockBanner != null) _towerUnlockBanner.SetActive(false);

            _towerMatchOverBox.sizeDelta = new Vector2(700f, 622f);
            if (_towerTopAccent != null) _towerTopAccent.color = MenuUiFactory.UnDFBlue;
            _towerTitleText.text = "VITÓRIA NA TORRE!";
            _towerTitleText.color = MenuUiFactory.TextActive;

            ArcadeTowerStageEntry next = run.NextMatch;
            string nextOpp = next != null && next.opponent != null ? next.opponent.fighterName.ToUpperInvariant() : "???";
            string nextStage = next != null ? next.stageDisplayName : string.Empty;
            _towerSubtitleText.text = $"DEGRAU {run.CurrentMatchIndex + 1}/{run.TotalMatches} VENCIDO  \u2022  PRÓXIMO: {nextOpp} ({nextStage})";

            // Render clean 7-step mini ladder (top = 7 Boss, bottom = 1) with crisp vector status indicators
            float rowH = 39f;
            float rowStep = 45f;
            int total = run.TotalMatches;
            for (int visualRow = 0; visualRow < total; visualRow++)
            {
                int matchIdx = total - 1 - visualRow;
                ArcadeTowerStageEntry step = run.Matches[matchIdx];
                bool defeated = matchIdx <= run.CurrentMatchIndex;
                bool isNext = matchIdx == run.CurrentMatchIndex + 1;

                Color rowBg = isNext
                    ? new Color(0.118f, 0.337f, 0.600f, 0.94f)
                    : (step.isBossMatch
                        ? MenuUiFactory.CrimsonSurface
                        : (defeated ? MenuUiFactory.VictoryMutedBg : MenuUiFactory.PanelDarkBg));

                Color rowBorder = isNext
                    ? MenuUiFactory.UnDFSky
                    : (step.isBossMatch ? MenuUiFactory.CrimsonDark : (defeated ? MenuUiFactory.VictoryMutedBorder : MenuUiFactory.SlateBorderDark));

                RectTransform rowRt = MenuUiFactory.CreatePanel($"LadderRow_{matchIdx}", _towerBodyContainer, rowBg, sprite);
                rowRt.anchorMin = new Vector2(0f, 1f);
                rowRt.anchorMax = new Vector2(1f, 1f);
                rowRt.pivot = new Vector2(0.5f, 1f);
                rowRt.anchoredPosition = new Vector2(0f, -visualRow * rowStep);
                rowRt.sizeDelta = new Vector2(0f, rowH);
                MenuUiFactory.AddBorder(rowRt, rowBorder, sprite, isNext ? 2f : 1f);

                // Clean left status indicator (zero missing TMP unicode glyphs)
                if (defeated)
                {
                    RectTransform okPill = MenuUiFactory.CreatePanel("StatusBadge", rowRt, new Color(0.10f, 0.25f, 0.17f, 0.95f), sprite);
                    okPill.anchorMin = new Vector2(0f, 0.5f);
                    okPill.anchorMax = new Vector2(0f, 0.5f);
                    okPill.pivot = new Vector2(0f, 0.5f);
                    okPill.anchoredPosition = new Vector2(12f, 0f);
                    okPill.sizeDelta = new Vector2(30f, 20f);
                    MenuUiFactory.AddBorder(okPill, MenuUiFactory.VictoryMutedBorder, sprite, 1f);

                    TextMeshProUGUI okTxt = MenuUiFactory.CreateText("OkText", okPill, "OK", 10.5f, FontStyles.Bold, TextAlignmentOptions.Center, MenuUiFactory.VictoryMutedText, characterSpacing: 1f);
                    MenuUiFactory.StretchFull(okTxt.rectTransform, 1f, 1f, 1f, 1f);
                }
                else
                {
                    Color markerCol = isNext
                        ? MenuUiFactory.UnDFSky
                        : (step.isBossMatch ? MenuUiFactory.CrimsonActive : MenuUiFactory.SlateBorderMid);
                    RectTransform marker = MenuUiFactory.CreatePanel("StatusMarker", rowRt, markerCol, dia);
                    marker.anchorMin = new Vector2(0f, 0.5f);
                    marker.anchorMax = new Vector2(0f, 0.5f);
                    marker.pivot = new Vector2(0.5f, 0.5f);
                    marker.anchoredPosition = new Vector2(27f, 0f);
                    marker.sizeDelta = isNext ? new Vector2(11f, 11f) : new Vector2(8f, 8f);
                    if (diamondSprite == null) marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }

                string oppName = step.opponent != null ? step.opponent.fighterName.ToUpperInvariant() : "???";
                string weather = step.GetWeatherDisplayLabel();
                string rowLabel;
                if (step.isBossMatch)
                {
                    rowLabel = $"{matchIdx + 1}  \u2022  CHEFE FINAL: {oppName}  \u2014  {step.stageDisplayName}";
                }
                else if (defeated)
                {
                    rowLabel = $"{matchIdx + 1}  \u2022  {oppName}  \u2014  {step.stageDisplayName}";
                }
                else
                {
                    rowLabel = $"{matchIdx + 1}  \u2022  {oppName}  \u2014  {step.stageDisplayName} ({weather})";
                }

                Color textColor = isNext
                    ? MenuUiFactory.TextActive
                    : (defeated
                        ? MenuUiFactory.VictoryMutedText
                        : (step.isBossMatch ? MenuUiFactory.TextActive : MenuUiFactory.TextSubtitle));

                TextMeshProUGUI txt = MenuUiFactory.CreateText("RowText", rowRt, rowLabel, 15f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, textColor, characterSpacing: 1.5f);
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 11f;
                txt.fontSizeMax = 15f;
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                MenuUiFactory.StretchFull(txt.rectTransform, 52f, 2f, 16f, 2f);
            }

            AddTowerActionButtons(new (string label, System.Action action)[]
            {
                ("PRÓXIMA LUTA", () => AdvanceTowerToNextMatch(run)),
                ("MENU PRINCIPAL", () => matchManager?.GoToMainMenu())
            });
        }

        private void PopulateTowerChampionPanel(ArcadeTowerRun run)
        {
            Sprite sprite = ResolveWhiteSprite();
            ClearContainer(_towerBodyContainer);
            ClearContainer(_towerButtonsContainer);
            _towerMatchOverNavigation.ClearItems();

            bool unlockedNow = run.UnlockedBossThisRun;
            _towerMatchOverBox.sizeDelta = new Vector2(700f, unlockedNow ? 616f : 508f);
            if (_towerTopAccent != null) _towerTopAccent.color = MenuUiFactory.UnDFBlue;

            string champName = run.PlayerFighter != null ? run.PlayerFighter.fighterName.ToUpperInvariant() : "CAMPEÃO";
            string diffLabel = GameSessionState.GetCpuDifficultyLabel(run.BaseDifficulty);
            int completions = ProgressionManager.Current.towerCompletionsCount;

            _towerTitleText.text = "CAMPEÃO DA TORRE!";
            _towerTitleText.color = MenuUiFactory.UnDFSky;
            _towerSubtitleText.text = $"{champName} DERROTOU O CHEFE FINAL INGANEIS!";

            RectTransform statsBox = MenuUiFactory.CreatePanel("ChampionStats", _towerBodyContainer, MenuUiFactory.PanelDarkBg, sprite);
            statsBox.anchorMin = new Vector2(0f, 1f);
            statsBox.anchorMax = new Vector2(1f, 1f);
            statsBox.pivot = new Vector2(0.5f, 1f);
            statsBox.anchoredPosition = Vector2.zero;
            statsBox.sizeDelta = new Vector2(0f, 134f);
            MenuUiFactory.AddBorder(statsBox, MenuUiFactory.SlateBorderDark, sprite, 1.5f);

            string statsBody =
                $"CAMPEÃO: <color=#8BC9EE>{champName}</color>\n" +
                $"DIFICULDADE: <color=#8BC9EE>{diffLabel}</color>   \u2022   CONTINUES USADOS: <color=#8BC9EE>{run.ContinuesUsed}</color>\n" +
                $"TORRES CONCLUÍDAS: <color=#8BC9EE>{completions}</color>";
            TextMeshProUGUI statsTmp = MenuUiFactory.CreateText("StatsText", statsBox, statsBody, 20f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, characterSpacing: 2f);
            statsTmp.lineSpacing = 14f;
            MenuUiFactory.StretchFull(statsTmp.rectTransform, 18f, 12f, 18f, 12f);

            if (_towerUnlockBanner != null)
            {
                _towerUnlockBanner.SetActive(unlockedNow);
                if (unlockedNow && _towerUnlockBannerText != null)
                {
                    string bossName = run.BossFighter != null ? run.BossFighter.fighterName.ToUpperInvariant() : "INGANEIS";
                    _towerUnlockBannerText.text = $"NOVO LUTADOR DESBLOQUEADO: {bossName}!";
                }
            }

            AddTowerActionButtons(new (string label, System.Action action)[]
            {
                ("NOVA TORRE", () =>
                {
                    GameSessionState.ClearTowerRun();
                    GameSessionState.SelectMode(GameMode.ArcadeTower);
                    GameSessionState.OpenStageSelectOnCharacterSelect = false;
                    SceneManager.LoadScene("CharacterSelect");
                }),
                ("SELEÇÃO DE LUTADORES", () =>
                {
                    GameSessionState.ClearTowerRun();
                    GameSessionState.SelectMode(GameMode.LocalVersus);
                    GameSessionState.OpenStageSelectOnCharacterSelect = false;
                    SceneManager.LoadScene("CharacterSelect");
                }),
                ("MENU PRINCIPAL", () => matchManager?.GoToMainMenu())
            });
        }

        private void PopulateTowerDefeatPanel(ArcadeTowerRun run)
        {
            Sprite sprite = ResolveWhiteSprite();
            ClearContainer(_towerBodyContainer);
            ClearContainer(_towerButtonsContainer);
            _towerMatchOverNavigation.ClearItems();
            if (_towerUnlockBanner != null) _towerUnlockBanner.SetActive(false);

            _towerMatchOverBox.sizeDelta = new Vector2(660f, 446f);
            if (_towerTopAccent != null) _towerTopAccent.color = MenuUiFactory.AccentCrimson;

            ArcadeTowerStageEntry current = run.CurrentMatch;
            string oppName = current != null && current.opponent != null ? current.opponent.fighterName.ToUpperInvariant() : "OPONENTE";
            string stageName = current != null ? current.stageDisplayName : string.Empty;

            _towerTitleText.text = "DERROTA NA TORRE";
            _towerTitleText.color = MenuUiFactory.AccentCrimson;
            _towerSubtitleText.text = $"DEGRAU {run.CurrentMatchIndex + 1}/{run.TotalMatches}  \u2022  {oppName} VENCEU EM {stageName}";

            RectTransform infoCard = MenuUiFactory.CreatePanel("DefeatCard", _towerBodyContainer, MenuUiFactory.CrimsonSurface, sprite);
            infoCard.anchorMin = new Vector2(0f, 1f);
            infoCard.anchorMax = new Vector2(1f, 1f);
            infoCard.pivot = new Vector2(0.5f, 1f);
            infoCard.anchoredPosition = Vector2.zero;
            infoCard.sizeDelta = new Vector2(0f, 78f);
            MenuUiFactory.AddBorder(infoCard, MenuUiFactory.CrimsonActive, sprite, 1.5f);

            TextMeshProUGUI infoTmp = MenuUiFactory.CreateText(
                "DefeatSummary",
                infoCard,
                $"CONTINUES USADOS ATÉ AGORA: {run.ContinuesUsed}   \u2022   USE CONTINUE PARA TENTAR ESTE DEGRAU NOVAMENTE",
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                MenuUiFactory.TextActive,
                characterSpacing: 1.5f);
            infoTmp.enableAutoSizing = true;
            infoTmp.fontSizeMin = 12f;
            infoTmp.fontSizeMax = 15f;
            MenuUiFactory.StretchFull(infoTmp.rectTransform, 16f, 8f, 16f, 8f);

            AddTowerActionButtons(new (string label, System.Action action)[]
            {
                ("TENTAR NOVAMENTE (CONTINUE)", () =>
                {
                    run.RecordContinueUsed();
                    SetMatchOverMenuVisible(false);
                    matchManager?.RestartMatch();
                }),
                ("REINICIAR TORRE", () =>
                {
                    run.ResetToFirstMatch();
                    run.ApplyCurrentMatchToSession();
                    string firstScene = run.CurrentMatch != null ? run.CurrentMatch.stageSceneName : GameSessionState.DefaultStageSceneName;
                    SceneManager.LoadScene(firstScene);
                }),
                ("MENU PRINCIPAL", () => matchManager?.GoToMainMenu())
            });
        }

        private void AddTowerActionButtons((string label, System.Action action)[] actions)
        {
            Sprite sprite = ResolveWhiteSprite();
            float btnHeight = actions.Length >= 3 ? 52f : 56f;
            float btnStep = actions.Length >= 3 ? 62f : 68f;
            float totalHeight = actions.Length * btnStep - (btnStep - btnHeight);

            var containerRt = _towerButtonsContainer as RectTransform;
            if (containerRt != null)
            {
                containerRt.sizeDelta = new Vector2(540f, totalHeight + 8f);
            }

            for (int i = 0; i < actions.Length; i++)
            {
                MenuItemEntry entry = MenuUiFactory.CreateMenuButton(
                    $"TowerActionBtn_{i}",
                    _towerButtonsContainer,
                    actions[i].label,
                    sprite,
                    fontSize: 21f,
                    alignment: TextAlignmentOptions.Center,
                    characterSpacing: 4.5f);

                RectTransform rt = entry.Button.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -i * btnStep);
                rt.sizeDelta = new Vector2(520f, btnHeight);
                entry.OnSubmit = actions[i].action;
                _towerMatchOverNavigation.AddItem(entry);
            }
        }

        private void AdvanceTowerToNextMatch(ArcadeTowerRun run)
        {
            if (run == null || !run.AdvanceToNextMatch())
            {
                matchManager?.GoToMainMenu();
                return;
            }

            run.ApplyCurrentMatchToSession();
            string nextScene = run.CurrentMatch != null ? run.CurrentMatch.stageSceneName : GameSessionState.DefaultStageSceneName;
            SceneManager.LoadScene(nextScene);
        }

        private void ExecutePauseAction(int index)
        {
            bool isTower = GameSessionState.CurrentMode == GameMode.ArcadeTower;
            switch (index)
            {
                case 0: // Continuar
                    SetPaused(false);
                    break;
                case 1: // Reiniciar Luta
                    SetPaused(false);
                    matchManager?.RestartMatch();
                    break;
                case 2: // Alternar Hitboxes (F1)
                    if (vfxController != null)
                    {
                        vfxController.SetDebugBoxesVisible(!vfxController.ShowDebugBoxes);
                        RefreshHitboxLabel();
                    }
                    break;
                case 3: // Configurações
                    OpenOptionsFromPause();
                    break;
                case 4: // Trocar Mapa (or Abandonar Torre in ArcadeTower)
                    SetPaused(false);
                    if (isTower)
                    {
                        GameSessionState.ClearTowerRun();
                        matchManager?.GoToCharacterSelect();
                    }
                    else
                    {
                        matchManager?.GoToStageSelect();
                    }
                    break;
                case 5: // Trocar Personagens
                    SetPaused(false);
                    matchManager?.GoToCharacterSelect();
                    break;
                case 6: // Menu Principal
                    SetPaused(false);
                    matchManager?.GoToMainMenu();
                    break;
            }
        }

        private void ExecuteMatchOverAction(int index)
        {
            switch (index)
            {
                case 0: // Revanche
                    SetMatchOverMenuVisible(false);
                    matchManager?.RestartMatch();
                    break;
                case 1: // Trocar Mapa
                    matchManager?.GoToStageSelect();
                    break;
                case 2: // Trocar Personagens
                    matchManager?.GoToCharacterSelect();
                    break;
                case 3: // Menu Principal
                    matchManager?.GoToMainMenu();
                    break;
            }
        }

        private void RefreshHitboxLabel()
        {
            if (_hitboxButtonLabel == null) return;
            bool on = vfxController != null && vfxController.ShowDebugBoxes;
            _hitboxButtonLabel.text = on ? "HITBOXES (F1): ON" : "HITBOXES (F1): OFF";
        }

        private void SetPauseMenuVisible(bool visible)
        {
            if (pausePanel != null) pausePanel.SetActive(visible);
        }

        private void SetMatchOverMenuVisible(bool visible)
        {
            if (matchOverPanel != null) matchOverPanel.SetActive(visible);
            if (!visible && _towerMatchOverPanel != null)
            {
                _towerMatchOverPanel.SetActive(false);
            }
        }

        private Sprite ResolveWhiteSprite()
        {
            if (whiteSprite != null) return whiteSprite;
            if (pausePanel != null)
            {
                var img = pausePanel.GetComponent<UnityEngine.UI.Image>();
                if (img != null && img.sprite != null) return img.sprite;
            }
            if (matchOverPanel != null)
            {
                var img = matchOverPanel.GetComponent<UnityEngine.UI.Image>();
                if (img != null && img.sprite != null) return img.sprite;
            }
            if (_runtimeFallbackSprite == null)
            {
                var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _runtimeFallbackSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
            }
            return _runtimeFallbackSprite;
        }

        private static bool IsPauseInputPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                return true;
            }

            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                if (pads[i] != null && pads[i].added && pads[i].startButton.wasPressedThisFrame)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
