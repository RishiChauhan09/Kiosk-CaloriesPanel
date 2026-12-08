using UnityEngine;

namespace PaymentManagement
{

    /// <summary>
    /// Manual test driver for GameCompletePanel. NOT part of the package — just for tuning.
    ///
    /// Usage:
    ///   1. Put this on any GameObject in the scene (e.g. the GameCompletePanel itself).
    ///   2. Drag your built GameCompletePanel into the 'panel' field.
    ///   3. Type the values you want to test below.
    ///   4. Enter Play mode, then either tick 'playNow' or right-click the component
    ///      header → "Play Reveal" to run the animation with these values.
    ///   5. Change values and replay as many times as you like.
    ///
    /// Fitness is rated 1-10 here (easier than 0..1); it's converted to 0..1 for the bar.
    /// </summary>
    public class PanelTester : MonoBehaviour
    {
        [Header("Panel under test")]
        [SerializeField] private GameCompleteManager gameCompleteManager;
        [SerializeField] private ServerResuestManager serverResuestManager;

        [Header("Test values")]
        [SerializeField] private string label1 = "Score";
        [SerializeField] private int rank = 1;
        [SerializeField] private string label2 = "Calories";
        [SerializeField] private int caloriesBurned = 2;
        [SerializeField] private string label3 = "Max Combo";
        [SerializeField] private int scorePoints = 400;

        [Tooltip("Fitness rating 1-10. Converted to 0..1 for the fill bar.")]
        [Range(1, 10)]
        [SerializeField] private int fitnessRating = 9;

        [Header("Trigger")]
        [Tooltip("Tick this in Play mode to run the reveal. It auto-unticks after firing.")]
        [SerializeField] private bool playNow = false;

        [Tooltip("Also play once automatically when Play mode starts.")]
        [SerializeField] private bool playOnStart = true;

        private void Start()
        {
            if (playOnStart) Play();
        }

        private void OnValidate()
        {
            // Lets the 'playNow' checkbox act like a button in Play mode.
            if (playNow && Application.isPlaying)
            {
                playNow = false;
                Play();
            }
        }

        [ContextMenu("Play Reveal")]
        public void Play()
        {
            if (gameCompleteManager == null)
            {
                Debug.LogError("[PanelTester] No GameCompletePanel assigned.");
                return;
            }

            // 1-10 → 0..1. Rating 10 = full bar, rating 1 = 0.1.
            float level = Mathf.Clamp01(fitnessRating / 10f);

            gameCompleteManager.ShowGameCompletePanel(new GameCompleteData
            {
                score1Lable = label1,
                score1 = rank,
                calorieLable = label2,
                caloriesBurned = caloriesBurned,
                score2Lable = label3,
                score2 = scorePoints,
                fitnessLevel = level,
                fitnessRating = fitnessRating,   // 1-10, picks the remark tier
            }, GameCompleteManager.GameFinishType.OutOfHealth);

            // Debug.Log($"[PanelTester] Reveal → rank {rank}, {caloriesBurned} kcal, " +
            //           $"{scorePoints} pts, fitness {fitnessRating}/10 ({level:0.00}).");
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                Debug.Log("GeneratedID : " + serverResuestManager.GenerateID());
            }
        }
    }
}