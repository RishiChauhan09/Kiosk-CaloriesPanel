using System;
using UnityEngine;
using DG.Tweening;


namespace PaymentManagement
{

    /// <summary>
    /// The conductor for the "Game Complete" results card.
    /// Runs the full casino-style staggered reveal:
    ///   1. Panel scales/bounces in.
    ///   2. Rows cascade in one-by-one (slide + fade).
    ///   3. As each row lands, its slot-reel spins up to the value.
    ///   4. The fitness bar (filled Image) fills last and reveals the remark word.
    ///   5. onRevealComplete fires (hook confetti / sound / countdown start here).
    ///
    /// This panel is PRESENTATION ONLY. The game's own GameOverPanelUI + FitnessStats
    /// still compute rank / calories / score / fitness; they just hand the numbers here
    /// via Show(...) instead of writing them to plain text.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameCompletePanel : MonoBehaviour
    {

        [Header("Row references")]
        [SerializeField] private AnimatedStatRow rankRow;
        [SerializeField] private AnimatedStatRow caloriesRow;
        [SerializeField] private AnimatedStatRow scoreRow;

        [Tooltip("The fitness row's AnimatedStatRow — so it slides/fades in like the others before its bar fills.")]
        [SerializeField] private AnimatedStatRow fitnessRow;
        [SerializeField] private FitnessBarFill fitnessBar;

        [Header("Panel container (the thing that bounces in)")]
        [SerializeField] private RectTransform panelRoot;
        [SerializeField] private CanvasGroup panelGroup;

        [Header("Timing")]
        [Tooltip("If the game feeds values via Show(data), leave this OFF so it doesn't also auto-play defaults.")]
        [SerializeField] private float startDelay = 0.15f;

        [SerializeField] private float panelPopDuration = 0.45f;
        [SerializeField] private Ease panelPopEase = Ease.OutBack;

        [Tooltip("Gap between a row's entrance finishing and its reel starting to spin.")]
        [SerializeField] private float valueSpinGap = 0.05f;

        [Tooltip("Gap between consecutive rows' entrances.")]
        [SerializeField] private float rowStagger = 0.18f;

        [Header("Optional hooks")]
        [Tooltip("Fires once the whole sequence finishes — wire confetti, sound, or the countdown start here.")]
        public UnityEngine.Events.UnityEvent onRevealComplete;
        [Tooltip("Fires at the very start — good for a 'whoosh' as the panel pops in.")]
        public UnityEngine.Events.UnityEvent onRevealStart;

        private Sequence master;

        private void OnDisable()
        {
            master?.Kill();
        }

        /// <summary>Play the reveal with runtime-supplied values (called from GameOverPanelUI).</summary>
        public void Show(GameCompleteData data)
        {
            master?.Kill();
            PrepareHidden();

            master = DOTween.Sequence();
            master.AppendInterval(startDelay);
            master.AppendCallback(() => onRevealStart?.Invoke());

            // 1. Panel bounce-in.
            if (panelRoot != null)
            {
                panelRoot.localScale = Vector3.one * 0.7f;
                master.Append(panelRoot.DOScale(1f, panelPopDuration).SetEase(panelPopEase));
            }
            if (panelGroup != null)
                master.Join(panelGroup.DOFade(1f, panelPopDuration * 0.7f));

            // 2+3. Rows cascade: each slides in, number counts up, then its underline sweeps out.
            AppendRow(master, rankRow, data.score1Lable, data.score1);
            AppendRow(master, caloriesRow, data.calorieLable, data.caloriesBurned);
            AppendRow(master, scoreRow, data.score2Lable, data.score2);

            // 4. Fitness row: same entrance as the others, then fill the bar, then its underline.
            if (fitnessRow != null)
            {
                master.AppendInterval(rowStagger);
                master.Append(fitnessRow.PlayEntrance());
                master.AppendInterval(valueSpinGap);
                if (fitnessBar != null)
                    master.Append(fitnessBar.Play(data.fitnessLevel, data.fitnessRating, data.fitnessRemark));
                Tween fu = fitnessRow.PlayUnderline();
                if (fu != null) master.Append(fu);
            }
            else if (fitnessBar != null)
            {
                // Fallback if no AnimatedStatRow on the fitness row.
                master.AppendInterval(rowStagger);
                master.Append(fitnessBar.Play(data.fitnessLevel, data.fitnessRating, data.fitnessRemark));
            }

            // 5. Done.
            master.AppendCallback(() => onRevealComplete?.Invoke());
        }

        private void AppendRow(Sequence seq, AnimatedStatRow row, string label, int value)
        {
            if (row == null) return;
            seq.AppendInterval(rowStagger);
            seq.Append(row.PlayEntrance());
            seq.AppendInterval(valueSpinGap);

            //Show Title
            row.SetLabel(label);

            // Number counts up...
            Tween count = row.PlayValue(value);
            if (count != null) seq.Append(count);

            // ...then the underline sweeps X 0 → target, after the number lands.
            Tween underline = row.PlayUnderline();
            if (underline != null) seq.Append(underline);
        }

        /// <summary>Reset everything to its pre-reveal state.</summary>
        public void PrepareHidden()
        {
            if (panelGroup != null) panelGroup.alpha = 0f;
            if (panelRoot != null) panelRoot.localScale = Vector3.one * 0.7f;

            rankRow?.PrepareHidden();
            caloriesRow?.PrepareHidden();
            scoreRow?.PrepareHidden();
            fitnessRow?.PrepareHidden();
            fitnessBar?.PrepareHidden();
        }
    }


    [Serializable]
    public struct GameCompleteData
    {
        public string score1Lable;
        public int score1;              // plain number, shown as 01 / 02 ...
        public string calorieLable;
        public int caloriesBurned;
        public string score2Lable;
        public int score2;
        [Range(0f, 1f)] public float fitnessLevel;

        [Tooltip("Fitness rating 1-10. Picks the remark tier on the bar. 0 = derive from fitnessLevel.")]
        public int fitnessRating;

        [Tooltip("Optional: force the remark word (ignores tiers). Leave empty to let the rating decide.")]
        public string fitnessRemark;
    }
}