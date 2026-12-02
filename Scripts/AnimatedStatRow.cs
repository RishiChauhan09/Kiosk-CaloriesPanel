using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace PaymentManagement
{

    /// <summary>
    /// One row of the results card: [icon] [label] [count-up number] + an underline that sweeps out.
    /// Handles its own slide-in + fade entrance, rolls its number, then grows the underline on X.
    ///
    /// Rows with no number (e.g. the fitness row) still slide/fade in and sweep their underline;
    /// just leave 'number' empty.
    ///
    /// Expected children (assign in Inspector):
    ///   - icon      : Image (trophy/flame/flag/runner)   [optional]
    ///   - label     : TMP_Text                           [optional]
    ///   - number    : CountUpNumber (KCAL/PTS go in its suffix) [optional]
    ///   - underline : RectTransform that scales X 0 → underlineTargetX  [optional]
    /// </summary>
    [DisallowMultipleComponent]
    public class AnimatedStatRow : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform content;   // the thing that slides in; usually this row's RectTransform
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private CountUpNumber number;

        [Header("Underline")]
        [Tooltip("Underline RectTransform. Stays in place; only its X scale animates 0 → target.")]
        [SerializeField] private RectTransform underline;
        [Tooltip("Final X scale of the underline (your line used 8).")]
        [SerializeField] private float underlineTargetX = 8f;
        [SerializeField] private float underlineDuration = 0.35f;
        [SerializeField] private Ease underlineEase = Ease.OutCubic;
        [Tooltip("Play the underline swipe sound from AudioManager when it sweeps.")]
        [SerializeField] private bool playUnderlineAudio = true;

        [Header("Entrance")]
        [SerializeField] private float slideFromX = -120f;
        [SerializeField] private float slideDuration = 0.4f;
        [SerializeField] private Ease slideEase = Ease.OutBack;

        [Header("Icon pop")]
        [SerializeField] private bool popIcon = true;
        [SerializeField] private float iconPunch = 0.3f;
        [SerializeField] private float iconPunchDuration = 0.3f;

        private Vector2 restPos;
        private bool captured;

        private void Awake()
        {
            if (content == null) content = (RectTransform)transform;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            CaptureRest();
        }

        private void CaptureRest()
        {
            if (captured) return;
            restPos = content.anchoredPosition;
            captured = true;
        }

        /// <summary>Put the row in its pre-entrance state (off-screen, transparent, number 0, underline flat).</summary>
        public void PrepareHidden()
        {
            CaptureRest();
            canvasGroup.alpha = 0f;
            content.anchoredPosition = new Vector2(restPos.x + slideFromX, restPos.y);
            if (number != null) number.SetValueImmediate(0);
            if (underline != null)
            {
                Vector3 s = underline.localScale;
                underline.localScale = new Vector3(0f, s.y, s.z);
            }
        }

        /// <summary>Slide + fade the row into place. Returns the entrance Sequence.</summary>
        public Sequence PlayEntrance()
        {
            CaptureRest();

            // Swipe sound as the row enters the scene.
            //if (playUnderlineAudio && AudioManager.Instance != null)
            //    AudioManager.Instance.PlayUnderline();

            Sequence seq = DOTween.Sequence();
            seq.Append(content.DOAnchorPos(restPos, slideDuration).SetEase(slideEase));
            seq.Join(canvasGroup.DOFade(1f, slideDuration * 0.8f));
            if (popIcon && icon != null)
                seq.Join(icon.transform.DOPunchScale(Vector3.one * iconPunch, iconPunchDuration, 5, 0.7f));
            return seq;
        }

        /// <summary>Roll the number to its value. Returns the Tween (null if no number).</summary>
        public Tween PlayValue(int value)
        {
            if (number == null) return null;
            return number.SetValue(value);
        }

        /// <summary>Sweep the underline X from 0 to its target. Returns the Tween (null if no underline).</summary>
        public Tween PlayUnderline()
        {
            if (underline == null) return null;
            Vector3 s = underline.localScale;
            underline.localScale = new Vector3(0f, s.y, s.z);
            return underline.DOScaleX(underlineTargetX, underlineDuration).SetEase(underlineEase);
        }

        public void SetLabel(string text) { if (label != null) label.text = text; }

        public CountUpNumber Number => number;
        public bool HasNumber => number != null;
        public bool HasUnderline => underline != null;
    }
}