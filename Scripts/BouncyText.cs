using UnityEngine;
using DG.Tweening;

namespace PaymentManagement
{

    /// <summary>
    /// Gentle continuous bounce for a text (or any Transform), in place — scale only, no movement.
    /// Used for the DISCOUNT labels on the QR panel. Put one on each DISCOUNT object;
    /// give them different 'startDelay' so the two don't bounce in sync.
    /// </summary>
    [DisallowMultipleComponent]
    public class BouncyText : MonoBehaviour
    {
        [Header("Bounce")]
        [Tooltip("Peak scale at the top of the bounce (1 = normal size).")]
        [SerializeField] private float bounceScale = 1.15f;
        [Tooltip("Time for one up-and-down cycle.")]
        [SerializeField] private float cycleDuration = 0.6f;
        [SerializeField] private Ease ease = Ease.InOutSine;

        [Tooltip("Stagger so multiple labels aren't synced. Give the second DISCOUNT ~0.3.")]
        [SerializeField] private float startDelay = 0f;

        [Tooltip("Play automatically when enabled.")]
        [SerializeField] private bool playOnEnable = true;

        private Vector3 baseScale;
        private Tween bounce;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            if (playOnEnable) Play();
        }

        private void OnDisable()
        {
            Stop();
        }

        public void Play()
        {
            Stop();
            transform.localScale = baseScale;
            bounce = transform.DOScale(baseScale * bounceScale, cycleDuration)
                .SetEase(ease)
                .SetLoops(-1, LoopType.Yoyo)   // up, down, forever
                .SetDelay(startDelay);
        }

        public void Stop()
        {
            bounce?.Kill();
            bounce = null;
            transform.localScale = baseScale;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (cycleDuration < 0.05f) cycleDuration = 0.05f;
        }
#endif
    }
}