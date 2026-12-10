using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Settings: music and sound volume, vibration on/off, and Restart while a stage is being played.
    /// Lives on Canvas/SettingsPopup (the dim background); tapping outside the card closes it.
    /// </summary>
    public class SettingsPopup : MonoBehaviour
    {
        [SerializeField] RectTransform card;
        [SerializeField] Slider music;
        [SerializeField] Slider sfx;
        [SerializeField] Button vibration;
        [Tooltip("Switch track, tinted on/off.")]
        [SerializeField] Image vibrationTrack;
        [SerializeField] RectTransform vibrationKnob;
        [SerializeField] Button restart;
        [SerializeField] Button close;
        [Tooltip("Card height with the Restart button (in a stage) and without it (main menu).")]
        [SerializeField] Vector2 cardHeight = new Vector2(860, 650);
        [SerializeField] float knobTravel = 44f;

        System.Action onRestart;
        float anim, knob, lastPreview;

        public bool Visible => gameObject.activeSelf;

        public void Bind(System.Action restartStage)
        {
            onRestart = restartStage;
            var tap = GetComponent<CellTap>();
            if (tap == null) tap = gameObject.AddComponent<CellTap>();
            tap.OnTap = Hide; // tap outside the card
            tap.directOnly = true; // a tap on a slider must not close the window
            close.onClick.AddListener(Hide);
            restart.onClick.AddListener(() => { Hide(); onRestart(); });
            vibration.onClick.AddListener(() =>
            {
                GameSettings.Vibration = !GameSettings.Vibration;
                Haptics.Medium(); // a taste of it when switched on
                RefreshSwitch(false);
            });
            music.onValueChanged.AddListener(v => GameSettings.Music = v);
            sfx.onValueChanged.AddListener(v =>
            {
                GameSettings.Sfx = v;
                if (Time.unscaledTime - lastPreview > 0.12f) { lastPreview = Time.unscaledTime; AudioService.Play(Sound.Gem); }
            });
            gameObject.SetActive(false);
        }

        /// <summary>inStage: show Restart (only while a stage is being played).</summary>
        public void Show(bool inStage)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            restart.gameObject.SetActive(inStage);
            card.sizeDelta = new Vector2(card.sizeDelta.x, inStage ? cardHeight.x : cardHeight.y);
            music.SetValueWithoutNotify(GameSettings.Music);
            sfx.SetValueWithoutNotify(GameSettings.Sfx);
            RefreshSwitch(true);
            anim = 1f;
            AudioService.Play(Sound.Popup);
        }

        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            GameSettings.Save();
            gameObject.SetActive(false);
        }

        void RefreshSwitch(bool snap)
        {
            bool on = GameSettings.Vibration;
            vibrationTrack.color = on ? Palette.Accent : Palette.Theme.trackFuture;
            if (snap) knob = on ? 1f : 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            knob = Mathf.MoveTowards(knob, GameSettings.Vibration ? 1f : 0f, dt * 8f);
            vibrationKnob.anchoredPosition = new Vector2(Mathf.Lerp(-knobTravel, knobTravel, Mathf.SmoothStep(0, 1, knob)), 0);
            if (anim <= 0 || card == null) return;
            anim = Mathf.MoveTowards(anim, 0, dt * 5f);
            float t = 1f - anim;
            float back = 1f + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2); // ease-out-back
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, back);
        }
    }
}
