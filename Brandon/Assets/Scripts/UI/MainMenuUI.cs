using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

namespace Brandon.UI
{
    /// <summary>
    /// Horror-themed main menu with glitch effects, VHS aesthetic, and unsettling animations.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        
        [Header("Panels")]
        [SerializeField] private CanvasGroup mainPanel;
        [SerializeField] private CanvasGroup settingsPanel;
        
        [Header("Title")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        
        [Header("Glitch Effects")]
        [SerializeField] private Image glitchOverlay;
        [SerializeField] private Image scanlineOverlay;
        [SerializeField] private Image vignetteOverlay;
        [SerializeField] private RectTransform titleContainer;
        
        [Header("Audio")]
        [SerializeField] private AudioSource menuAmbience;
        [SerializeField] private AudioSource buttonClickSound;
        [SerializeField] private AudioSource glitchSound;
        
        [Header("Settings")]
        [SerializeField] private string gameSceneName = "DarkForestLevel";

        // Glitch state
        private Vector2 titleOriginalPos;
        private Color titleOriginalColor;
        private bool isGlitching;
        private float glitchIntensity;
        
        // VHS scan effect
        private float scanOffset;
        private float noiseTime;

        void Start()
        {
            SetupButtons();
            ShowPanel(mainPanel);
            HidePanel(settingsPanel);
            
            if (titleContainer) titleOriginalPos = titleContainer.anchoredPosition;
            if (titleText) titleOriginalColor = titleText.color;
            
            InitializeOverlays();
            StartCoroutine(TitleGlitchLoop());
            StartCoroutine(AmbientGlitchLoop());
            StartCoroutine(SubtitleTypewriter());
            
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void InitializeOverlays()
        {
            // Create scanline effect if overlay exists
            if (scanlineOverlay)
            {
                var c = scanlineOverlay.color;
                c.a = 0.08f;
                scanlineOverlay.color = c;
            }
            
            // Vignette starts subtle
            if (vignetteOverlay)
            {
                var c = vignetteOverlay.color;
                c.a = 0.4f;
                vignetteOverlay.color = c;
            }
        }

        void Update()
        {
            UpdateScanlines();
            UpdateGlitchOverlay();
            UpdateVignettePulse();
        }

        void UpdateScanlines()
        {
            if (!scanlineOverlay) return;
            
            scanOffset += Time.deltaTime * 50f;
            if (scanOffset > 100f) scanOffset = 0f;
            
            // Subtle UV offset for moving scanlines
            scanlineOverlay.material?.SetFloat("_Offset", scanOffset);
        }

        void UpdateGlitchOverlay()
        {
            if (!glitchOverlay) return;
            
            noiseTime += Time.deltaTime;
            float noise = Mathf.PerlinNoise(noiseTime * 5f, 0f);
            
            var c = glitchOverlay.color;
            c.a = Mathf.Lerp(c.a, isGlitching ? 0.15f + noise * 0.1f : 0.02f, Time.deltaTime * 10f);
            glitchOverlay.color = c;
        }

        void UpdateVignettePulse()
        {
            if (!vignetteOverlay) return;
            
            float pulse = Mathf.Sin(Time.time * 0.5f) * 0.05f;
            var c = vignetteOverlay.color;
            c.a = 0.35f + pulse + (isGlitching ? 0.2f : 0f);
            vignetteOverlay.color = c;
        }

        void SetupButtons()
        {
            playButton?.onClick.AddListener(OnPlayClicked);
            settingsButton?.onClick.AddListener(OnSettingsClicked);
            quitButton?.onClick.AddListener(OnQuitClicked);
            
            // Add hover effects
            AddButtonEffects(playButton);
            AddButtonEffects(settingsButton);
            AddButtonEffects(quitButton);
        }

        void AddButtonEffects(Button btn)
        {
            if (!btn) return;
            
            var trigger = btn.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            
            // Hover enter
            var enterEntry = new UnityEngine.EventSystems.EventTrigger.Entry 
            { 
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter 
            };
            enterEntry.callback.AddListener(_ => OnButtonHover(btn, true));
            trigger.triggers.Add(enterEntry);
            
            // Hover exit
            var exitEntry = new UnityEngine.EventSystems.EventTrigger.Entry 
            { 
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit 
            };
            exitEntry.callback.AddListener(_ => OnButtonHover(btn, false));
            trigger.triggers.Add(exitEntry);
        }

        void OnButtonHover(Button btn, bool hovering)
        {
            if (!btn) return;
            
            var text = btn.GetComponentInChildren<Text>();
            if (text)
            {
                text.color = hovering 
                    ? new Color(0.9f, 0.1f, 0.1f) 
                    : new Color(0.7f, 0.7f, 0.7f);
            }
            
            // Scale effect
            btn.transform.localScale = hovering ? Vector3.one * 1.05f : Vector3.one;
            
            if (hovering) StartCoroutine(MicroGlitch());
        }

        IEnumerator MicroGlitch()
        {
            if (!titleContainer) yield break;
            
            var originalPos = titleContainer.anchoredPosition;
            titleContainer.anchoredPosition = originalPos + new Vector2(Random.Range(-3f, 3f), 0);
            yield return new WaitForSeconds(0.05f);
            titleContainer.anchoredPosition = originalPos;
        }

        void OnPlayClicked()
        {
            PlayClickSound();
            StartCoroutine(GlitchTransitionToGame());
        }

        void OnSettingsClicked()
        {
            PlayClickSound();
            StartCoroutine(GlitchPanelTransition(mainPanel, settingsPanel));
        }

        void OnQuitClicked()
        {
            PlayClickSound();
            StartCoroutine(QuitSequence());
        }

        public void OnBackFromSettings()
        {
            PlayClickSound();
            StartCoroutine(GlitchPanelTransition(settingsPanel, mainPanel));
        }

        IEnumerator GlitchPanelTransition(CanvasGroup from, CanvasGroup to)
        {
            isGlitching = true;
            if (glitchSound) glitchSound.Play();
            
            // Glitch out
            for (int i = 0; i < 3; i++)
            {
                if (from) from.alpha = Random.Range(0.2f, 0.8f);
                yield return new WaitForSeconds(0.05f);
            }
            
            HidePanel(from);
            ShowPanel(to);
            
            // Glitch in
            for (int i = 0; i < 3; i++)
            {
                if (to) to.alpha = Random.Range(0.5f, 1f);
                yield return new WaitForSeconds(0.05f);
            }
            
            if (to) to.alpha = 1f;
            isGlitching = false;
        }

        IEnumerator GlitchTransitionToGame()
        {
            isGlitching = true;
            if (glitchSound) glitchSound.Play();
            
            float elapsed = 0f;
            float duration = 2f;
            
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float intensity = Mathf.Pow(t, 2f);
                
                // Increasing glitch
                if (mainPanel) mainPanel.alpha = 1f - intensity + Random.Range(-0.2f, 0.2f) * intensity;
                
                // Title distortion
                if (titleContainer)
                {
                    float xOffset = Mathf.Sin(elapsed * 30f) * intensity * 20f;
                    titleContainer.anchoredPosition = titleOriginalPos + new Vector2(xOffset, 0);
                }
                
                // Color shift
                if (titleText)
                {
                    float shift = Random.Range(-0.1f, 0.1f) * intensity;
                    titleText.color = new Color(
                        titleOriginalColor.r + shift,
                        titleOriginalColor.g - Mathf.Abs(shift),
                        titleOriginalColor.b - Mathf.Abs(shift)
                    );
                }
                
                // Screen flash at random intervals
                if (Random.value < intensity * 0.3f && glitchOverlay)
                {
                    var c = glitchOverlay.color;
                    c.a = Random.Range(0.3f, 0.6f);
                    glitchOverlay.color = c;
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Final blackout
            if (mainPanel) mainPanel.alpha = 0f;
            yield return new WaitForSeconds(0.5f);
            
            SceneManager.LoadScene(gameSceneName);
        }

        IEnumerator QuitSequence()
        {
            isGlitching = true;
            
            // Dramatic power-down effect
            for (int i = 0; i < 5; i++)
            {
                if (mainPanel) mainPanel.alpha = Random.Range(0f, 1f);
                if (glitchSound) glitchSound.Play();
                yield return new WaitForSeconds(0.1f);
            }
            
            if (mainPanel) mainPanel.alpha = 0f;
            yield return new WaitForSeconds(0.3f);
            
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }

        IEnumerator TitleGlitchLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(4f, 10f));
                yield return StartCoroutine(TitleGlitchSequence());
            }
        }

        IEnumerator TitleGlitchSequence()
        {
            if (!titleText || !titleContainer) yield break;
            
            isGlitching = true;
            if (glitchSound) glitchSound.Play();
            
            int glitchCount = Random.Range(2, 6);
            for (int i = 0; i < glitchCount; i++)
            {
                // Position glitch
                titleContainer.anchoredPosition = titleOriginalPos + 
                    new Vector2(Random.Range(-15f, 15f), Random.Range(-3f, 3f));
                
                // Color channel separation effect
                titleText.color = new Color(
                    titleOriginalColor.r + Random.Range(-0.3f, 0.3f),
                    titleOriginalColor.g + Random.Range(-0.1f, 0.1f),
                    titleOriginalColor.b + Random.Range(-0.1f, 0.1f)
                );
                
                // Alpha flicker
                titleText.color = new Color(
                    titleText.color.r, 
                    titleText.color.g, 
                    titleText.color.b, 
                    Random.Range(0.5f, 1f)
                );
                
                yield return new WaitForSeconds(Random.Range(0.03f, 0.08f));
            }
            
            // Reset
            titleContainer.anchoredPosition = titleOriginalPos;
            titleText.color = titleOriginalColor;
            isGlitching = false;
        }

        IEnumerator AmbientGlitchLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(8f, 20f));
                
                // Random screen interference
                if (glitchOverlay)
                {
                    var c = glitchOverlay.color;
                    c.a = 0.2f;
                    glitchOverlay.color = c;
                    yield return new WaitForSeconds(0.1f);
                    c.a = 0.02f;
                    glitchOverlay.color = c;
                }
            }
        }

        IEnumerator SubtitleTypewriter()
        {
            if (!subtitleText) yield break;
            
            string[] messages = {
                "HE IS WATCHING...",
                "COLLECT THE PAGES",
                "DON'T LOOK BACK",
                "RUN.",
                "CAN'T HIDE FOREVER"
            };
            
            while (true)
            {
                string msg = messages[Random.Range(0, messages.Length)];
                subtitleText.text = "";
                
                yield return new WaitForSeconds(Random.Range(5f, 12f));
                
                // Type out
                foreach (char c in msg)
                {
                    subtitleText.text += c;
                    yield return new WaitForSeconds(Random.Range(0.05f, 0.15f));
                }
                
                yield return new WaitForSeconds(Random.Range(3f, 6f));
                
                // Glitch away
                for (int i = 0; i < 4; i++)
                {
                    subtitleText.color = new Color(
                        subtitleText.color.r,
                        subtitleText.color.g,
                        subtitleText.color.b,
                        Random.Range(0f, 1f)
                    );
                    yield return new WaitForSeconds(0.05f);
                }
                
                subtitleText.text = "";
                subtitleText.color = new Color(subtitleText.color.r, subtitleText.color.g, subtitleText.color.b, 1f);
            }
        }

        void ShowPanel(CanvasGroup panel)
        {
            if (!panel) return;
            panel.alpha = 1f;
            panel.interactable = true;
            panel.blocksRaycasts = true;
        }

        void HidePanel(CanvasGroup panel)
        {
            if (!panel) return;
            panel.alpha = 0f;
            panel.interactable = false;
            panel.blocksRaycasts = false;
        }

        void PlayClickSound()
        {
            if (buttonClickSound) buttonClickSound.Play();
        }
    }
}
