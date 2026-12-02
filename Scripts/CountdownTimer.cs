using System.Collections;
using UnityEngine;
using TMPro;
using DG.Tweening;

namespace PaymentManagement
{

    /// <summary>
    /// 2-minute (configurable) MM:SS countdown for the QR panel.
    /// On Begin():
    ///   1. The timer ROW scales up into place (entry).
    ///   2. The countdown runs from startSeconds → 0, updating MM:SS.
    ///   3. Each second the timer text does a subtle pop.
    ///   4. At 00:00 it stops (and fires onFinished if you wire it).
    ///
    /// Wiring:
    ///   - timerText : the TMP showing "00:00".
    ///   - rowToScaleIn : the RectTransform of the timer row (scales 0→1 on entry). Optional.
    ///   - Call Begin() when the QR panel has finished entering (e.g. from the transition's
    ///     completion, or a UnityEvent). Or tick autoBeginOnEnable for standalone testing.
    /// </summary>
    [DisallowMultipleComponent]
    public class CountdownTimer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TMP_Text timerText;
        [Tooltip("The timer row that scales up on entry. Leave null to skip the row scale-in.")]
        [SerializeField] private RectTransform rowToScaleIn;

        [Header("Duration")]
        [Tooltip("Total seconds. 120 = 2:00.")]
        [SerializeField] private int startSeconds = 120;
        [SerializeField] private int hideTimer = 10;

        [Header("Row entry")]
        [SerializeField] private float rowScaleInDuration = 0.4f;
        [SerializeField] private Ease rowScaleInEase = Ease.OutBack;

        [Header("Per-second pop")]
        [SerializeField] private bool popEachSecond = true;
        [SerializeField] private float popScale = 0.12f;
        [SerializeField] private float popDuration = 0.18f;

        [Header("Auto start")]
        [Tooltip("Begin automatically on enable (for testing the QR panel on its own).")]
        [SerializeField] private bool autoBeginOnEnable = false;

        [Header("Events")]
        public UnityEngine.Events.UnityEvent onFinished;

        [Header("Timer Icon Animation")]
        [SerializeField] RectTransform timerLineRect;
        [SerializeField] RectTransform qrImage;

        private Coroutine ticking;
        private Vector3 rowBaseScale;
        private bool captured;

        private void Awake()
        {
            if (rowToScaleIn != null && !captured)
            {
                rowBaseScale = rowToScaleIn.localScale;
                captured = true;
            }
        }

        private void OnEnable()
        {
            if (autoBeginOnEnable) Begin();
        }

        private void OnDisable()
        {
            if (ticking != null) StopCoroutine(ticking);
            DOTween.Kill(transform);
        }

        /// <summary>Scale the row in, then run the countdown.</summary>
        public void Begin()
        {
            if (ticking != null) StopCoroutine(ticking);
            ticking = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            // Show the starting time immediately.
            SetText(startSeconds);
            qrImage.gameObject.SetActive(true);

            // 1. Row scale-in.
            if (rowToScaleIn != null)
            {
                rowToScaleIn.localScale = Vector3.zero;
                Tween t = rowToScaleIn.DOScale(rowBaseScale == Vector3.zero ? Vector3.one : rowBaseScale,
                                               rowScaleInDuration).SetEase(rowScaleInEase);
                yield return t.WaitForCompletion();
            }

            // 2+3. Countdown with per-second pop.
            int remaining = startSeconds - hideTimer;
            while (remaining > 0)
            {
                yield return new WaitForSeconds(1f);
                remaining--;
                SetText(remaining);
                AnimateClockIcon();
                if (popEachSecond && timerText != null)
                    timerText.transform.DOPunchScale(Vector3.one * popScale, popDuration, 6, 0.6f);
            }

            qrImage.gameObject.SetActive(false);

            yield return new WaitForSeconds(hideTimer);

            // 4. Done.
            onFinished?.Invoke();
            ticking = null;
        }

        private void SetText(int totalSeconds)
        {
            if (timerText == null) return;
            int m = totalSeconds / 60;
            int s = totalSeconds % 60;
            timerText.text = $"{m:00}:{s:00}";
        }

        void AnimateClockIcon()
        {
            if (timerLineRect == null)
                return;

            timerLineRect
                .DOLocalRotate(new Vector3(0, 0, -90), 0.1f, RotateMode.LocalAxisAdd);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (startSeconds < 0) startSeconds = 0;
        }
#endif
    }
}