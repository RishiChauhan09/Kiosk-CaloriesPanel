using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using TMPro;

public class FinalCalorieReceiver : MonoBehaviour {
    public int port = 8002;
    public TextMeshProUGUI resultsText;

    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isRunning = true;
    private int finalCalories = -1;
    private bool hasNewData = false;

    private void Start() {
        receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
        receiveThread.Start();
    }

    //private void Update() {
    //    if (hasNewData && resultsText != null) {
    //        resultsText.text = $"You burned {finalCalories} kcal!";
    //        hasNewData = false;
    //    }
    //}

    private void ReceiveLoop() {
        try {
            udpClient = new UdpClient();
            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, port));

            Debug.Log($"<color=green>[Calorie Receiver] Successfully bound and listening on port {port}</color>");

            IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);

            while (isRunning) {
                byte[] data = udpClient.Receive(ref remoteEndPoint);

                // STRICT FILTER: Must be 8 bytes total
                if (data.Length == 8) {
                    if (!BitConverter.IsLittleEndian) Array.Reverse(data);

                    int header = BitConverter.ToInt32(data, 0);

                    if (header == 777) {
                        finalCalories = BitConverter.ToInt32(data, 4);
                        Debug.Log($"<color=cyan>[Calorie Receiver] Caught final packet! Calories: {finalCalories}</color>");
                        hasNewData = true;
                    }
                }
            }
        } catch (SocketException ex) {
            if (isRunning) {
                Debug.LogError($"<color=red>[Calorie Receiver Bind Error] Port {port} unavailable: {ex.Message}. The previous game mode might not have released the port yet.</color>");
            }
        } catch (Exception ex) {
            if (isRunning) Debug.LogError($"[Calorie Receiver] Thread Error: {ex.Message}");
        }
    }

    public int ReceiveCalories() {
        return finalCalories;
    }

    private void OnDestroy() {
        isRunning = false;
        if (udpClient != null) {
            try { udpClient.Close(); } catch { }
            udpClient = null;
        }
    }
}