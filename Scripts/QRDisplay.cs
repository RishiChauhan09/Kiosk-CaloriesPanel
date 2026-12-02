using System.IO;
using UnityEngine;
using UnityEngine.UI;



namespace PaymentManagement
{

    public class QRDisplay : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private RawImage qrDisplay;

        [Header("QR file location")]
        [SerializeField] private string qrPath = "/tmp/kiosk_qr.png";

        [Header("Auto-reload")]
        [SerializeField] private bool autoReload = true;
        [SerializeField] private float checkInterval = 1f;

        private System.DateTime lastWriteTime;
        private float timer;

        private void Awake()
        {
            qrPath = "/tmp/kiosk_qr.png";
        }

        //private void Start() => TryLoad();

        private void Update()
        {
            if (!autoReload) return;
            timer += Time.deltaTime;
            if (timer < checkInterval) return;
            timer = 0f;

            if (File.Exists(qrPath) && File.GetLastWriteTime(qrPath) != lastWriteTime)
                TryLoad();
        }

        public void ShowQR() => TryLoad();

        private void TryLoad()
        {
            if (!File.Exists(qrPath))
            {
                Debug.LogError($"[QRDisplay] File not found: {qrPath}");
                return;
            }

            byte[] bytes;
            try { bytes = File.ReadAllBytes(qrPath); }
            catch (System.Exception e)
            {
                Debug.LogError($"[QRDisplay] Read failed: {e.Message}");
                return;
            }

            if (bytes == null || bytes.Length == 0)
            {
                Debug.LogWarning("[QRDisplay] File empty, skipping.");
                return;
            }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                Debug.LogError("[QRDisplay] LoadImage failed — not a valid PNG?");
                Destroy(tex);
                return;
            }
            tex.filterMode = FilterMode.Point;

            if (qrDisplay.texture != null) Destroy(qrDisplay.texture);
            qrDisplay.texture = tex;
            lastWriteTime = File.GetLastWriteTime(qrPath);

            Debug.Log($"[QRDisplay] Loaded OK ({tex.width}x{tex.height}).");
        }
    }
}