using PaymentManagement;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using DG.Tweening;

public class GameCompleteManager : MonoBehaviour {
    [SerializeField] GameCompletePanel gameCompletePanel;
    [SerializeField] FinalCalorieReceiver finalCalorie;
    [SerializeField] private Image gameFinishInfoImage;
    
    public enum GameFinishType {
        OutOfHealth,
        OutOfTime,
        OutOfBoost,
        Extra1,
        Extra2
    }

    [System.Serializable]
    private class GameFinishInfo {
        public GameFinishType gameFinishType;
        public Sprite sprite;
    }

    [SerializeField] private bool showGameFinishInfoImage;
    [SerializeField] private List<GameFinishInfo> gameFinishInfos;

    public enum Modes {
        leftRightUDP,
        doubleHandsUDP,
        singleHandUDP,
        JumpUDP,
        swimming,
        boxing
    }


    [Header("Mode Range")]
    public Vector2 brickBreakerRange = new Vector2(2.3f, 7.9f);      // x = min, y = max
    public Vector2 fruitNinjaRange = new Vector2(2.4f, 6.8f);
    public Vector2 tableTennisRange = new Vector2(2.1f, 4.2f);
    public Vector2 hurdleRange = new Vector2(4.7f, 8.9f);
    public Vector2 swimmingRange = new Vector2(4.2f, 6.3f);
    public Vector2 boxingRange = new Vector2(5.8f, 8.4f);

    [Header("Settings")]
    public Modes currentMode = Modes.leftRightUDP;

    public static float StartingTimer;

    [RuntimeInitializeOnLoadMethod]
    public static void InitializeGameCompletedManager() {
        StartingTimer = Time.time;
    }

    /// <summary>
    /// Awake is called when the script instance is being loaded.
    /// </summary>
    public void ShowGameCompletePanel(GameCompleteData gameCompleteData, GameFinishType gameFinishType) {
        gameCompleteData.calorieLable = "Calories*";

        // initializing this before bcoz we want to unsub and sub and then wait
        finalCalorie.InitializeFinalCalorieReciever();

        Sprite gameOverInfoSprite = null;

        bool gotSprite = false;

        foreach (GameFinishInfo finishInfo in gameFinishInfos) {
            if(gameFinishType == finishInfo.gameFinishType) {
                gameOverInfoSprite = finishInfo.sprite;
                gotSprite = true;
                break;
            }
        }

        gameFinishInfoImage.sprite = gameOverInfoSprite;
        gameFinishInfoImage.gameObject.SetActive(true);

        gameObject.SetActive(true);

        Sequence seq = DOTween.Sequence();

        if (showGameFinishInfoImage && gotSprite) {
            seq.Append(gameFinishInfoImage.rectTransform.SlideInUI(Vector2.left));
            seq.AppendInterval(1.5f);
            seq.Append(gameFinishInfoImage.rectTransform.SlideOutUI(Vector2.left));
            seq.AppendCallback(() => {
                gameCompleteData.caloriesBurned = finalCalorie.ReceiveCalories();
                float totalTime = Time.time - StartingTimer;

                gameCompleteData.fitnessLevel = CalculateFitnessLevel(GetMinMax(currentMode), gameCompleteData.caloriesBurned, totalTime);
                gameCompleteData.fitnessLevel = Mathf.Clamp(gameCompleteData.fitnessLevel, 0.1f, 1f);

                gameCompletePanel.Show(gameCompleteData);
                gameCompletePanel.gameObject.SetActive(true);
            });

        } else {
            gameFinishInfoImage.gameObject.SetActive(false);

            seq.AppendInterval(.65f);
            seq.AppendCallback(() => {
                gameCompleteData.caloriesBurned = finalCalorie.ReceiveCalories();
                float totalTime = Time.time - StartingTimer;

                gameCompleteData.fitnessLevel = CalculateFitnessLevel(GetMinMax(currentMode), gameCompleteData.caloriesBurned, totalTime);
                gameCompleteData.fitnessLevel = Mathf.Clamp(gameCompleteData.fitnessLevel, 0.1f, 1f);

                gameCompletePanel.Show(gameCompleteData);
                gameCompletePanel.gameObject.SetActive(true);
            });
        }


    }

    Vector2 GetMinMax(Modes modes) {

        float min = 0f;
        float max = 1f;

        switch (modes) {
            case Modes.leftRightUDP:
                min = brickBreakerRange.x;
                max = brickBreakerRange.y;
                break;

            case Modes.doubleHandsUDP:
                min = fruitNinjaRange.x;
                max = fruitNinjaRange.y;
                break;

            case Modes.singleHandUDP:
                min = tableTennisRange.x;
                max = tableTennisRange.y;
                break;

            case Modes.JumpUDP:
                min = hurdleRange.x;
                max = hurdleRange.y;
                break;

            case Modes.swimming:
                min = swimmingRange.x;
                max = swimmingRange.y;
                break;

            case Modes.boxing:
                min = boxingRange.x;
                max = boxingRange.y;
                break;

        }

        return new Vector2(min, max);
    }

    float CalculateFitnessLevel(Vector2 minMax, float calories, float totalTime) {
        float minVal = minMax.x;
        float maxVal = minMax.y;
        return Mathf.Clamp01((calories / (totalTime / 60)) - minVal / (maxVal - minVal));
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