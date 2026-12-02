using System;
using System.Diagnostics;
using UnityEngine;


namespace PaymentManagement
{

    public class GameExitManager : MonoBehaviour
    {
        [Header("Signal Settings")]
        [Tooltip("Process name monitored by monitor.py")]
        [SerializeField] private string signalProcessName = "game_ending_signal";


        /// <summary>
        /// Call this method when the player triggers exit, game over, or round completion.
        /// </summary>
        public void TriggerExitSequence()   // Calling from CountDown Timer Unity Event (On Finished)
        {

            print("Game Exit Called!");
            // UnityEngine.Debug.Log($"[GameExitManager] Spawning exit signal process '{signalProcessName}'...");

            // Prevent running signal logic inside the Editor (which triggers Unity Hub when killed)
#if UNITY_EDITOR
            // UnityEngine.Debug.LogWarning("[GameExitManager] Running in Unity Editor. Signal skipped to avoid Editor shutdown.");
            print("Game Exit Called! And Detecting it as unity");
            return;
#endif

            print("Game Exit Called! And Detecting it as Current System");
            
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "/bin/bash",
                    // Executed synchronously in background process without trailing '&'
                    Arguments = $"-c \"exec -a {signalProcessName} sleep 3\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                Process.Start(psi);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[GameExitManager] Failed to launch signal: {ex.Message}");
            }
        }
    }
}