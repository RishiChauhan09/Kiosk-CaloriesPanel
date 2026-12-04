using ArcadeLX.CaloriesPanel;
using PaymentManagement;
using UnityEngine;
using System.Collections;

public class GameCompleteManager : MonoBehaviour {
    [SerializeField] GameCompletePanel gameCompletePanel;
    [SerializeField] FinalCalorieReceiver finalCalorie;

    [SerializeField] private MonoBehaviour iGameCompleteMono;
    private IGameCompletedPython igameCompletePython;

    /// <summary>
    /// Awake is called when the script instance is being loaded.
    /// </summary>
    private void Awake() {
        igameCompletePython = iGameCompleteMono.GetComponent<IGameCompletedPython>();

        if (igameCompletePython == null) {
            Debug.LogWarning("Proivde IGameCompletePython reference");
        }

        igameCompletePython.Unsubscribe();
    }

    public void ShowGameCompletePanel(GameCompleteData gameCompleteData) {
        gameObject.SetActive(true); // Must be active before starting a coroutine
        StartCoroutine(DelayedShowGamePanel(gameCompleteData));
    }

    private IEnumerator DelayedShowGamePanel(GameCompleteData gameCompleteData) {
        yield return new WaitForSeconds(.55f);

        gameCompleteData.caloriesBurned = finalCalorie.ReceiveCalories();
        gameCompletePanel.Show(gameCompleteData);
    }

}

// Copy This -------------

// [SerializeField] GameCompleteManager gameCompleteManager;

// [SerializeField] GameCompleteData gameCompleteData = new GameCompleteData
//         {
//             score1Lable = "Score",
//             score1 = 00,
//             calorieLable = "Calories Burned",
//             caloriesBurned = 0,
//             score2Lable = "Score2",
//             score2 = 00,
//         };


// public void UpdateUI()
// {
//     gameCompleteData.score1 = GameManager.Instance.GetPlayerPosition();
//     gameCompleteData.caloriesBurned = FitnessStats.Instance.GetTotalCalories();
//     gameCompleteData.score2 = GameManager.Instance.totalDistance;
//     gameCompleteData.fitnessLevel = FitnessStats.Instance.GetFitnessScoreNormalized();

//     gameCompleteManager.ShowGameCompletePanel(gameCompleteData);
// }