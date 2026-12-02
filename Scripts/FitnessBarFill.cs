using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace PaymentManagement
{

    /// <summary>
    /// Fitness meter using a single FILLED Image (Image Type = Filled, Horizontal, Origin = Left).
    /// Animates fillAmount 0 -> level with easing, tints the fill red->orange->green by level,
    /// and flashes a remark word once the bar lands.
    ///
    /// The remark is chosen by RATING (1..maxRating), not the 0..1 fill. Set the tiers in the
    /// Inspector in plain rating terms, e.g. up to 4 → "Good", up to 6 → "Very Good",
    /// up to 8 → "Excellent", up to 10 → "Amazing". A tier matches when rating <= its 'uptoRating'.
    ///
    /// Setup:
    ///   - fillImage : Image with Image Type = Filled, Horizontal, Origin = Left.
    ///   - ratingLabel / ratingGroup : the remark TMP + its CanvasGroup (for fade).
    /// </summary>
    [DisallowMultipleComponent]
    public class FitnessBarFill : MonoBehaviour
    {
        [Header("Fill")]
        [Tooltip("Image with Image Type = Filled, Horizontal, Origin = Left.")]
        [SerializeField] private Image fillImage;
        [SerializeField] private float fillDuration = 0.8f;
        [SerializeField] private Ease fillEase = Ease.OutCubic;

        [Header("Colour across the bar (0 = empty end, 1 = full)")]
        [SerializeField] private bool tintByLevel = true;
        [SerializeField] private Gradient fillGradient = DefaultGradient();

        [Header("Rating label")]
        [SerializeField] private TMP_Text ratingLabel;
        [SerializeField] private CanvasGroup ratingGroup;

        [Header("Remark tiers (by rating)")]
        [Tooltip("Max rating value the bar is scored on. Your tester uses 1-10, so keep this 10.")]
        [SerializeField] private int maxRating = 10;

        [Tooltip("Edit freely. A tier wins when rating <= its 'Upto Rating'. List low → high. " +
                 "Example: 4=Good, 6=Very Good, 8=Excellent, 10=Amazing.")]
        [SerializeField]
        private RatingTier[] tiers = new RatingTier[]
        {
        new RatingTier { uptoRating = 2,  word = "POOR" },
        new RatingTier { uptoRating = 4,  word = "GOOD" },
        new RatingTier { uptoRating = 6,  word = "VERY GOOD" },
        new RatingTier { uptoRating = 8,  word = "EXCELLENT" },
        new RatingTier { uptoRating = 10, word = "AMAZING" },
        };

        [Header("Fill audio")]
        [Tooltip("Pop (via AudioManager count tick) as the bar fills, pitch rising. Same model as the number count-up.")]
        [SerializeField] private bool playFillAudio = true;
        [Tooltip("Max pops for one fill. rating 1 → ~1 pop; higher ratings capped to this, spread across the fill.")]
        [SerializeField] private int maxPops = 10;

        [Header("Label pop")]
        [SerializeField] private float labelPunch = 0.25f;
        [SerializeField] private float labelPunchDuration = 0.3f;

        [System.Serializable]
        public struct RatingTier
        {
            [Tooltip("This tier applies when rating is <= this value.")]
            public int uptoRating;
            public string word;
        }

        public int MaxRating => maxRating;

        /// <summary>Reset to empty, no animation.</summary>
        public void PrepareHidden()
        {
            if (fillImage != null) fillImage.fillAmount = 0f;
            if (ratingGroup != null) ratingGroup.alpha = 0f;
        }

        /// <summary>
        /// Fill the bar and reveal the remark.
        ///   level        : 0..1, drives the fill amount + colour.
        ///   rating       : 1..maxRating, picks the remark tier. Pass <=0 to derive from level.
        ///   overrideWord : if non-empty, forces this exact word (ignores tiers).
        /// </summary>
        public Sequence Play(float level, int rating = -1, string overrideWord = null)
        {
            level = Mathf.Clamp01(level);

            // If no rating supplied, derive one from the fill level so the word still resolves.
            if (rating <= 0) rating = Mathf.RoundToInt(level * maxRating);
            rating = Mathf.Clamp(rating, 0, maxRating);

            Sequence seq = DOTween.Sequence();

            if (fillImage != null)
            {
                fillImage.fillAmount = 0f;

                // Pop logic (same model as the count-up): one pop per step, capped.
                // Steps = rating clamped to maxPops; rating 1 → ~1 pop, rating 10 → up to maxPops.
                int totalPops = Mathf.Clamp(rating, 0, Mathf.Max(1, maxPops));
                float popStep = (totalPops > 0 && level > 0f) ? level / totalPops : float.MaxValue;
                int popsPlayed = 0;

                seq.Append(DOTween.To(
                    () => fillImage.fillAmount,
                    v =>
                    {
                        fillImage.fillAmount = v;
                        if (tintByLevel) fillImage.color = fillGradient.Evaluate(v);

                        // Pop only when the fill crosses into the next step — not every frame.
                        if (playFillAudio && totalPops > 0 && AudioManager.Instance != null)
                        {
                            int popsDue = Mathf.FloorToInt(v / popStep);
                            if (popsDue > popsPlayed)
                            {
                                popsPlayed = Mathf.Min(popsDue, totalPops);
                                float progress = (level > 0f) ? v / level : 1f;
                                AudioManager.Instance.PlayFillTick(progress);
                            }
                        }
                    },
                    level,
                    fillDuration
                ).SetEase(fillEase));
            }

            if (ratingLabel != null)
                seq.AppendCallback(() =>
                    ratingLabel.text = string.IsNullOrEmpty(overrideWord) ? ResolveWord(rating) : overrideWord);

            if (ratingGroup != null)
                seq.Append(ratingGroup.DOFade(1f, 0.25f));

            if (ratingLabel != null)
                seq.Join(ratingLabel.transform.DOPunchScale(Vector3.one * labelPunch, labelPunchDuration, 6, 0.6f));

            return seq;
        }

        /// <summary>Which word for a given rating (1..maxRating).</summary>
        public string ResolveWord(int rating)
        {
            if (tiers == null || tiers.Length == 0) return "";
            foreach (var t in tiers)
                if (rating <= t.uptoRating) return t.word;
            return tiers[tiers.Length - 1].word;
        }

        private static Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.colorKeys = new[]
            {
            new GradientColorKey(new Color(0.90f, 0.20f, 0.20f), 0f),   // red
            new GradientColorKey(new Color(0.95f, 0.65f, 0.15f), 0.5f), // orange
            new GradientColorKey(new Color(0.30f, 0.80f, 0.30f), 1f),   // green
        };
            g.alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
            return g;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (fillDuration < 0f) fillDuration = 0f;
            if (maxRating < 1) maxRating = 1;
        }
#endif
    }
}