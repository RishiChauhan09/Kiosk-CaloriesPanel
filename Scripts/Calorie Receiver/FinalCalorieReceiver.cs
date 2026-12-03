using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using TMPro; 

public class FinalCalorieReceiver : MonoBehaviour
{
    public int port = 8002;
    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isRunning = true;
    private int finalCalories = -1;
    private bool hasNewData = false;

    private void Start()
    {
        receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
        receiveThread.Start();
    }

    //private void Update()
    //{
    //    if (hasNewData && resultsText != null) {
    //        resultsText.text = $"You burned {finalCalories} kcal!";
    //        hasNewData = false;
    //    }
    //}

    private void ReceiveLoop()
    {
        try
        {
            udpClient = new UdpClient();
            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, port));
            IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);

            while (isRunning)
            {
                byte[] data = udpClient.Receive(ref remoteEndPoint);

                // STRICT FILTER: Must be 8 bytes total
                if (data.Length == 8)
                {
                    if (!BitConverter.IsLittleEndian) Array.Reverse(data);
                    
                    int header = BitConverter.ToInt32(data, 0);
                    
                    // Verify it is the calorie packet (777) and not random gameplay data
                    if (header == 777)
                    {
                        finalCalories = BitConverter.ToInt32(data, 4);
                        hasNewData = true;
                    }
                }
            }
        }
        catch (SocketException) { }
        catch (Exception ex)
        {
            if (isRunning) Debug.LogError($"[Calorie Receiver] Error: {ex.Message}");
        }
    }

    public int ReceiveCalories() {
        return finalCalories;
    }

    private void OnDestroy()
    {
        isRunning = false;
        if (udpClient != null) udpClient.Close();
    }
}