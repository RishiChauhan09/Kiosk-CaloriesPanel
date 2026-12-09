using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;


namespace PaymentManagement
{
    public class ServerResuestManager : MonoBehaviour
    {
        [SerializeField] bool Offline;

        [Header("Other References")]
        [SerializeField] PaymentPanelManager paymentPanelManager;


        [HideInInspector] public PaymentDetailResponse paymentDetailResponseData;

        const string replayInfoURL = "https://main.arcadelx.games/api/v1/games/price";
        private string TestPaymentConfirmation = "https://main.arcadelx.games/api/v1/payments/check-success?txnid=TEST_SUCCESS";
        private string DeployPaymentConfirmation = "http://127.0.0.1:5005/api/v1/payments/check-success";
        private const string HexChars = "0123456789ABCDEF";
        private string configPath = "http://127.0.0.1:5005/api/v1/payments/create-replay-qr";
        private string cancleURL = "http://127.0.0.1:5005/api/v1/payments/cancel-qr";
        CancellationTokenSource _cts;
        string gameId = "The Lost Temple";
        string kioskId = "ADLX-2026-A005";
        static string currenttxnid;


        public void LoadPaymentDetailsDataFromServer()
        {

            if(Offline)
            {
                paymentPanelManager.OnPaymentSuccessfullyCanceled();
            }

            SetupIds();
            GetPaymentDetailsFromServer();
        }

        async Task GetPaymentDetailsFromServer()
        {

            currenttxnid = GenerateID();

            PurchaseInitiate gamedata = new PurchaseInitiate(gameId, kioskId, currenttxnid);

            string senddata = JsonUtility.ToJson(gamedata);

            using UnityWebRequest request = UnityWebRequest.Post(replayInfoURL, senddata, "application/json");//for replay price
            try
            {
                await request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log($"Payment Fetched From server: {request.downloadHandler.text}");

                    string json = request.downloadHandler.text;

                    paymentDetailResponseData = JsonUtility.FromJson<PaymentDetailResponse>(json);
                    InitiatePayment();
                }
                else
                {
                    Debug.LogError(
                        $"Payment initiation failed: {request.error}"
                    );
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Payment request exception: {ex.Message}");
            }
        }

        // Generate QR
        public async Task InitiatePayment()
        {
            Debug.Log("Calling Local Api to Local Api");
            PurchaseInitiate gamedata = new PurchaseInitiate(gameId, kioskId, currenttxnid);

            string senddata = JsonUtility.ToJson(gamedata);

            using UnityWebRequest request = UnityWebRequest.Post(configPath, senddata, "application/json");
            try
            {
                await request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log($"Payment initiated successfully: {request.downloadHandler.text}");
                    await Task.Delay(1000);
                    PaymentRequestStarted();
                }
                else
                {
                    Debug.LogError(
                        $"Payment initiation failed: {request.error}"
                    );
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Payment request exception: {ex.Message}");
            }
        }

        public void PaymentRequestStarted()
        {
            OnPaymentStarted();
        }

        public void RequestCancelPayment()
        {
            OnPaymentCanceled();
        }

        async void OnPaymentStarted()
        {
            _cts = new CancellationTokenSource();
            try
            {
                string tmp = String.Empty;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                tmp = TestPaymentConfirmation;  // Windows testingC:\Users\ABC\Desktop\QR
#else
                        tmp = DeployPaymentConfirmation;                                // Linux kiosk
#endif
                Debug.Log("Lets start chcking on loop");
                var result = await WaitForConfirmationAsync(DeployPaymentConfirmation, pollIntervalSeconds: 2f, maxWaitSeconds: 120f, ct: _cts.Token);
                // var result = await CheckAsync(
                //     DeployPaymentConfirmation,
                //     10,
                //     _cts.Token);

                if (result != null && result.status == "completed")
                {

                    paymentPanelManager.OnSuccessfullyPayment();
                }
                else
                {
                    paymentPanelManager.OnPaymentRequestFail();
                }

                // Debug.Log("Payment Status : " + result.status);
            }
            catch (OperationCanceledException) { }
        }

        async void OnPaymentCanceled()
        {
            paymentPanelManager.OnPaymentSuccessfullyCanceled();
            return;

            _cts = new CancellationTokenSource();
            try
            {
                var result = await WaitForConfirmationAsync(cancleURL, pollIntervalSeconds: 2f, maxWaitSeconds: 120f, ct: _cts.Token);

                if (result != null && result.status == "completed")
                {

                    paymentPanelManager.OnPaymentSuccessfullyCanceled();
                }
                else
                {
                    // paymentPanelManager.OnPaymentRequestFail();
                    Debug.Log("Calcelation Failed || Paisa Bharke Jaa!");
                }

                // Debug.Log("Payment Status : " + result.status);
            }
            catch (OperationCanceledException) { }
        }

        public static async Task<PaymentResponseData> WaitForConfirmationAsync(
        string url,
        float pollIntervalSeconds = 5f,
        float maxWaitSeconds = 120f,
        int requestTimeoutSeconds = 10,
        int maxConsecutiveErrors = 50,
        Action<PaymentResponseData> onUpdate = null,
        CancellationToken ct = default)
        {
            float startTime = Time.realtimeSinceStartup;
            int consecutiveErrors = 0;

            while (Time.realtimeSinceStartup - startTime < maxWaitSeconds)
            {
                ct.ThrowIfCancellationRequested();

                PaymentResponseData response = await CheckAsync(url, requestTimeoutSeconds, ct);

                if (response == null)
                {
                    // Transient error: tolerate a few before giving up
                    consecutiveErrors++;
                    if (consecutiveErrors >= maxConsecutiveErrors)
                    {
                        Debug.LogError("Too many consecutive errors while checking payment.");
                        return null;
                    }
                }
                else
                {
                    consecutiveErrors = 0;
                    onUpdate?.Invoke(response);

                    if (response.status == "completed")
                    {
                        Debug.Log($"Payment successful. Game: {response.game_id}");
                        return response;
                    }

                    if (response.status == "failed")
                    {
                        Debug.Log($"Payment ended with status: {response.status}");
                        return response;
                    }

                    Debug.Log($"Payment still {response.status}, checking again in {pollIntervalSeconds}s...");
                }

                await DelayAsync(pollIntervalSeconds, ct);
            }

            Debug.LogWarning("Payment confirmation timed out.");
            return null;
        }

        private static async Task DelayAsync(float seconds, CancellationToken ct)
        {
#if UNITY_2023_1_OR_NEWER
            await Awaitable.WaitForSecondsAsync(seconds, ct);
#elif UNITY_WEBGL && !UNITY_EDITOR
        // Task.Delay is unreliable on WebGL (no threads): yield frames until time has passed
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Yield();
        }
#else
        await Task.Delay(TimeSpan.FromSeconds(seconds), ct);
#endif
        }

        public static async Task<PaymentResponseData> CheckAsync(string url, int requestTimeoutSeconds = 600, CancellationToken ct = default)
        {
            using UnityWebRequest request = UnityWebRequest.Post(url, JsonUtility.ToJson(currenttxnid), "application/json");
            // using UnityWebRequest request = UnityWebRequest.Get(url);
            request.timeout = requestTimeoutSeconds;

            var operation = request.SendWebRequest();

            while (!operation.isDone)
            {
                if (ct.IsCancellationRequested)
                {
                    request.Abort();
                    ct.ThrowIfCancellationRequested();
                }
                await Task.Yield();
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Payment API error: {request.error} | {request.downloadHandler.text}");
                return null;
            }

            string json = request.downloadHandler.text;
            Debug.Log($"Payment API response: {json}");

            try
            {
                return JsonUtility.FromJson<PaymentResponseData>(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to parse payment response: {e.Message}");
                return null;
            }
        }

        public string GenerateID()
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            byte[] bytes = new byte[3];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            StringBuilder hex = new StringBuilder(6);

            foreach (byte b in bytes)
            {
                hex.Append(HexChars[b >> 4]);
                hex.Append(HexChars[b & 0x0F]);
            }

            return $"ADLX_{timestamp}_{hex}";
        }

        void SetupIds()
        {
            GetKioskId();
            gameId = Application.productName;
        }

        public string GetKioskId()
        {
            if (kioskId != null)
            {
                return kioskId;
            }
            if (File.Exists(configPath))
            {
                string json = File.ReadAllText(configPath);
                KioskConfig config = JsonUtility.FromJson<KioskConfig>(json);

                kioskId = config.device_id;

                Debug.Log($"Kiosk ID: {kioskId}");
            }
            else
            {
                Debug.LogError($"Config file not found: {configPath}");
            }

            return kioskId;
        }

    }

    public class PurchaseInitiate
    {
        public string game_id;
        public string kiosk_id;
        public string txnid;
        public PurchaseInitiate(string gameid, string kioskid, string paymentid)
        {
            game_id = gameid;
            kiosk_id = kioskid;
            txnid = paymentid;
        }
    }

    [System.Serializable]
    public class KioskConfig
    {
        public string server_url;
        public string device_id;
        public string games_dir;
        public int heartbeat_interval_sec;
        public string os_version;
        public string build_version;
        public string agent_version;
    }

    [Serializable]
    public class PaymentDetailResponse
    {
        public string device_id;
        public string display_name;
        public string game_id;
        public string kiosk_id;
        public float price;
        public float replay_price;
        public string status;

        public bool HaveData() { return status == "success"; }
    }


    [Serializable]
    public class PaymentResponseData
    {
        public float amount;
        public bool can_start_game;
        public string device_id;
        public string game_id;
        public bool is_paid;
        public string provider;
        public string qr_id;
        public string status;
        public string txnid;
    }
}