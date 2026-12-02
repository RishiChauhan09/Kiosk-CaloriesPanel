using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace PaymentManagement
{

    public class PaymentPanelManager : MonoBehaviour
    {
        [Header("Text References")]
        [SerializeField] TMP_Text originalPriceText;
        [SerializeField] TMP_Text discountedPriceText;
        [SerializeField] ServerResuestManager serverResuestManager;
        [SerializeField] GameExitManager gameExitManager;

        void OnEnable()
        {
            UpdatePriceTexts();
        }

        public void UpdatePriceTexts()
        {
            if (serverResuestManager.paymentDetailResponseData.HaveData())
            {
                originalPriceText.text = "₹" + serverResuestManager.paymentDetailResponseData.price.ToString() + "/-";
                discountedPriceText.text = "₹" + serverResuestManager.paymentDetailResponseData.replay_price.ToString() + "/-";
            }
        }

        public void PaymentRequest()
        {
            //serverResuestManager.PaymentRequestStarted();
        }


        public void OnSuccessfullyPayment()
        {
            Debug.Log("Restarting Scene...");
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void OnPaymentRequestFail()
        {
            // gameExitManager.TriggerExitSequence();
        }

        public void OnPaymentSuccessfullyCanceled()
        {
            gameExitManager.TriggerExitSequence();
        }
    }
}