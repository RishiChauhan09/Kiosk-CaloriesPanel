using UnityEngine;

namespace PaymentManagement
{
    /// <summary>
    /// Simple audio hub for the panel SFX. One AudioSource, a few one-shot clips.
    /// Singleton so CountUpNumber / AnimatedStatRow can fire sounds without wiring
    /// a reference into every object.
    ///
    /// - PlayCountTick(progress): the rising "pop" while a number rolls. Pitch climbs
    ///   from countPitchMin → countPitchMax as progress goes 0 → 1, so it sounds like it's
    ///   speeding toward the final value. Throttled so it never machine-guns.
    /// - PlayUnderline(): the swipe when an underline sweeps out.
    ///
    /// Put this on an "AudioManager" GameObject with an AudioSource, assign the clips.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Source")]
        [Tooltip("AudioSource used for one-shots. Leave Play On Awake OFF, Loop OFF.")]
        [SerializeField] private AudioSource source;

        [Header("Clips")]
        [SerializeField] private AudioClip countTick;
        //[SerializeField] private AudioClip underlineSwipe;
        //[Tooltip("Separate pop clip for the fitness bar fill.")]
        [SerializeField] private AudioClip fillTick;

        [Header("Count tick")]
        [Tooltip("Pitch at the start of a count-up (progress 0).")]
        [SerializeField] private float countPitchMin = 0.9f;
        [Tooltip("Pitch at the end of a count-up (progress 1).")]
        [SerializeField] private float countPitchMax = 1.6f;
        [SerializeField][Range(0f, 1f)] private float countVolume = 0.7f;

        [Header("Fill tick (fitness bar)")]
        [SerializeField] private float fillPitchMin = 0.9f;
        [SerializeField] private float fillPitchMax = 1.6f;
        [SerializeField][Range(0f, 1f)] private float fillVolume = 0.7f;

        [Header("Underline / row-enter swipe")]
        [SerializeField][Range(0f, 1f)] private float underlineVolume = 0.8f;
        [Tooltip("Random pitch spread so rapid consecutive row-enter swipes each stay distinct.")]
        [SerializeField][Range(0f, 0.3f)] private float underlinePitchJitter = 0.08f;

        private void Awake()
        {
            // Last one wins is fine here; this isn't a persist-across-scenes manager.
            Instance = this;
            if (source == null) source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>One pop per count step. progress 0..1 drives the pitch (rises toward the target).</summary>
        public void PlayCountTick(float progress)
        {
            if (countTick == null || source == null) return;
            float pitch = Mathf.Lerp(countPitchMin, countPitchMax, Mathf.Clamp01(progress));
            // PlayOneShot ignores source.pitch, so set it on the source for the shot.
            source.pitch = pitch;
            source.PlayOneShot(countTick, countVolume);
        }

        /// <summary>Pop for the fitness bar fill. Own clip/pitch, separate from the count tick.</summary>
        public void PlayFillTick(float progress)
        {
            if (fillTick == null || source == null) return;
            source.pitch = Mathf.Lerp(fillPitchMin, fillPitchMax, Mathf.Clamp01(progress));
            source.PlayOneShot(fillTick, fillVolume);
        }

        /// <summary>One-shot swipe, played as a row enters. Slight random pitch so rapid
        /// consecutive rows each stay audible instead of overlapping into one.</summary>
        //public void PlayUnderline()
        //{
        //    if (source == null) { Debug.LogWarning("[AudioManager] No AudioSource."); return; }
        //    if (underlineSwipe == null) { Debug.LogWarning("[AudioManager] underlineSwipe clip not assigned."); return; }
        //    source.pitch = 1f + Random.Range(-underlinePitchJitter, underlinePitchJitter);
        //    source.PlayOneShot(underlineSwipe, underlineVolume);
        //}
    }
}