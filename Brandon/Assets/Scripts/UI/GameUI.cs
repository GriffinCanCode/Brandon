using UnityEngine;
using UnityEngine.UI;
using Brandon.Core;
using Brandon.Player;
using Brandon.Inventory;
using System.Collections;

namespace Brandon.UI
{
    /// <summary>
    /// Atmospheric horror HUD with dynamic fear-responsive elements, 
    /// glitch effects, and immersive minimal design.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("Stamina")]
        [SerializeField] private Slider staminaBar;
        [SerializeField] private Image staminaFill;
        [SerializeField] private CanvasGroup staminaGroup;
        [SerializeField] private Color staminaFullColor = new(0.2f, 0.8f, 0.3f, 0.9f);
        [SerializeField] private Color staminaEmptyColor = new(0.9f, 0.15f, 0.1f, 0.95f);
        
        [Header("Flashlight Battery")]
        [SerializeField] private Slider batteryBar;
        [SerializeField] private Image batteryFill;
        [SerializeField] private Image flashlightIcon;
        [SerializeField] private CanvasGroup batteryGroup;
        
        [Header("Pages Counter")]
        [SerializeField] private Text pageCountText;
        [SerializeField] private CanvasGroup pageNotification;
        [SerializeField] private Text pageNotificationText;
        [SerializeField] private Image pageIcon;
        [SerializeField] private float notificationDuration = 4f;
        
        [Header("Inventory Hotbar")]
        [SerializeField] private RectTransform hotbarContainer;
        [SerializeField] private int hotbarSlots = 6;
        [SerializeField] private Color slotNormal = new(0.05f, 0.05f, 0.08f, 0.75f);
        [SerializeField] private Color slotSelected = new(0.8f, 0.1f, 0.1f, 0.9f);
        [SerializeField] private Color slotHover = new(0.3f, 0.08f, 0.08f, 0.85f);
        
        [Header("Inventory Panel")]
        [SerializeField] private CanvasGroup inventoryPanel;
        [SerializeField] private RectTransform inventoryGrid;
        [SerializeField] private Text itemNameText;
        [SerializeField] private Text itemDescText;
        
        [Header("Fear & Horror Effects")]
        [SerializeField] private Image fearVignette;
        [SerializeField] private Image staticOverlay;
        [SerializeField] private Image bloodSplatter;
        [SerializeField] private Image heartbeatOverlay;
        [SerializeField] private CanvasGroup proximityWarning;
        [SerializeField] private Text proximityText;
        [SerializeField] private float maxVignetteAlpha = 0.7f;
        
        [Header("Game Over")]
        [SerializeField] private CanvasGroup gameOverPanel;
        [SerializeField] private Text gameOverText;
        [SerializeField] private Text gameOverSubtext;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        
        [Header("Victory")]
        [SerializeField] private CanvasGroup victoryPanel;
        [SerializeField] private Text victoryText;
        [SerializeField] private Button victoryRestartButton;
        [SerializeField] private Button victoryQuitButton;
        
        [Header("Pause Menu")]
        [SerializeField] private CanvasGroup pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseQuitButton;
        
        [Header("Audio")]
        [SerializeField] private AudioSource heartbeatAudio;
        [SerializeField] private AudioSource staticAudio;
        [SerializeField] private AudioSource pagePickupAudio;

        // References
        private PlayerController player;
        private PlayerFlashlight flashlight;
        
        // State
        private float currentFearLevel;
        private float notificationTimer;
        private float heartbeatTimer;
        private bool inventoryOpen;
        private bool isInDanger;
        
        // Hotbar UI elements
        private Image[] hotbarSlotBgs;
        private Image[] hotbarSlotBorders;
        private Image[] hotbarIconImages;
        private Text[] hotbarQuantityTexts;
        private Text[] hotbarKeyTexts;
        
        // Animation state
        private float staticNoiseTime;
        private float vignetteTargetAlpha;
        private float pulseTimer;
        
        // Coroutines
        private Coroutine fearPulseCoroutine;
        private Coroutine notificationCoroutine;

        void Start()
        {
            CachePlayerReferences();
            SubscribeToEvents();
            InitializeHotbar();
            InitializeOverlays();
            SetupButtons();
        }

        void CachePlayerReferences()
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj)
            {
                player = playerObj.GetComponent<PlayerController>();
                flashlight = playerObj.GetComponentInChildren<PlayerFlashlight>();
            }
        }

        void SubscribeToEvents()
        {
            if (player)
            {
                player.OnStaminaChanged += UpdateStaminaUI;
                UpdateStaminaUI(player.StaminaPercent);
            }
            
            if (flashlight)
            {
                flashlight.OnBatteryChanged += UpdateBatteryUI;
                UpdateBatteryUI(flashlight.BatteryPercent);
            }

            if (GameManager.Instance)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                GameManager.Instance.OnPlayerCaught += HandlePlayerCaught;
            }
            
            if (PageManager.Instance)
            {
                PageManager.Instance.OnPageCollected += HandlePageCollected;
                UpdatePageCount(0, PageManager.Instance.TotalPages);
            }
            
            if (InventoryManager.Instance)
            {
                InventoryManager.Instance.OnInventoryChanged += RefreshHotbar;
                InventoryManager.Instance.OnSlotSelected += UpdateHotbarSelection;
            }
        }

        void InitializeHotbar()
        {
            if (!hotbarContainer) return;
            
            hotbarSlotBgs = new Image[hotbarSlots];
            hotbarSlotBorders = new Image[hotbarSlots];
            hotbarIconImages = new Image[hotbarSlots];
            hotbarQuantityTexts = new Text[hotbarSlots];
            hotbarKeyTexts = new Text[hotbarSlots];
            
            for (int i = 0; i < hotbarSlots; i++)
            {
                // Slot container
                var slotObj = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image));
                slotObj.transform.SetParent(hotbarContainer, false);
                
                var slotRT = slotObj.GetComponent<RectTransform>();
                slotRT.sizeDelta = new Vector2(58, 58);
                
                // Background
                hotbarSlotBgs[i] = slotObj.GetComponent<Image>();
                hotbarSlotBgs[i].color = slotNormal;
                
                // Border effect
                var borderObj = new GameObject("Border", typeof(RectTransform), typeof(Image));
                borderObj.transform.SetParent(slotObj.transform, false);
                hotbarSlotBorders[i] = borderObj.GetComponent<Image>();
                hotbarSlotBorders[i].color = new Color(0.3f, 0.3f, 0.3f, 0.5f);
                var borderRT = borderObj.GetComponent<RectTransform>();
                borderRT.anchorMin = Vector2.zero;
                borderRT.anchorMax = Vector2.one;
                borderRT.sizeDelta = Vector2.zero;
                borderRT.offsetMin = new Vector2(-2, -2);
                borderRT.offsetMax = new Vector2(2, 2);
                borderObj.transform.SetAsFirstSibling();
                
                // Item icon
                var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(slotObj.transform, false);
                hotbarIconImages[i] = iconObj.GetComponent<Image>();
                hotbarIconImages[i].enabled = false;
                hotbarIconImages[i].preserveAspect = true;
                var iconRT = iconObj.GetComponent<RectTransform>();
                iconRT.anchorMin = iconRT.anchorMax = new Vector2(0.5f, 0.5f);
                iconRT.sizeDelta = new Vector2(42, 42);
                
                // Quantity text
                var qtyObj = new GameObject("Qty", typeof(RectTransform), typeof(Text), typeof(Outline));
                qtyObj.transform.SetParent(slotObj.transform, false);
                hotbarQuantityTexts[i] = qtyObj.GetComponent<Text>();
                hotbarQuantityTexts[i].alignment = TextAnchor.LowerRight;
                hotbarQuantityTexts[i].fontSize = 12;
                hotbarQuantityTexts[i].fontStyle = FontStyle.Bold;
                hotbarQuantityTexts[i].color = Color.white;
                hotbarQuantityTexts[i].enabled = false;
                var qtyOutline = qtyObj.GetComponent<Outline>();
                qtyOutline.effectColor = Color.black;
                qtyOutline.effectDistance = new Vector2(1, -1);
                var qtyRT = qtyObj.GetComponent<RectTransform>();
                qtyRT.anchorMin = qtyRT.anchorMax = new Vector2(1, 0);
                qtyRT.pivot = new Vector2(1, 0);
                qtyRT.anchoredPosition = new Vector2(-3, 3);
                qtyRT.sizeDelta = new Vector2(24, 16);
                
                // Hotkey label
                var keyObj = new GameObject("Key", typeof(RectTransform), typeof(Text));
                keyObj.transform.SetParent(slotObj.transform, false);
                hotbarKeyTexts[i] = keyObj.GetComponent<Text>();
                hotbarKeyTexts[i].text = (i + 1).ToString();
                hotbarKeyTexts[i].alignment = TextAnchor.UpperLeft;
                hotbarKeyTexts[i].fontSize = 10;
                hotbarKeyTexts[i].color = new Color(0.4f, 0.4f, 0.4f, 0.8f);
                var keyRT = keyObj.GetComponent<RectTransform>();
                keyRT.anchorMin = keyRT.anchorMax = new Vector2(0, 1);
                keyRT.pivot = new Vector2(0, 1);
                keyRT.anchoredPosition = new Vector2(3, -2);
                keyRT.sizeDelta = new Vector2(14, 12);
            }
            
            RefreshHotbar();
        }

        void InitializeOverlays()
        {
            SetAlpha(gameOverPanel, 0f);
            SetAlpha(pausePanel, 0f);
            SetAlpha(victoryPanel, 0f);
            SetAlpha(pageNotification, 0f);
            SetAlpha(inventoryPanel, 0f);
            SetAlpha(proximityWarning, 0f);
            
            SetPanelInteractable(gameOverPanel, false);
            SetPanelInteractable(pausePanel, false);
            SetPanelInteractable(victoryPanel, false);
            SetPanelInteractable(inventoryPanel, false);
            
            if (staticOverlay) SetImageAlpha(staticOverlay, 0f);
            if (bloodSplatter) SetImageAlpha(bloodSplatter, 0f);
            if (heartbeatOverlay) SetImageAlpha(heartbeatOverlay, 0f);
        }

        void SetupButtons()
        {
            restartButton?.onClick.AddListener(() => GameManager.Instance?.RestartGame());
            quitButton?.onClick.AddListener(() => GameManager.Instance?.QuitGame());
            resumeButton?.onClick.AddListener(() => GameManager.Instance?.TogglePause());
            pauseQuitButton?.onClick.AddListener(() => GameManager.Instance?.QuitGame());
            victoryRestartButton?.onClick.AddListener(() => GameManager.Instance?.RestartGame());
            victoryQuitButton?.onClick.AddListener(() => GameManager.Instance?.QuitGame());
        }

        void Update()
        {
            HandleInput();
            UpdateFearEffects();
            UpdateProximityWarning();
            UpdateNotification();
            UpdateHeartbeat();
        }

        void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                GameManager.Instance?.TogglePause();
            
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I))
                ToggleInventory();
        }

        #region Stamina & Battery

        void UpdateStaminaUI(float percent)
        {
            if (!staminaBar) return;
            
            staminaBar.value = percent;
            
            if (staminaFill)
            {
                staminaFill.color = Color.Lerp(staminaEmptyColor, staminaFullColor, percent);
                
                // Pulsing effect when low
                if (percent < 0.25f)
                {
                    float pulse = Mathf.Abs(Mathf.Sin(Time.time * 4f));
                    staminaFill.color = Color.Lerp(staminaFill.color, Color.white, pulse * 0.3f);
                }
            }
            
            if (staminaGroup)
            {
                float targetAlpha = percent < 0.99f ? 1f : 0f;
                staminaGroup.alpha = Mathf.Lerp(staminaGroup.alpha, targetAlpha, Time.deltaTime * 4f);
            }
        }

        void UpdateBatteryUI(float percent)
        {
            if (!batteryBar) return;
            
            batteryBar.value = percent;
            
            if (batteryFill)
            {
                batteryFill.color = percent < 0.2f 
                    ? new Color(0.9f, 0.2f, 0.1f) 
                    : new Color(0.9f, 0.75f, 0.2f);
                
                // Flicker when critically low
                if (percent < 0.1f && percent > 0f)
                {
                    float flicker = Random.value > 0.7f ? 0.5f : 1f;
                    batteryFill.color *= flicker;
                }
            }
            
            if (flashlightIcon)
            {
                flashlightIcon.color = flashlight?.IsOn == true 
                    ? new Color(1f, 0.95f, 0.8f) 
                    : new Color(0.3f, 0.3f, 0.3f);
            }
            
            // Show/hide battery group
            if (batteryGroup)
            {
                float targetAlpha = flashlight?.IsOn == true ? 1f : 0.4f;
                batteryGroup.alpha = Mathf.Lerp(batteryGroup.alpha, targetAlpha, Time.deltaTime * 3f);
            }
        }

        #endregion

        #region Fear & Horror Effects

        public void SetFearLevel(float fear)
        {
            currentFearLevel = Mathf.Clamp01(fear);
            isInDanger = fear > 0.5f;
            
            // Trigger danger effects
            if (isInDanger && fearPulseCoroutine == null)
                fearPulseCoroutine = StartCoroutine(FearPulseEffect());
        }

        void UpdateFearEffects()
        {
            // Vignette
            if (fearVignette)
            {
                float targetAlpha = currentFearLevel * maxVignetteAlpha;
                var c = fearVignette.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 3f);
                
                // Color shift toward red at high fear
                c.r = Mathf.Lerp(0.05f, 0.15f, currentFearLevel);
                c.g = Mathf.Lerp(0f, 0f, currentFearLevel);
                c.b = Mathf.Lerp(0f, 0f, currentFearLevel);
                fearVignette.color = c;
            }
            
            // Static noise
            if (staticOverlay)
            {
                staticNoiseTime += Time.deltaTime * 10f;
                float noise = Mathf.PerlinNoise(staticNoiseTime, 0f);
                
                float targetAlpha = currentFearLevel > 0.6f 
                    ? currentFearLevel * 0.25f * noise 
                    : 0f;
                
                var c = staticOverlay.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 8f);
                staticOverlay.color = c;
                
                // Audio
                if (staticAudio)
                {
                    staticAudio.volume = c.a * 0.3f;
                    if (c.a > 0.05f && !staticAudio.isPlaying) staticAudio.Play();
                    else if (c.a <= 0.05f && staticAudio.isPlaying) staticAudio.Stop();
                }
            }
        }

        void UpdateProximityWarning()
        {
            if (!proximityWarning) return;
            
            float targetAlpha = isInDanger ? 1f : 0f;
            proximityWarning.alpha = Mathf.Lerp(proximityWarning.alpha, targetAlpha, Time.deltaTime * 5f);
            
            if (proximityText && isInDanger)
            {
                // Glitchy warning text
                string[] warnings = { "HE'S CLOSE", "RUN", "HIDE", "DON'T LOOK" };
                if (Random.value < Time.deltaTime * 2f)
                    proximityText.text = warnings[Random.Range(0, warnings.Length)];
            }
        }

        void UpdateHeartbeat()
        {
            if (!heartbeatOverlay || currentFearLevel < 0.3f)
            {
                if (heartbeatOverlay) SetImageAlpha(heartbeatOverlay, 0f);
                return;
            }
            
            heartbeatTimer += Time.deltaTime;
            float beatRate = Mathf.Lerp(1f, 2.5f, currentFearLevel);
            float beat = Mathf.Abs(Mathf.Sin(heartbeatTimer * Mathf.PI * beatRate));
            
            // Sharp pulse
            float pulse = Mathf.Pow(beat, 8f);
            SetImageAlpha(heartbeatOverlay, pulse * currentFearLevel * 0.15f);
            
            // Heartbeat audio
            if (heartbeatAudio)
            {
                heartbeatAudio.volume = currentFearLevel * 0.5f;
                heartbeatAudio.pitch = Mathf.Lerp(0.8f, 1.2f, currentFearLevel);
            }
        }

        IEnumerator FearPulseEffect()
        {
            while (isInDanger)
            {
                // Screen flash
                if (bloodSplatter && Random.value < currentFearLevel * 0.1f)
                {
                    SetImageAlpha(bloodSplatter, 0.1f);
                    yield return new WaitForSeconds(0.05f);
                    SetImageAlpha(bloodSplatter, 0f);
                }
                
                yield return new WaitForSeconds(0.5f);
            }
            
            fearPulseCoroutine = null;
        }

        #endregion

        #region Pages

        void HandlePageCollected(int collected, int total)
        {
            UpdatePageCount(collected, total);
            ShowPageNotification(collected, total);
            
            if (pagePickupAudio) pagePickupAudio.Play();
            
            // Flash effect
            StartCoroutine(PageCollectedFlash());
        }

        void UpdatePageCount(int collected, int total)
        {
            if (pageCountText)
            {
                pageCountText.text = $"{collected}<size=18>/{total}</size>";
                
                // Glow effect when close to winning
                if (collected >= total - 1)
                    pageCountText.color = new Color(0.9f, 0.8f, 0.3f);
            }
            
            // Pulse page icon
            if (pageIcon)
                StartCoroutine(PulseElement(pageIcon.transform, 1.3f, 0.2f));
        }

        void ShowPageNotification(int collected, int total)
        {
            if (!pageNotification || !pageNotificationText) return;
            
            if (collected >= total)
            {
                pageNotificationText.text = "<color=#FF3333>ALL PAGES COLLECTED</color>\n<size=14>FIND THE EXIT - NOW!</size>";
            }
            else
            {
                pageNotificationText.text = $"<size=24>{collected}</size> <color=#666666>OF</color> <size=24>{total}</size>\n<size=12>PAGES COLLECTED</size>";
            }
            
            if (notificationCoroutine != null) StopCoroutine(notificationCoroutine);
            notificationCoroutine = StartCoroutine(ShowNotificationSequence());
        }

        IEnumerator ShowNotificationSequence()
        {
            // Glitch in
            for (int i = 0; i < 3; i++)
            {
                SetAlpha(pageNotification, Random.Range(0.5f, 1f));
                yield return new WaitForSeconds(0.05f);
            }
            
            SetAlpha(pageNotification, 1f);
            yield return new WaitForSeconds(notificationDuration);
            
            // Fade out
            float elapsed = 0f;
            while (elapsed < 1f)
            {
                SetAlpha(pageNotification, 1f - elapsed);
                elapsed += Time.deltaTime * 2f;
                yield return null;
            }
            
            SetAlpha(pageNotification, 0f);
            notificationCoroutine = null;
        }

        IEnumerator PageCollectedFlash()
        {
            if (!fearVignette) yield break;
            
            var originalColor = fearVignette.color;
            fearVignette.color = new Color(1f, 1f, 1f, 0.3f);
            yield return new WaitForSeconds(0.1f);
            fearVignette.color = originalColor;
        }

        void UpdateNotification()
        {
            if (!pageNotification || notificationTimer <= 0f) return;
            
            notificationTimer -= Time.deltaTime;
            if (notificationTimer <= 1f)
                SetAlpha(pageNotification, Mathf.Lerp(pageNotification.alpha, 0f, Time.deltaTime * 3f));
        }

        #endregion

        #region Inventory

        void RefreshHotbar()
        {
            if (hotbarSlotBgs == null || InventoryManager.Instance == null) return;
            
            var slots = InventoryManager.Instance.Slots;
            for (int i = 0; i < hotbarSlots && i < slots.Count; i++)
            {
                var slot = slots[i];
                bool hasItem = !slot.IsEmpty;
                
                hotbarIconImages[i].enabled = hasItem && slot.item.icon;
                if (hasItem && slot.item.icon)
                {
                    hotbarIconImages[i].sprite = slot.item.icon;
                    hotbarIconImages[i].color = slot.item.itemTint;
                }
                
                hotbarQuantityTexts[i].enabled = hasItem && slot.quantity > 1;
                if (hasItem) hotbarQuantityTexts[i].text = slot.quantity.ToString();
            }
            
            UpdateHotbarSelection(InventoryManager.Instance.SelectedIndex);
        }

        void UpdateHotbarSelection(int index)
        {
            if (hotbarSlotBgs == null) return;
            
            for (int i = 0; i < hotbarSlotBgs.Length; i++)
            {
                bool selected = i == index;
                hotbarSlotBgs[i].color = selected ? slotSelected : slotNormal;
                hotbarSlotBorders[i].color = selected 
                    ? new Color(0.8f, 0.2f, 0.2f, 0.8f) 
                    : new Color(0.3f, 0.3f, 0.3f, 0.4f);
                hotbarKeyTexts[i].color = selected 
                    ? new Color(1f, 0.8f, 0.8f, 1f) 
                    : new Color(0.4f, 0.4f, 0.4f, 0.8f);
                
                // Scale selected slot
                hotbarSlotBgs[i].transform.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
            }
        }

        void ToggleInventory()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing) return;
            
            inventoryOpen = !inventoryOpen;
            
            if (inventoryPanel)
            {
                StartCoroutine(inventoryOpen ? OpenInventory() : CloseInventory());
            }
            
            Cursor.lockState = inventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = inventoryOpen;
            
            if (inventoryOpen) UpdateItemInfo();
        }

        IEnumerator OpenInventory()
        {
            SetPanelInteractable(inventoryPanel, true);
            float elapsed = 0f;
            while (elapsed < 0.15f)
            {
                SetAlpha(inventoryPanel, elapsed / 0.15f);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            SetAlpha(inventoryPanel, 1f);
        }

        IEnumerator CloseInventory()
        {
            float elapsed = 0f;
            while (elapsed < 0.1f)
            {
                SetAlpha(inventoryPanel, 1f - elapsed / 0.1f);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            SetAlpha(inventoryPanel, 0f);
            SetPanelInteractable(inventoryPanel, false);
        }

        void UpdateItemInfo()
        {
            if (InventoryManager.Instance == null) return;
            
            var slot = InventoryManager.Instance.Slots[InventoryManager.Instance.SelectedIndex];
            if (itemNameText) itemNameText.text = slot.IsEmpty ? "" : slot.item.itemName;
            if (itemDescText) itemDescText.text = slot.IsEmpty ? "" : slot.item.description;
        }

        #endregion

        #region Game State

        void HandleGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Paused:
                    StartCoroutine(ShowPanelAnimated(pausePanel));
                    break;
                case GameState.Playing:
                    HidePanel(pausePanel);
                    HidePanel(victoryPanel);
                    break;
                case GameState.GameOver:
                    StartCoroutine(GameOverSequence());
                    break;
                case GameState.Victory:
                    StartCoroutine(VictorySequence());
                    break;
            }
        }

        void HandlePlayerCaught()
        {
            if (gameOverText) 
            {
                gameOverText.text = "BRANDON GOT YOU";
                StartCoroutine(GlitchText(gameOverText));
            }
            
            if (gameOverSubtext)
                gameOverSubtext.text = "You couldn't escape...";
        }

        IEnumerator GameOverSequence()
        {
            // Flash to black
            if (fearVignette)
            {
                var c = fearVignette.color;
                c.a = 1f;
                fearVignette.color = c;
            }
            
            yield return new WaitForSeconds(0.5f);
            
            // Reveal game over with glitch
            for (int i = 0; i < 5; i++)
            {
                SetAlpha(gameOverPanel, Random.Range(0.3f, 0.8f));
                yield return new WaitForSeconds(0.08f);
            }
            
            ShowPanel(gameOverPanel);
            SetPanelInteractable(gameOverPanel, true);
        }

        IEnumerator VictorySequence()
        {
            if (victoryText) victoryText.text = "YOU ESCAPED";
            
            // Fade in gently
            float elapsed = 0f;
            while (elapsed < 1f)
            {
                SetAlpha(victoryPanel, elapsed);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            ShowPanel(victoryPanel);
            SetPanelInteractable(victoryPanel, true);
        }

        IEnumerator GlitchText(Text text)
        {
            if (!text) yield break;
            
            string original = text.text;
            Color originalColor = text.color;
            
            for (int i = 0; i < 8; i++)
            {
                // Distort text color
                text.color = new Color(
                    originalColor.r + Random.Range(-0.3f, 0.3f),
                    originalColor.g + Random.Range(-0.1f, 0.1f),
                    originalColor.b + Random.Range(-0.1f, 0.1f)
                );
                
                yield return new WaitForSecondsRealtime(0.06f);
            }
            
            text.color = originalColor;
        }

        IEnumerator ShowPanelAnimated(CanvasGroup panel)
        {
            if (!panel) yield break;
            
            SetPanelInteractable(panel, true);
            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                SetAlpha(panel, elapsed / 0.2f);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            SetAlpha(panel, 1f);
        }

        #endregion

        #region Utilities

        void ShowPanel(CanvasGroup panel)
        {
            if (!panel) return;
            SetAlpha(panel, 1f);
            SetPanelInteractable(panel, true);
        }

        void HidePanel(CanvasGroup panel)
        {
            if (!panel) return;
            SetAlpha(panel, 0f);
            SetPanelInteractable(panel, false);
        }

        void SetPanelInteractable(CanvasGroup panel, bool interactable)
        {
            if (!panel) return;
            panel.interactable = interactable;
            panel.blocksRaycasts = interactable;
        }

        void SetAlpha(CanvasGroup group, float alpha)
        {
            if (group) group.alpha = alpha;
        }

        void SetImageAlpha(Image img, float alpha)
        {
            if (!img) return;
            var c = img.color;
            c.a = alpha;
            img.color = c;
        }

        IEnumerator PulseElement(Transform element, float scale, float duration)
        {
            if (!element) yield break;
            
            Vector3 original = element.localScale;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float s = 1f + Mathf.Sin(t * Mathf.PI) * (scale - 1f);
                element.localScale = original * s;
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            element.localScale = original;
        }

        #endregion

        void OnDestroy()
        {
            if (player) player.OnStaminaChanged -= UpdateStaminaUI;
            if (flashlight) flashlight.OnBatteryChanged -= UpdateBatteryUI;
            
            if (GameManager.Instance)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnPlayerCaught -= HandlePlayerCaught;
            }
            
            if (PageManager.Instance)
                PageManager.Instance.OnPageCollected -= HandlePageCollected;
            
            if (InventoryManager.Instance)
            {
                InventoryManager.Instance.OnInventoryChanged -= RefreshHotbar;
                InventoryManager.Instance.OnSlotSelected -= UpdateHotbarSelection;
            }
        }
    }
}
