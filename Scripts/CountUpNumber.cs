using UnityEngine;
using TMPro;
using DG.Tweening;

namespace PaymentManagement
{

    /// <summary>
    /// Smooth casino-style count-up on a single TMP text.
    /// SetValue(400) rolls the displayed number from 0 up to 400 with easing (fast then
    /// slow at the end), then punch-scales when it lands. Optional zero-pad (rank "01")
    /// and prefix/suffix baked into the display.
    ///
    /// Place on a GameObject with a TMP_Text (auto-found if not assigned).
    /// No masks, no digit strips — just one text field.
    /// </summary>
    [DisallowMultipleComponent]
    public class CountUpNumber : MonoBehaviour
    {
        [Header("Reference")]
        [SerializeField] private TMP_Text label;

        [Header("Count-up")]
        [SerializeField] private float duration = 0.9f;
        [SerializeField] private Ease ease = Ease.OutCubic;

        [Header("Display")]
        [Tooltip("Zero-pad to this many digits (e.g. 2 → '01'). 0 = no padding.")]
        [SerializeField] private int zeroPadTo = 0;
        [SerializeField] private string prefix = "";
        [SerializeField] private string suffix = "";

        [Header("Audio")]
        [Tooltip("Fire the rising count tick from AudioManager as the number rolls.")]
        [SerializeField] private bool playCountAudio = true;
        [Tooltip("Max number of pops for one count-up. value 1 → 1 pop; a big value is capped to this, " +
                 "spread evenly across the roll (not one-per-number).")]
        [SerializeField] private int maxPops = 12;

        [Header("Land punch")]
        [SerializeField] private bool punchOnLand = true;
        [SerializeField] private float punchScale = 0.25f;
        [SerializeField] private float punchDuration = 0.25f;

        private Tween activeTween;
        private int shownValue;

        private void Awake()
        {
            if (label == null) label = GetComponent<TMP_Text>();
            if (label == null) label = GetComponentInChildren<TMP_Text>();
        }

        /// <summary>Instantly show a value, no animation.</summary>
        public void SetValueImmediate(int value)
        {
            activeTween?.Kill();
            shownValue = value;
            Render(value);
        }

        /// <summary>
        /// Roll from 0 up to <paramref name="value"/>. Returns a Tween so the panel can chain it.
        /// </summary>
        public Tween SetValue(int value)
        {
            activeTween?.Kill();
            shownValue = 0;
            Render(0);

            int target = value;

            // How many pops total: one per unit up to maxPops, then capped.
            // value 1 → 1 pop; value 300 → maxPops pops spread across the roll.
            int totalPops = Mathf.Clamp(Mathf.Abs(target), 0, Mathf.Max(1, maxPops));
            // The value interval that earns the next pop.
            float popStep = (totalPops > 0) ? (float)Mathf.Abs(target) / totalPops : float.MaxValue;
            int popsPlayed = 0;

            Sequence seq = DOTween.Sequence();
            seq.Append(
                DOTween.To(() => shownValue, v =>
                {
                    shownValue = v;
                    Render(v);

                    // Pop only when we've crossed into the next pop step — NOT every frame.
                    if (playCountAudio && totalPops > 0 && AudioManager.Instance != null)
                    {
                        int popsDue = Mathf.FloorToInt(Mathf.Abs(v) / popStep);
                        if (popsDue > popsPlayed)
                        {
                            popsPlayed = Mathf.Min(popsDue, totalPops);
                            float progress = (target != 0) ? (float)v / target : 1f;
                            AudioManager.Instance.PlayCountTick(progress);
                        }
                    }
                }, value, duration).SetEase(ease)
            );

            if (punchOnLand)
                seq.Append(transform.DOPunchScale(Vector3.one * punchScale, punchDuration, 6, 0.6f));

            activeTween = seq;
            return seq;
        }

        private void Render(int value)
        {
            if (label == null) return;
            string num = (zeroPadTo > 0) ? value.ToString("D" + zeroPadTo) : value.ToString();
            label.text = prefix + num + suffix;
        }

        public int Value => shownValue;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (duration < 0f) duration = 0f;
            if (zeroPadTo < 0) zeroPadTo = 0;
        }
#endif
    }
}