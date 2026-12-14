using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditorInternal;
#endif

namespace FinalProject.DebugTools
{
    public sealed class RuntimeMetricsProbe : MonoBehaviour
    {
        private const float OverlayDurationSeconds = 60f;

        private string _label;
        private float _durationSeconds;
        private float _startTime;
        private float _endTime;
        private int _frames;
        private float _frameMilliseconds;

        private ProfilerRecorder _totalSent;
        private ProfilerRecorder _totalReceived;
        private ProfilerRecorder _rpcSent;
        private ProfilerRecorder _rpcReceived;
        private ProfilerRecorder _networkVariableSent;
        private ProfilerRecorder _networkVariableReceived;
        private ProfilerRecorder _gcAllocated;
        private ProfilerRecorder _mainThread;

        private long _sentTotal;
        private long _receivedTotal;
        private long _rpcSentTotal;
        private long _rpcReceivedTotal;
        private long _networkVariableSentTotal;
        private long _networkVariableReceivedTotal;
        private long _gcTotal;
        private long _gcPeak;
        private long _peakSentPerSecond;
        private long _peakReceivedPerSecond;
        private long _bucketSent;
        private long _bucketReceived;
        private float _nextBucketTime;

        private bool _running;
        private bool _showOverlay;
        private float _overlayEndTime;
        private string _overlayText = string.Empty;
        private bool _networkCountersAvailable;
        private bool _gcCounterAvailable;
        private bool _mainThreadAvailable;

        public static RuntimeMetricsProbe Begin(GameObject host, float seconds, string label)
        {
            if (host == null || seconds <= 0f)
            {
                return null;
            }

            var probe = host.GetComponent<RuntimeMetricsProbe>();
            if (probe == null)
            {
                probe = host.AddComponent<RuntimeMetricsProbe>();
            }

            probe.StartMeasurement(seconds, label);
            return probe;
        }

        private void StartMeasurement(float seconds, string label)
        {
            _label = string.IsNullOrWhiteSpace(label) ? "E7" : label;
            _durationSeconds = seconds;
            _startTime = Time.realtimeSinceStartup;
            _endTime = _startTime + seconds;
            _nextBucketTime = _startTime + 1f;
            _frames = 0;
            _frameMilliseconds = 0f;
            _sentTotal = 0L;
            _receivedTotal = 0L;
            _rpcSentTotal = 0L;
            _rpcReceivedTotal = 0L;
            _networkVariableSentTotal = 0L;
            _networkVariableReceivedTotal = 0L;
            _gcTotal = 0L;
            _gcPeak = 0L;
            _peakSentPerSecond = 0L;
            _peakReceivedPerSecond = 0L;
            _bucketSent = 0L;
            _bucketReceived = 0L;
            _showOverlay = false;

            StartRecorder(ref _totalSent, "Total Bytes Sent");
            StartRecorder(ref _totalReceived, "Total Bytes Received");
            StartRecorder(ref _rpcSent, "Rpc Bytes Sent");
            StartRecorder(ref _rpcReceived, "Rpc Bytes Received");
            StartRecorder(ref _networkVariableSent, "Network Variable Bytes Sent");
            StartRecorder(ref _networkVariableReceived, "Network Variable Bytes Received");
            _gcAllocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");

            _networkCountersAvailable = _totalSent.Valid && _totalReceived.Valid;
            _gcCounterAvailable = _gcAllocated.Valid;
            _mainThreadAvailable = _mainThread.Valid;
            _running = true;

            Debug.Log("[E7Profile] Measurement started: label=" + _label + " duration=" +
                      seconds.ToString("F1") + " s editor=" + Application.isEditor +
                      " networkCounters=" + _networkCountersAvailable +
                      " gcCounter=" + _gcCounterAvailable + ".");
            if (!_networkCountersAvailable)
            {
                Debug.Log("[E7Profile] Network counters are unavailable in this player. " +
                          "Use the Editor or a Development Build to read the Network Profiler counters.");
            }

#if UNITY_EDITOR
            if (Application.isEditor && _networkCountersAvailable)
            {
                ProfilerDriver.profileEditor = true;
                ProfilerDriver.enabled = true;
                ProfilerDriver.ClearAllFrames();
                Debug.Log("[E7Profile] Unity Profiler capture cleared for the measurement window.");
            }
#endif
        }

        private static void StartRecorder(ref ProfilerRecorder recorder, string name)
        {
            recorder = ProfilerRecorder.StartNew(ProfilerCategory.Network, name);
        }

        private void Update()
        {
            if (!_running)
            {
                if (_showOverlay && Time.realtimeSinceStartup >= _overlayEndTime)
                {
                    Destroy(gameObject);
                }

                return;
            }

            var now = Time.realtimeSinceStartup;
            if (now >= _endTime)
            {
                FinishMeasurement();
                return;
            }

            _frames++;
            _frameMilliseconds += Time.unscaledDeltaTime * 1000f;

            var sent = ReadLastValue(_totalSent);
            var received = ReadLastValue(_totalReceived);
            _sentTotal += sent;
            _receivedTotal += received;
            _rpcSentTotal += ReadLastValue(_rpcSent);
            _rpcReceivedTotal += ReadLastValue(_rpcReceived);
            _networkVariableSentTotal += ReadLastValue(_networkVariableSent);
            _networkVariableReceivedTotal += ReadLastValue(_networkVariableReceived);
            _bucketSent += sent;
            _bucketReceived += received;

            if (_gcCounterAvailable)
            {
                var allocated = _gcAllocated.LastValue;
                _gcTotal += allocated;
                if (allocated > _gcPeak)
                {
                    _gcPeak = allocated;
                }
            }

            if (now >= _nextBucketTime)
            {
                if (_bucketSent > _peakSentPerSecond)
                {
                    _peakSentPerSecond = _bucketSent;
                }

                if (_bucketReceived > _peakReceivedPerSecond)
                {
                    _peakReceivedPerSecond = _bucketReceived;
                }

                _bucketSent = 0L;
                _bucketReceived = 0L;
                _nextBucketTime += 1f;
                UpdateOverlay();
            }
        }

        private static long ReadLastValue(ProfilerRecorder recorder)
        {
            return recorder.Valid ? recorder.LastValue : 0L;
        }

        private void FinishMeasurement()
        {
            _running = false;

#if UNITY_EDITOR
            if (Application.isEditor && _networkCountersAvailable)
            {
                SaveEditorProfile();
            }
#endif

            var elapsed = Mathf.Max(0.001f, Time.realtimeSinceStartup - _startTime);
            var fps = _frames / elapsed;
            var averageFrame = _frameMilliseconds / Mathf.Max(1, _frames);
            var averageSent = _sentTotal / elapsed;
            var averageReceived = _receivedTotal / elapsed;
            var averageGc = _gcTotal / Mathf.Max(1, _frames);
            var remotePeers = 1;
            var networkManager = NetworkManager.Singleton;
            if (networkManager != null && networkManager.IsServer)
            {
                remotePeers = Mathf.Max(1, networkManager.ConnectedClientsIds.Count - 1);
            }

            LogReplicationDiagnostics();

            var rpcSentShare = _sentTotal > 0L ? 100.0 * _rpcSentTotal / _sentTotal : 0.0;
            var variableSentShare = _sentTotal > 0L ? 100.0 * _networkVariableSentTotal / _sentTotal : 0.0;

            Debug.Log("[E7Profile] Summary label=" + _label + " duration=" + elapsed.ToString("F1") +
                      " s frames=" + _frames + " fps=" + fps.ToString("F1") + ".");
            Debug.Log("[E7Profile] Network sent=" + _sentTotal + " B (" +
                      (averageSent / 1024.0).ToString("F2") + " KiB/s, peak " +
                      (_peakSentPerSecond / 1024.0).ToString("F2") + " KiB/s); received=" +
                      _receivedTotal + " B (" + (averageReceived / 1024.0).ToString("F2") +
                      " KiB/s, peak " + (_peakReceivedPerSecond / 1024.0).ToString("F2") + " KiB/s).");
            Debug.Log("[E7Profile] Breakdown sent: Rpc=" + _rpcSentTotal + " B (" +
                      rpcSentShare.ToString("F1") + "%), NetworkVariable=" +
                      _networkVariableSentTotal + " B (" + variableSentShare.ToString("F1") + "%).");
            Debug.Log("[E7Profile] Breakdown received: Rpc=" + _rpcReceivedTotal +
                      " B, NetworkVariable=" + _networkVariableReceivedTotal + " B.");
            Debug.Log("[E7Profile] Budget: " + (averageSent / 1024.0).ToString("F2") +
                      " KiB/s sent by this instance; " +
                      ((averageSent / 1024.0) / remotePeers).ToString("F2") +
                      " KiB/s per remote peer (peers=" + remotePeers + ", target < 10 KiB/s).");
            Debug.Log("[E7Profile] GC: total=" + _gcTotal + " B, avg=" + averageGc +
                      " B/frame, peak=" + _gcPeak + " B/frame, counterAvailable=" +
                      _gcCounterAvailable + ".");
            Debug.Log("[E7Profile] CPU: frame=" + averageFrame.ToString("F2") + " ms (" +
                      "mainThreadCounter=" + (_mainThreadAvailable
                          ? (_mainThread.LastValue * 0.000001).ToString("F2") + " ms"
                          : "unavailable") + ").");

            DisposeRecorder(ref _totalSent);
            DisposeRecorder(ref _totalReceived);
            DisposeRecorder(ref _rpcSent);
            DisposeRecorder(ref _rpcReceived);
            DisposeRecorder(ref _networkVariableSent);
            DisposeRecorder(ref _networkVariableReceived);
            DisposeRecorder(ref _gcAllocated);
            DisposeRecorder(ref _mainThread);

            _showOverlay = true;
            _overlayEndTime = Time.realtimeSinceStartup + OverlayDurationSeconds;
            UpdateOverlay();
        }

#if UNITY_EDITOR
        private void SaveEditorProfile()
        {
            try
            {
                var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "profiles"));
                Directory.CreateDirectory(directory);
                var fileName = "e7-" + Sanitize(_label) + ".data";
                var path = Path.Combine(directory, fileName);
                ProfilerDriver.enabled = false;
                ProfilerDriver.SaveProfile(path);
                var size = File.Exists(path) ? new FileInfo(path).Length : 0L;
                Debug.Log("[E7Profile] Unity Profiler data saved: " + path + " (" + size + " bytes).");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[E7Profile] Could not save the Unity Profiler data: " + exception.Message);
            }
        }

        private static string Sanitize(string value)
        {
            var result = value;
            foreach (var invalid in Path.GetInvalidFileNameChars())
            {
                result = result.Replace(invalid, '-');
            }

            return string.IsNullOrWhiteSpace(result) ? "session" : result;
        }
#endif

        private static void DisposeRecorder(ref ProfilerRecorder recorder)
        {
            recorder.Dispose();
        }

        private static void LogReplicationDiagnostics()
        {
            var networkManager = NetworkManager.Singleton;
            var tickRate = networkManager != null ? networkManager.NetworkConfig.TickRate : 0;
            var transforms = FindObjectsByType<NetworkTransform>(FindObjectsSortMode.None);
            var parts = transforms.Select(transform =>
                transform.name + " (halfFloat=" + transform.UseHalfFloatPrecision +
                ", unreliable=" + transform.UseUnreliableDeltas +
                ", rot=" + transform.SyncRotAngleX + "/" + transform.SyncRotAngleY + "/" +
                transform.SyncRotAngleZ + ")");
            Debug.Log("[E7Profile] TickRate=" + tickRate + "; NetworkTransforms=" +
                      transforms.Length + ": " + string.Join(" | ", parts) + ".");
        }

        private void UpdateOverlay()
        {
            var elapsed = Mathf.Max(0.001f, Time.realtimeSinceStartup - _startTime);
            var sent = (_sentTotal / 1024.0).ToString("F1", CultureInfo.InvariantCulture);
            var received = (_receivedTotal / 1024.0).ToString("F1", CultureInfo.InvariantCulture);
            var gc = _gcTotal.ToString("N0", CultureInfo.InvariantCulture);
            var avgGc = (_gcTotal / Mathf.Max(1, _frames)).ToString("F0", CultureInfo.InvariantCulture);
            _overlayText = "E7 profile: " + _label + "\n" +
                           "Sent " + sent + " KiB / " + (elapsed).ToString("F1") + " s\n" +
                           "Received " + received + " KiB\n" +
                           "GC " + gc + " B (avg " + avgGc + " B/frame)\n" +
                           (_networkCountersAvailable ? "Network Profiler counters: ON" : "Network counters: unavailable");
        }

        private void OnGUI()
        {
            if (!_showOverlay)
            {
                return;
            }

            GUI.Box(new Rect(12f, Screen.height - 184f, 430f, 172f), string.Empty);
            GUI.Label(new Rect(22f, Screen.height - 176f, 410f, 156f), _overlayText);
        }
    }
}
