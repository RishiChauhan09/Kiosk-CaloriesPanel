using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;

public class ScorePanelCommunicator : MonoBehaviour
{   
    [SerializeField] CursorPointer cursorPointer;
    [Space]

    private const int ExpectedPacketSize = 18;
    private const byte StatusLostWarning = 0;
    private const byte StatusTrackingOk = 1;
    private const byte StatusTimeoutReset = 2;

    [Header("Python Dispatch Configuration")]
    [Tooltip("IP address where Python is running.")]
    public string pythonIp = "127.0.0.1";

    [Tooltip("Python main.py command receiver port.")]
    public int pythonCommandPort = 8000;

    [Tooltip("Mode index for this Python mode. Must match your MODE_FACTORIES mapping.")]
    public byte targetMode = 3;

    [Tooltip("Mode to send when unsubscribing. Set to 0 to disable.")]
    public byte fallbackMode = 9;

    [Header("Network Configuration")]
    [Tooltip("Must match Python ports['cata']; Mode3_Catalogue defaults to UDP port 8001.")]
    public int port = 8001;

    [Header("Events")]
    [Tooltip("Invoked once when Python reports tracking lost or timeout.")]
    public UnityEvent onAbandonmentAlert;

    [Tooltip("Invoked when valid tracking resumes.")]
    public UnityEvent onPlayerReturned;

    [Tooltip("Receives 0 when tracking resumes, or 404 when tracking is lost/times out.")]
    public UnityEvent<int> onVisionStatusChanged;

    [Serializable]
    public class WristPayload
    {
        public float rx = 0.5f;
        public float ry = 0.5f;
        public float lx = 0.5f;
        public float ly = 0.5f;
    }

    public WristPayload LatestData { get; private set; } = new WristPayload();
    public bool IsHandRaised { get; private set; } = false;
    // The Python packet does not carry a calibration field. This stays false unless
    // you extend the Python packet protocol to include calibration explicitly.
    public bool IsCalibrated { get; private set; } = false;
    public bool IsAbandoned { get; private set; } = false;
    public int LatestErrorCode { get; private set; } = 0;
    public byte LatestStatus { get; private set; } = StatusLostWarning;
    public bool HasReceivedPacket { get; private set; } = false;

    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isRunning;
    private readonly object lockObject = new object();

    private float sharedRx = 0.5f, sharedRy = 0.5f;
    private float sharedLx = 0.5f, sharedLy = 0.5f;
    private byte sharedStatus = StatusLostWarning;
    private string senderEndpoint = "";
    private bool hasNewData;
    private bool hasLoggedConnection;
    private bool hasLoggedFirstPacket;
    private float lastPacketLogTime;

    private void Start()
    {
        Subscribe();
    }

    private void Update()
    {
        bool newData;
        float rx, ry, lx, ly;
        byte status;
        string endpoint;

        lock (lockObject)
        {
            newData = hasNewData;
            rx = sharedRx;
            ry = sharedRy;
            lx = sharedLx;
            ly = sharedLy;
            status = sharedStatus;
            endpoint = senderEndpoint;
            hasNewData = false;
        }

        if (!newData)
            return;

        HasReceivedPacket = true;
        LatestStatus = status;

        if (!hasLoggedConnection)
        {
            hasLoggedConnection = true;
            Debug.Log($"[UDP Catalogue] Receiving Python packets from {endpoint} on local port {port}.");
        }

        if (!hasLoggedFirstPacket)
        {
            hasLoggedFirstPacket = true;
            // Debug.Log($"[UDP Catalogue] First packet decoded: status={status}, " +
            //           $"R=({rx:F3},{ry:F3}), L=({lx:F3},{ly:F3}).");

            cursorPointer.TakeInput(rx,ry);
        }

        switch (status)
        {
            case StatusLostWarning:
                // Python sends this repeatedly during its 5-second grace window.
                EnterAbandonedState(404, "Python reports that player tracking was lost.");
                return;

            case StatusTimeoutReset:
                // Python sends this when its 5-second timeout expires and then stops this mode.
                EnterAbandonedState(404, "Python tracking timeout expired; switch to screensaver.");
                return;

            case StatusTrackingOk:
                if (IsAbandoned)
                {
                    IsAbandoned = false;
                    LatestErrorCode = 0;
                    onPlayerReturned?.Invoke();
                    onVisionStatusChanged?.Invoke(0);
                    Debug.Log("[UDP Catalogue] Tracking resumed.");
                }

                LatestErrorCode = 0;
                // The current Python protocol has no calibration field. Coordinates are valid
                // for status=1, but IsCalibrated cannot be determined from this packet.
                LatestData.rx = Mathf.Clamp01(rx);
                LatestData.ry = Mathf.Clamp01(ry);
                LatestData.lx = Mathf.Clamp01(lx);
                LatestData.ly = Mathf.Clamp01(ly);

                // Rate-limited diagnostic output to avoid flooding the Unity Console.
                if (Time.unscaledTime - lastPacketLogTime >= 1.0f)
                {
                    lastPacketLogTime = Time.unscaledTime;
                    Debug.Log($"[UDP Catalogue] status=1 | R: ({LatestData.rx:F3}, {LatestData.ry:F3}) " +
                              $"| L: ({LatestData.lx:F3}, {LatestData.ly:F3})");
                }
                return;

            default:
                Debug.LogWarning($"[UDP Catalogue] Unknown status byte {status}; packet ignored.");
                return;
        }
    }

    private void EnterAbandonedState(int errorCode, string message)
    {
        LatestErrorCode = errorCode;

        if (IsAbandoned)
            return;

        IsAbandoned = true;
        onAbandonmentAlert?.Invoke();
        onVisionStatusChanged?.Invoke(errorCode);
        Debug.LogWarning($"[UDP Catalogue] {message}");
    }

    public void Subscribe()
    {
        Subscribe(targetMode);
    }

    public void Subscribe(byte modeId)
    {
        StartReceiver();
        SendModeCommand(modeId);
    }

    public void Unsubscribe()
    {
        Unsubscribe(fallbackMode);
    }

    public void Unsubscribe(byte fallbackModeId)
    {
        if (fallbackModeId > 0)
            SendModeCommand(fallbackModeId);

        StopReceiver();
    }

    public void SendModeCommand(byte modeId)
    {
        try
        {
            using (UdpClient client = new UdpClient())
            {
                byte[] commandData = { modeId };
                client.Send(commandData, commandData.Length, pythonIp, pythonCommandPort);
                Debug.Log($"[UDP Mode Command] Sent mode {modeId} to {pythonIp}:{pythonCommandPort}.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UDP Mode Command] Failed to send mode {modeId}: {ex.Message}");
        }
    }

    private void StartReceiver()
    {
        if (receiveThread != null && receiveThread.IsAlive)
            return;

        isRunning = true;
        receiveThread = new Thread(ReceiveDataLoop)
        {
            IsBackground = true,
            Name = "PythonCatalogueUdpReceiver"
        };
        receiveThread.Start();
        Debug.Log($"[UDP Catalogue] Starting UDP receiver on port {port}...");
    }

    private void StopReceiver()
    {
        isRunning = false;

        try
        {
            udpClient?.Close();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UDP Catalogue] Socket close warning: {ex.Message}");
        }

        udpClient = null;

        if (receiveThread != null && receiveThread.IsAlive)
            receiveThread.Join(500);

        receiveThread = null;
        Debug.Log($"[UDP Catalogue] Receiver stopped; port {port} released.");
    }

    private void ReceiveDataLoop()
    {
        UdpClient localClient = null;

        try
        {
            localClient = new UdpClient();
            localClient.Client.SetSocketOption(
                SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            localClient.Client.Bind(new IPEndPoint(IPAddress.Any, port));
            udpClient = localClient;

            IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);

            while (isRunning)
            {
                byte[] bytes = localClient.Receive(ref remoteEndPoint);

                if (bytes == null || bytes.Length != ExpectedPacketSize)
                {
                    // Reject malformed packets rather than silently decoding wrong offsets.
                    continue;
                }

                byte status = bytes[0];
                float rx = ReadLittleEndianFloat(bytes, 1);
                float ry = ReadLittleEndianFloat(bytes, 5);
                float lx = ReadLittleEndianFloat(bytes, 9);
                float ly = ReadLittleEndianFloat(bytes, 13);

                // Byte 17 is Python's dummy bool. It is intentionally ignored.
                if (!IsFinite(rx) || !IsFinite(ry) || !IsFinite(lx) || !IsFinite(ly))
                    continue;

                lock (lockObject)
                {
                    sharedStatus = status;
                    sharedRx = rx;
                    sharedRy = ry;
                    sharedLx = lx;
                    sharedLy = ly;
                    senderEndpoint = remoteEndPoint.ToString();
                    hasNewData = true;
                }
            }
        }
        catch (ObjectDisposedException)
        {
            // Expected when the receiver is stopped.
        }
        catch (SocketException)
        {
            // Closing the socket during shutdown can interrupt Receive().
            if (isRunning)
                Debug.LogWarning("[UDP Catalogue] Socket stopped unexpectedly. Check port conflicts.");
        }
        catch (Exception ex)
        {
            if (isRunning)
                Debug.LogError($"[UDP Catalogue] Receiver exception: {ex.Message}");
        }
        finally
        {
            localClient?.Close();
            if (ReferenceEquals(udpClient, localClient))
                udpClient = null;
        }
    }

    private static float ReadLittleEndianFloat(byte[] data, int offset)
    {
        if (BitConverter.IsLittleEndian)
            return BitConverter.ToSingle(data, offset);

        byte[] temp = new byte[4];
        Buffer.BlockCopy(data, offset, temp, 0, 4);
        Array.Reverse(temp);
        return BitConverter.ToSingle(temp, 0);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnApplicationQuit()
    {
        StopReceiver();
    }
}
