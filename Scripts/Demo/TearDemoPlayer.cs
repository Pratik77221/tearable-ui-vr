using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TearableUI.Demo
{
    /// <summary>Fake music player for the demo: play/pause, progress and elapsed time keep running after a tear.</summary>
    public class TearDemoPlayer : MonoBehaviour
    {
        public Button playButton;
        public Image playIcon;
        public Sprite playSprite;
        public Sprite pauseSprite;
        public RectTransform progressFill;
        public TMP_Text elapsedLabel;
        public float length = 220f;
        public bool playing = true;

        float _time = 72f;

        void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(Toggle);
            Refresh();
        }

        public void Toggle()
        {
            playing = !playing;
            Refresh();
        }

        void Update()
        {
            if (!playing) return;
            _time = Mathf.Repeat(_time + Time.deltaTime, length);
            Refresh();
        }

        void Refresh()
        {
            if (playIcon != null) playIcon.sprite = playing ? pauseSprite : playSprite;
            if (progressFill != null) progressFill.anchorMax = new Vector2(_time / length, 1f);
            if (elapsedLabel != null)
            {
                int s = Mathf.FloorToInt(_time);
                elapsedLabel.text = $"{s / 60}:{s % 60:00}";
            }
        }
    }
}
