using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Synapse.Networking.Models;

namespace Synapse.Managers;

[UsedImplicitly]
internal class TimeSyncManager : IDisposable
{
    private const int MAX_TIMEOUT = 10000;
    private const int PING_INTERVAL = 10000;

    private readonly CancellationTokenManager _cancellationTokenManager;
    private readonly RollingAverage _latency = new(30);
    private readonly NetworkManager _networkManager;
    private readonly RollingAverage _serverOffset = new(30);
    private readonly Stopwatch _stopwatch = new();
    private CancellationTokenSource _cancelPingTimeout = new();

    private bool? _didSyncSucceed;
    private TaskCompletionSource<object?>? _pingTask;

    private TimeSyncManager(NetworkManager networkManager, CancellationTokenManager cancellationTokenManager)
    {
        _networkManager = networkManager;
        _cancellationTokenManager = cancellationTokenManager;
        networkManager.PongReceived += Pong;
        networkManager.Connecting += OnConnecting;
        networkManager.Disconnected += OnDisconnected;
    }

    internal event Action<bool>? Synced
    {
        add
        {
            if (_didSyncSucceed != null)
            {
                value?.Invoke(_didSyncSucceed.Value);
                return;
            }

            SyncedBacking += value;
        }

        remove => SyncedBacking -= value;
    }

    private event Action<bool>? SyncedBacking;

    internal float ElapsedSeconds => _stopwatch.ElapsedMilliseconds * 0.001f;

#if LEGATO_BEFORE_MULTIPLAYER
    internal float Latency => _latency.CurrentAverage;

    internal float Offset => _serverOffset.CurrentAverage + Latency;
#else
    internal float Latency => _latency.currentAverage;

    internal float Offset => _serverOffset.currentAverage + Latency;
#endif

    internal float SyncTime => ElapsedSeconds + Offset;

    public void Dispose()
    {
        _networkManager.PongReceived -= Pong;
        _networkManager.Connecting -= OnConnecting;
        _networkManager.Disconnected -= OnDisconnected;
        _cancellationTokenManager.Dispose();
    }

    internal void OnConnecting(ConnectingStage connectingStage, int retries)
    {
        if (connectingStage == ConnectingStage.ReceivingData)
        {
            _ = StartSync();
        }
    }

    internal void OnDisconnected(string _)
    {
        _cancellationTokenManager.Cancel();
        _cancelPingTimeout.Cancel();
        _stopwatch.Stop();
        _pingTask?.TrySetCanceled();
        _pingTask = null;
        _didSyncSucceed = null;
    }

    internal async Task Ping()
    {
        _cancelPingTimeout.Cancel();
        _cancelPingTimeout = new CancellationTokenSource();
        _pingTask?.SetResult(null);
        _pingTask = new TaskCompletionSource<object?>();
        _ = _networkManager.Send(ServerOpcode.Ping, ElapsedSeconds);
        _ = Timeout(MAX_TIMEOUT, _cancelPingTimeout.Token);
        await _pingTask.Task;
    }

    internal async Task StartSync()
    {
        _latency.Reset();
        _serverOffset.Reset();
        _stopwatch.Restart();

        await Ping();
        bool success = Latency < MAX_TIMEOUT;
        _didSyncSucceed = success;
        SyncedBacking?.Invoke(success);
        SyncedBacking = null;

        if (success)
        {
            _ = PingLoop(PING_INTERVAL, _cancellationTokenManager.Reset());
        }
    }

    private async Task PingLoop(int millisecondLoop, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await Ping();
            await Task.Delay(millisecondLoop, cancellationToken);
        }
    }

    private void Pong(float sentLocalTime, float serverTime)
    {
        float roundTrip = ElapsedSeconds - sentLocalTime;
        _serverOffset.Update(serverTime - ElapsedSeconds);
        UpdateLatency(roundTrip * 0.5f);
    }

    private async Task Timeout(int milliseconds, CancellationToken cancellationToken)
    {
        await Task.Delay(milliseconds, cancellationToken);
        UpdateLatency(milliseconds * 0.001f);
    }

    private void UpdateLatency(float value)
    {
        _cancelPingTimeout.Cancel();
        if (_pingTask == null)
        {
            return;
        }

        _latency.Update(value);
        TaskCompletionSource<object?>? task = _pingTask;
        _pingTask = null;
        task.SetResult(null);
    }

#if LEGATO_BEFORE_MULTIPLAYER
    private sealed class RollingAverage(int window)
    {
        private readonly long[] _samples = new long[window];
        private int _nextIndex;
        private int _count;
        private long _totalMilliseconds;

        internal float CurrentAverage => _count == 0 ? 0f : (float)(_totalMilliseconds / (1000d * _count));

        internal void Update(float seconds)
        {
            if (_count == _samples.Length)
            {
                _totalMilliseconds -= _samples[_nextIndex];
            }
            else
            {
                _count++;
            }

            long milliseconds = (long)(seconds * 1000f);
            _samples[_nextIndex] = milliseconds;
            _totalMilliseconds += milliseconds;
            _nextIndex = (_nextIndex + 1) % _samples.Length;
        }

        internal void Reset()
        {
            _nextIndex = 0;
            _count = 0;
            _totalMilliseconds = 0;
        }
    }
#endif
}
