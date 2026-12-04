using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using TMPro;

public class FinalCalorieReceiver : MonoBehaviour {
    public int port = 8001;

    [Header("Python Dispatch Configuration")]
    [Tooltip("IP address where Python is running.")]
    public string pythonIp = "127.0.0.1";

    [Tooltip("Port where Python listens for Mode switch commands (main.py UDP_RECV_PORT = 8000).")]
    public int pythonCommandPort = 8000;

    [Tooltip("Mode index for Swimming (Mode 7 in Python MODE_FACTORIES).")]
    public byte targetMode = 7;

    [Header("Network Configuration")]
    [Tooltip("Must match UDP_Game_Port (8002) in your Python script.")]

    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isRunning = false;
    private int finalCalories = -1;
    private bool hasNewData = false;
    private int fallbackMode = 9;

    public void InitializeFinalCalorieReciever() {
        Unsubscribe();
        // Automatically connect on start, or remove this line if you only want manual control
        Subscribe();
        // Invoke(nameof(ChangeModeToFallback), 3);
        SendModeCommand((byte)fallbackMode);
    }

    //private void Update() {
    //    if (hasNewData && resultsText != null) {
    //        resultsText.text = $"You burned {finalCalories} kcal!";
    //        hasNewData = false;
    //    }
    //}

    public void Subscribe() {
        if (isRunning) {
            Debug.LogWarning($"[Calorie Receiver] Already subscribed to port {port}.");
            return;
        }

        isRunning = true;
        receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
        receiveThread.Start();
        Debug.Log($"Cal recv event called");
    }

    public void Unsubscribe() {
        // if (!isRu/nning) return;

        // isRunning = false;

        // Closing the UdpClient forces the blocking udpClient.Receive() call to throw a SocketException and exit the loop cleanly
        if (udpClient != null) {
            try {
                udpClient.Close();
            } catch (Exception ex) {
                Debug.LogWarning($"[Calorie Receiver] Error while closing socket: {ex.Message}");
            }
            udpClient = null;
        }

        // Wait briefly for the background thread to finish terminating
        if (receiveThread != null && receiveThread.IsAlive) {
            receiveThread.Join(200);
            receiveThread = null;
        }

        Debug.Log($"<color=yellow>[Calorie Receiver] Unsubscribed and released port {port}</color>");
    }

    private void ReceiveLoop() {
        try {
            udpClient = new UdpClient();
            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, port));

            Debug.Log($"<color=green>[Calorie Receiver] Successfully bound and listening on port {port}</color>");

            IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);

            while (isRunning) {
                Debug.Log("Receive Loop Running");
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
            // Only log an error if we didn't intentionally close the socket via Unsubscribe()
            if (isRunning) {
                Debug.LogError($"<color=red>[Calorie Receiver Bind Error] Port {port} unavailable: {ex.Message}. The previous game mode might not have released the port yet.</color>");
                isRunning = false;
            }
        } catch (Exception ex) {
            if (isRunning) {
                Debug.LogError($"[Calorie Receiver] Thread Error: {ex.Message}");
                isRunning = false;
            }
        }
    }

    public int ReceiveCalories() {
        return finalCalories;
    }

    private void OnDestroy() {
        // Unsubscribe();
    }
    public void SendModeCommand(byte modeId) {
        try {
            using (UdpClient client = new UdpClient()) {
                byte[] commandData = new byte[] { modeId };
                client.Send(commandData, 1, pythonIp, pythonCommandPort);
                Debug.Log($"[UDP Mode Command] Successfully dispatched Mode {modeId} to Python at {pythonIp}:{pythonCommandPort}");
            }
        } catch (Exception ex) {
            Debug.LogError($"[UDP Mode Command] Failed to dispatch mode command {modeId}: {ex.Message}");
        }
    }
}