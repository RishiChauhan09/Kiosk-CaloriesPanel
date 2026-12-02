using System.Collections;
using UnityEngine;
using DG.Tweening;

namespace PaymentManagement
{

    /// <summary>
    /// Coordinates the handoff from the Game Complete card to the QR panel.
    ///
    /// Flow:
    ///   1. Game Complete runs its reveal (driven elsewhere).
    ///   2. When the reveal finishes, a 10s hold timer starts.
    ///   3. On timeout, a CROSSOVER transition plays:
    ///        - Game Complete slides DOWN and scales DOWN (exits toward the bottom).
    ///        - QR panel drops IN from above and scales UP (enters from the top).
    ///      The two overlap for a lively swap.
    ///   4. QR panel stays on screen.
    ///
    /// Wiring:
    ///   - gameCompleteRoot : RectTransform of the Game Complete card (the one that bounces in).
    ///   - qrRoot           : RectTransform of the QR panel.
    ///   - Hook StartHoldTimer() to GameCompletePanel.onRevealComplete (Inspector event),
    ///     OR tick autoHookReveal and assign gameCompletePanel to wire it automatically.
    /// </summary>
    [DisallowMultipleComponent]
    public class PanelTransitionController : MonoBehaviour
    {
        [SerializeField] bool IsOffline;
        [Header("Panels")]
        [SerializeField] private GameCompletePanel gameCompletePanel;
        [SerializeField] private ServerResuestManager serverResuestManager;
        [SerializeField] private RectTransform gameCompleteRoot;
        [SerializeField] private CanvasGroup gameCompleteGroup;

        [SerializeField] private RectTransform qrRoot;
        [SerializeField] private CanvasGroup qrGroup;

        [Tooltip("Optional: your existing QR loader. Refreshed right before the QR panel enters.")]
        [SerializeField] private QRDisplay qrDisplay;
        [SerializeField] private PaymentPanelManager paymentPanelManager;
        [SerializeField] private GameObject handController;

        [Header("Hold")]
        [Tooltip("Seconds the Game Complete card stays before the swap. Timer starts when the reveal finishes.")]
        [SerializeField] private float holdSeconds = 10f;

        [Tooltip("Auto-subscribe to gameCompletePanel.onRevealComplete so the timer starts itself.")]
        [SerializeField] private bool autoHookReveal = true;

        [Header("Exit (Game Complete → down + shrink)")]
        [Tooltip("How far down the card travels as it leaves, in local units.")]
        [SerializeField] private float exitDropDistance = 1400f;
        [SerializeField] private float exitScale = 0.6f;
        [SerializeField] private float exitDuration = 0.55f;
        [SerializeField] private Ease exitEase = Ease.InBack;

        [Header("Enter (QR → from above + scale up)")]
        [Tooltip("How far above its resting spot the QR panel starts.")]
        [SerializeField] private float enterFromAbove = 1400f;
        [SerializeField] private float enterStartScale = 0.6f;
        [SerializeField] private float enterDuration = 0.6f;
        [SerializeField] private Ease enterEase = Ease.OutBack;

        [Header("Crossover")]
        [Tooltip("Delay (s) after the exit STARTS before the QR enter begins. 0 = fully simultaneous, " +
                 "small positive = exit leads slightly. Keep below exitDuration for a true crossover.")]
        [SerializeField] private float crossoverOffset = 0.2f;

        private Vector2 gcRestPos;
        private Vector3 gcRestScale;
        private Vector2 qrRestPos;
        private Vector3 qrRestScale;
        private bool captured;
        private Sequence transition;
        private Coroutine holdRoutine;

        private void Awake()
        {
            CaptureRest();
        }

        private void OnEnable()
        {
            if (autoHookReveal && gameCompletePanel != null)
                gameCompletePanel.onRevealComplete.AddListener(StartHoldTimer);
        }

        private void OnDisable()
        {
            if (autoHookReveal && gameCompletePanel != null)
                gameCompletePanel.onRevealComplete.RemoveListener(StartHoldTimer);
            transition?.Kill();
            if (holdRoutine != null) StopCoroutine(holdRoutine);
        }

        private void CaptureRest()
        {
            if (captured) return;
            if (gameCompleteRoot != null)
            {
                gcRestPos = gameCompleteRoot.anchoredPosition;
                gcRestScale = gameCompleteRoot.localScale;
            }
            if (qrRoot != null)
            {
                qrRestPos = qrRoot.anchoredPosition;
                qrRestScale = qrRoot.localScale;
            }
            captured = true;
        }

        private void Start()
        {
            // QR starts hidden and parked above, so it's ready to drop in.
            CaptureRest();
            if (qrRoot != null)
            {
                qrRoot.gameObject.SetActive(false);
                qrRoot.anchoredPosition = new Vector2(qrRestPos.x, qrRestPos.y + enterFromAbove);
                qrRoot.localScale = qrRestScale * enterStartScale;
            }
            if (qrGroup != null) qrGroup.alpha = 0f;
        }

        /// <summary>Call this (or hook it to onRevealComplete) to begin the 10s hold → swap.</summary>
        public void StartHoldTimer()
        {
            if (holdRoutine != null) StopCoroutine(holdRoutine);
            holdRoutine = StartCoroutine(HoldThenSwap());
        }

        private IEnumerator HoldThenSwap()
        {
            // Load Payment details 10 min early
            if (!IsOffline)
                serverResuestManager.LoadPaymentDetailsDataFromServer();

            yield return new WaitForSeconds(holdSeconds);

            if (IsOffline)
                paymentPanelManager.OnPaymentSuccessfullyCanceled();
            else
            {
                PlaySwap();
            }
        }

        /// <summary>Run the crossover immediately (skip the timer). Useful for testing.</summary>
        [ContextMenu("Play Swap Now")]
        public void PlaySwap()
        {
            CaptureRest();
            transition?.Kill();

            // Refresh the QR image right before it enters (your loader, untouched).
            if (qrDisplay != null) qrDisplay.ShowQR();
            if (paymentPanelManager != null) paymentPanelManager.PaymentRequest();
            if (handController != null) handController.SetActive(true);

            // Make sure QR starts parked above + small + invisible, then activate it.
            if (qrRoot != null)
            {
                qrRoot.gameObject.SetActive(true);
                qrRoot.anchoredPosition = new Vector2(qrRestPos.x, qrRestPos.y + enterFromAbove);
                qrRoot.localScale = qrRestScale * enterStartScale;
            }
            if (qrGroup != null) qrGroup.alpha = 0f;

            transition = DOTween.Sequence();

            // --- Exit: Game Complete slides down + shrinks + fades. Starts at t=0. ---
            if (gameCompleteRoot != null)
            {
                transition.Insert(0f,
                    gameCompleteRoot.DOAnchorPosY(gcRestPos.y - exitDropDistance, exitDuration).SetEase(exitEase));
                transition.Insert(0f,
                    gameCompleteRoot.DOScale(gcRestScale * exitScale, exitDuration).SetEase(exitEase));
            }
            if (gameCompleteGroup != null)
                transition.Insert(exitDuration * 0.4f, gameCompleteGroup.DOFade(0f, exitDuration * 0.6f));

            // --- Enter: QR drops from above + scales up + fades in. Starts at crossoverOffset. ---
            float t = Mathf.Max(0f, crossoverOffset);
            if (qrRoot != null)
            {
                transition.Insert(t,
                    qrRoot.DOAnchorPosY(qrRestPos.y, enterDuration).SetEase(enterEase));
                transition.Insert(t,
                    qrRoot.DOScale(qrRestScale, enterDuration).SetEase(enterEase));
            }
            if (qrGroup != null)
                transition.Insert(t, qrGroup.DOFade(1f, enterDuration * 0.7f));

            // Hide the Game Complete object once it's fully gone (keeps it out of raycasts).
            transition.InsertCallback(exitDuration, () =>
            {
                if (gameCompleteRoot != null) gameCompleteRoot.gameObject.SetActive(false);
            });
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (holdSeconds < 0f) holdSeconds = 0f;
            if (crossoverOffset < 0f) crossoverOffset = 0f;
        }
#endif
    }
}
