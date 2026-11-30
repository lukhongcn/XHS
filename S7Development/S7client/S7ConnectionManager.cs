using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using S7.Net;

/// <summary>
/// Owns the only Plc instance used by one S7client process.
/// All Plc operations are executed by one worker thread. The Plc object is
/// never exposed to callers.
/// </summary>
public sealed class S7ConnectionManager : IDisposable
{
    private readonly PlcConfig target;
    private readonly S7CommunicationConfig settings;
    private readonly BlockingCollection<PlcWorkItem> workItems;
    private readonly CancellationTokenSource workerCancellation = new CancellationTokenSource();
    private readonly object stateSync = new object();
    private readonly object disposeSync = new object();
    private readonly Action<string> log;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly long[] reconnectDelaysMs;
    private Thread workerThread;
    private Plc plc;
    private bool started;
    private bool disposing;
    private bool stopped;
    private bool resourcesDisposed;
    private bool reconnectRequested;
    private long nextReconnectTicks;
    private int reconnectFailureCount;
    private int connectionGeneration;
    private DateTime? lastSuccessfulIoUtc;
    private PlcConnectionState state = PlcConnectionState.Stopped;
    private PlcFailureKind lastFailureKind = PlcFailureKind.None;
    private string lastError;

    public S7ConnectionManager(PlcConfig target, S7CommunicationConfig settings, Action<string> log)
    {
        this.target = target ?? throw new ArgumentNullException(nameof(target));
        this.settings = settings ?? new S7CommunicationConfig();
        this.log = log;
        workItems = new BlockingCollection<PlcWorkItem>(Math.Max(4, this.settings.CommunicationQueueCapacity));
        reconnectDelaysMs = NormalizeReconnectDelays(this.settings.ReconnectDelaysMs);
    }

    public bool IsConnected
    {
        get { lock (stateSync) return state == PlcConnectionState.Connected && plc != null; }
    }

    public bool IsWorkerAlive
    {
        get { lock (stateSync) return workerThread != null && workerThread.IsAlive; }
    }

    public S7ConnectionSnapshot GetSnapshot()
    {
        lock (stateSync)
        {
            return new S7ConnectionSnapshot
            {
                State = state,
                IsConnected = state == PlcConnectionState.Connected && plc != null,
                ConnectionGeneration = connectionGeneration,
                ReconnectFailureCount = reconnectFailureCount,
                LastSuccessfulIoUtc = lastSuccessfulIoUtc,
                LastFailureKind = lastFailureKind,
                LastError = lastError
            };
        }
    }

    public void Start()
    {
        lock (stateSync)
        {
            if (started) return;
            if (disposing || stopped) throw new ObjectDisposedException(nameof(S7ConnectionManager));
            started = true;
            workerThread = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "S7 PLC communication worker"
            };
            workerThread.Start();
        }
    }

    public void Connect()
    {
        Invoke("Connect", false, false, delegate
        {
            EnsureConnectedCore(false);
            return true;
        });
    }

    public void Disconnect()
    {
        Invoke("Disconnect", false, false, delegate
        {
            reconnectRequested = false;
            CloseConnectionCore();
            lock (stateSync)
            {
                state = PlcConnectionState.Stopped;
                lastFailureKind = PlcFailureKind.None;
                lastError = null;
            }
            return true;
        });
    }

    public void Reconnect()
    {
        Invoke("Reconnect", false, false, delegate
        {
            reconnectRequested = true;
            CloseConnectionCore();
            EnsureConnectedCore(true);
            return true;
        });
    }

    public byte[] ReadBlock(int db, int byteOffset, int length)
    {
        if (length < 1) throw new ArgumentOutOfRangeException(nameof(length));
        return Invoke("Read DB" + db + "." + byteOffset + "/" + length, false, true,
            () => plc.ReadBytes(DataType.DataBlock, db, byteOffset, length));
    }

    public byte[] ReadBlock(int db, int byteOffset, int length, int expectedConnectionGeneration)
    {
        if (length < 1) throw new ArgumentOutOfRangeException(nameof(length));
        return Invoke("Read DB" + db + "." + byteOffset + "/" + length, false, true,
            expectedConnectionGeneration,
            () => plc.ReadBytes(DataType.DataBlock, db, byteOffset, length));
    }

    public void WriteBlock(int db, int byteOffset, byte[] data)
    {
        if (data == null || data.Length == 0) throw new ArgumentException("写入数据不能为空。", nameof(data));
        Invoke("Write DB" + db + "." + byteOffset + "/" + data.Length, true, true,
            delegate
            {
                plc.WriteBytes(DataType.DataBlock, db, byteOffset, data);
                return true;
            });
    }

    public void WriteBlock(int db, int byteOffset, byte[] data, int expectedConnectionGeneration)
    {
        if (data == null || data.Length == 0) throw new ArgumentException("写入数据不能为空。", nameof(data));
        Invoke("Write DB" + db + "." + byteOffset + "/" + data.Length, true, true,
            expectedConnectionGeneration,
            delegate
            {
                plc.WriteBytes(DataType.DataBlock, db, byteOffset, data);
                return true;
            });
    }

    public void WriteBit(int db, int byteOffset, int bit, bool value)
    {
        if (bit < 0 || bit > 7) throw new ArgumentOutOfRangeException(nameof(bit));
        Invoke("WriteBit DB" + db + "." + byteOffset + "." + bit, true, true,
            delegate
            {
                plc.WriteBit(DataType.DataBlock, db, byteOffset, bit, value);
                return true;
            });
    }

    public void WriteBit(int db, int byteOffset, int bit, bool value, int expectedConnectionGeneration)
    {
        if (bit < 0 || bit > 7) throw new ArgumentOutOfRangeException(nameof(bit));
        Invoke("WriteBit DB" + db + "." + byteOffset + "." + bit, true, true,
            expectedConnectionGeneration,
            delegate
            {
                plc.WriteBit(DataType.DataBlock, db, byteOffset, bit, value);
                return true;
            });
    }

    private TResult Invoke<TResult>(string operation, bool isWrite, bool ensureConnection, Func<TResult> action)
    {
        return Invoke(operation, isWrite, ensureConnection, null, action);
    }

    private TResult Invoke<TResult>(string operation, bool isWrite, bool ensureConnection,
        int? expectedConnectionGeneration, Func<TResult> action)
    {
        if (action == null) throw new ArgumentNullException(nameof(action));
        Start();

        PlcWorkItem item = null;
        item = new PlcWorkItem
        {
            Operation = operation,
            IsWrite = isWrite,
            EnsureConnection = ensureConnection,
            ExpectedConnectionGeneration = expectedConnectionGeneration,
            MarkIoSuccess = !string.Equals(operation, "Disconnect", StringComparison.OrdinalIgnoreCase),
            Action = delegate(Plc currentPlc)
            {
                if (ensureConnection) EnsureConnectedCore(false);
                ValidateExpectedConnectionGeneration(item, "before");
                object result = action();
                ValidateExpectedConnectionGeneration(item, "after");
                return result;
            }
        };
        item.AddWorkerReference();
        bool itemQueued = false;

        try
        {
            if (!workItems.TryAdd(item, Math.Max(100, settings.QueueEnqueueTimeoutMs), workerCancellation.Token))
            {
                item.ReleaseWorkerReference();
                throw new PlcCommunicationException(operation, PlcFailureKind.QueueFull, false, "PLC 通讯队列已满。", null);
            }
            itemQueued = true;
            item.Completed.Wait(workerCancellation.Token);
        }
        catch (OperationCanceledException)
        {
            if (!itemQueued) item.ReleaseWorkerReference();
            throw new PlcCommunicationException(operation, PlcFailureKind.Stopped, false, "PLC 通讯管理器已停止。", null);
        }
        catch (InvalidOperationException)
        {
            item.ReleaseWorkerReference();
            throw new PlcCommunicationException(operation, PlcFailureKind.Stopped, false, "PLC 通讯管理器已停止。", null);
        }
        finally
        {
            item.ReleaseCallerReference();
        }

        if (item.Error != null) throw item.Error;
        return (TResult)item.Result;
    }

    private void WorkerLoop()
    {
        try
        {
            while (!workerCancellation.IsCancellationRequested)
            {
                PlcWorkItem item;
                try
                {
                    item = workItems.Take(workerCancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                try
                {
                    item.Result = item.Action(plc);
                    if (item.MarkIoSuccess) MarkIoSuccess();
                }
                catch (PlcCommunicationException ex)
                {
                    item.Error = ex;
                }
                catch (Exception ex)
                {
                    item.Error = HandleOperationException(item.Operation, item.IsWrite, ex);
                }
                finally
                {
                    item.Complete(item.Error);
                    item.ReleaseWorkerReference();
                }
            }
        }
        finally
        {
            PlcWorkItem abandoned;
            while (workItems.TryTake(out abandoned))
            {
                abandoned.Complete(new PlcCommunicationException(
                    abandoned.Operation, PlcFailureKind.Stopped, false, "PLC 通讯管理器已停止。", null));
                abandoned.ReleaseWorkerReference();
            }
            // Only the worker is allowed to close/dispose Plc. If Join times
            // out, the caller must not release this object from another thread.
            CloseConnectionCore();
            lock (stateSync)
            {
                state = PlcConnectionState.Stopped;
                stopped = true;
            }
        }
    }

    private void EnsureConnectedCore(bool force)
    {
        if (disposing || stopped)
            throw new PlcCommunicationException("Connect", PlcFailureKind.Stopped, false, "PLC 通讯管理器已停止。", null);

        if (!force)
        {
            PlcFailureKind faultKind;
            string faultMessage;
            lock (stateSync)
            {
                faultKind = lastFailureKind;
                faultMessage = lastError;
            }
            if (faultKind == PlcFailureKind.Configuration)
            {
                throw new PlcCommunicationException("Connect", faultKind, false,
                    "PLC 配置错误导致自动重连停止，请修正配置后显式调用 Reconnect。"
                    + Environment.NewLine + faultMessage, null);
            }
        }

        // IsConnected is only a hint in S7.NetPlus. Once this manager has
        // successfully opened the Plc, ordinary operations use the same
        // instance and let the actual read/write determine whether it is
        // still usable.
        if (!force && !reconnectRequested && plc != null)
        {
            lock (stateSync) state = PlcConnectionState.Connected;
            return;
        }

        long nowTicks = clock.ElapsedTicks;
        if (!force && nowTicks < nextReconnectTicks)
        {
            throw new PlcCommunicationException("Connect", PlcFailureKind.Transport, false,
                "PLC 正在等待下一次重连。", null);
        }

        CloseConnectionCore();
        reconnectRequested = false;
        lock (stateSync)
        {
            state = PlcConnectionState.Connecting;
            lastFailureKind = PlcFailureKind.None;
            lastError = null;
        }

        Plc candidate = null;
        try
        {
            candidate = new Plc(CpuType.S71200, target.Ip, (short)target.Rack, (short)target.Slot)
            {
                ReadTimeout = Math.Max(100, settings.ReadTimeoutMs),
                WriteTimeout = Math.Max(100, settings.WriteTimeoutMs)
            };
            using (var openTimeout = CancellationTokenSource.CreateLinkedTokenSource(workerCancellation.Token))
            {
                openTimeout.CancelAfter(Math.Max(100, settings.ConnectTimeoutMs));
                // S7.NetPlus 0.20 uses the token for the S7 handshake. Its
                // .NET Framework implementation does not pass the token to
                // TcpClient.ConnectAsync, so an OS-level TCP connect can still
                // take longer than ConnectTimeoutMs. The single worker remains
                // blocked until that call returns; no second Plc or socket is
                // created during that period.
                candidate.OpenAsync(openTimeout.Token).GetAwaiter().GetResult();
            }
            plc = candidate;
            candidate = null;
            connectionGeneration++;
            reconnectFailureCount = 0;
            nextReconnectTicks = 0;
            lock (stateSync)
            {
                state = PlcConnectionState.Connected;
                lastFailureKind = PlcFailureKind.None;
                lastError = null;
            }
            WriteLog("PLC=" + target.Ip + " "
                + (connectionGeneration > 1 ? "TCP_RECOVERED" : "TCP_CONNECTED")
                + " generation=" + connectionGeneration);
        }
        catch (Exception ex)
        {
            if (candidate != null)
            {
                try { candidate.Close(); } catch { }
                try { ((IDisposable)candidate).Dispose(); } catch { }
            }

            PlcFailureKind kind = workerCancellation.IsCancellationRequested || disposing
                ? PlcFailureKind.Stopped : ClassifyFailure(ex);
            if (kind == PlcFailureKind.Transport || kind == PlcFailureKind.Timeout
                || kind == PlcFailureKind.Protocol)
                ScheduleReconnect(kind, ex);
            else
            {
                lock (stateSync)
                {
                    state = kind == PlcFailureKind.Stopped
                        ? PlcConnectionState.Stopped : PlcConnectionState.Faulted;
                    lastFailureKind = kind;
                    lastError = ex.ToString();
                }
            }
            WriteLog("PLC=" + target.Ip + " CONNECT_FAILED kind=" + kind + " error=" + ex);
            throw new PlcCommunicationException("Connect", kind, false, "PLC 连接失败：" + ex.Message, ex);
        }
    }

    private Exception HandleOperationException(string operation, bool isWrite, Exception exception)
    {
        PlcFailureKind kind = ClassifyFailure(exception);
        bool reconnectable = kind == PlcFailureKind.Transport
            || kind == PlcFailureKind.Timeout || kind == PlcFailureKind.Protocol;
        bool invalidate = reconnectable
            || kind == PlcFailureKind.Configuration || kind == PlcFailureKind.Protocol;
        if (invalidate) CloseConnectionCore();

        if (reconnectable) ScheduleReconnect(kind, exception);
        else
        {
            lock (stateSync)
            {
                state = kind == PlcFailureKind.Configuration
                    ? PlcConnectionState.Faulted
                    : kind == PlcFailureKind.Stopped
                        ? PlcConnectionState.Stopped : state;
                lastFailureKind = kind;
                lastError = exception.ToString();
            }
        }

        bool unknownWrite = isWrite && (kind == PlcFailureKind.Transport
            || kind == PlcFailureKind.Timeout || kind == PlcFailureKind.Protocol);
        return new PlcCommunicationException(operation, unknownWrite ? PlcFailureKind.UnknownWrite : kind,
            unknownWrite, exception.Message, exception);
    }

    private void ValidateExpectedConnectionGeneration(PlcWorkItem item, string phase)
    {
        if (!item.ExpectedConnectionGeneration.HasValue) return;
        int currentGeneration;
        bool connected;
        lock (stateSync)
        {
            currentGeneration = connectionGeneration;
            connected = state == PlcConnectionState.Connected && plc != null;
        }
        if (!connected || currentGeneration != item.ExpectedConnectionGeneration.Value)
        {
            throw new PlcCommunicationException(item.Operation, PlcFailureKind.GenerationChanged,
                item.IsWrite,
                "PLC 连接代次在通讯请求" + phase + "校验时发生变化，禁止继续使用旧请求。 expectedGeneration="
                + item.ExpectedConnectionGeneration.Value + ", currentGeneration=" + currentGeneration,
                null);
        }
    }

    private static PlcFailureKind ClassifyFailure(Exception exception)
    {
        PlcCommunicationException communicationException = exception as PlcCommunicationException;
        if (communicationException != null) return communicationException.Kind;

        Exception current = exception;
        while (current != null)
        {
            if (current is TimeoutException) return PlcFailureKind.Timeout;
            if (current is OperationCanceledException) return PlcFailureKind.Timeout;
            if (current is SocketException || current is IOException || current is ObjectDisposedException)
                return PlcFailureKind.Transport;
            current = current.InnerException;
        }

        if (exception is InvalidAddressException || exception is ArgumentException)
            return PlcFailureKind.Configuration;
        var plcException = exception as PlcException;
        if (plcException != null)
        {
            if (plcException.ErrorCode == ErrorCode.IPAddressNotAvailable)
                return PlcFailureKind.Configuration;
            if (plcException.ErrorCode == ErrorCode.ConnectionError)
                return PlcFailureKind.Transport;
            return PlcFailureKind.Protocol;
        }
        return PlcFailureKind.Protocol;
    }

    private void ScheduleReconnect(PlcFailureKind kind, Exception exception)
    {
        reconnectFailureCount++;
        int index = Math.Min(reconnectFailureCount - 1, reconnectDelaysMs.Length - 1);
        long delayMs = reconnectDelaysMs[index];
        nextReconnectTicks = clock.ElapsedTicks + (long)(delayMs * (double)Stopwatch.Frequency / 1000d);
        lock (stateSync)
        {
            state = PlcConnectionState.Reconnecting;
            lastFailureKind = kind;
            lastError = exception.ToString();
        }
        WriteLog("PLC=" + target.Ip + " RECONNECT_WAIT failure=" + reconnectFailureCount + " delayMs=" + delayMs
            + " kind=" + kind + " error=" + exception);
    }

    private void CloseConnectionCore()
    {
        Plc old = plc;
        plc = null;
        if (old == null) return;
        try { old.Close(); } catch (Exception ex) { WriteLog("PLC=" + target.Ip + " CLOSE error=" + ex.Message); }
        try { ((IDisposable)old).Dispose(); } catch (Exception ex) { WriteLog("PLC=" + target.Ip + " DISPOSE error=" + ex.Message); }
    }

    private void MarkIoSuccess()
    {
        lastSuccessfulIoUtc = DateTime.UtcNow;
        lock (stateSync)
        {
            state = PlcConnectionState.Connected;
            lastFailureKind = PlcFailureKind.None;
            lastError = null;
        }
    }

    private static long[] NormalizeReconnectDelays(long[] values)
    {
        if (values == null || values.Length == 0) return new long[] { 1000, 2000, 5000, 10000 };
        var result = new List<long>();
        foreach (long value in values) if (value > 0) result.Add(value);
        return result.Count == 0 ? new long[] { 1000, 2000, 5000, 10000 } : result.ToArray();
    }

    private void WriteLog(string message)
    {
        if (log == null) return;
        try { log(message); } catch { }
    }

    public void Dispose()
    {
        lock (disposeSync)
        {
            Thread thread;
            lock (stateSync)
            {
                if (resourcesDisposed) return;
                disposing = true;
                thread = workerThread;
            }

            try { workItems.CompleteAdding(); } catch (ObjectDisposedException) { }
            try { workerCancellation.Cancel(); } catch (ObjectDisposedException) { }
            if (thread != null && thread == Thread.CurrentThread)
            {
                WriteLog("PLC=" + target.Ip + " WORKER_STOP_REQUESTED from worker; waiting for a later cleanup call.");
                return;
            }
            if (thread != null && thread.IsAlive
                && !thread.Join(Math.Max(1000, settings.StopJoinTimeoutMs)))
            {
                // Do not touch Plc here. The worker may still be using it. A
                // later Dispose call is allowed to retry the join and cleanup.
                WriteLog("PLC=" + target.Ip + " WORKER_STOP_TIMEOUT，未释放仍在使用的连接资源。");
                return;
            }

            workerCancellation.Dispose();
            workItems.Dispose();
            lock (stateSync)
            {
                resourcesDisposed = true;
                stopped = true;
                workerThread = null;
            }
        }
    }

    private sealed class PlcWorkItem
    {
        public string Operation;
        public bool IsWrite;
        public bool EnsureConnection;
        public int? ExpectedConnectionGeneration;
        public bool MarkIoSuccess = true;
        public Func<Plc, object> Action;
        public object Result;
        public Exception Error;
        public readonly ManualResetEventSlim Completed = new ManualResetEventSlim(false);
        private int references = 1;

        public void AddWorkerReference() { Interlocked.Increment(ref references); }

        public void ReleaseCallerReference() { ReleaseReference(); }

        public void ReleaseWorkerReference() { ReleaseReference(); }

        public void Complete(Exception error)
        {
            Error = error;
            Completed.Set();
        }

        private void ReleaseReference()
        {
            if (Interlocked.Decrement(ref references) == 0) Completed.Dispose();
        }
    }
}

public enum PlcConnectionState
{
    Stopped,
    Connecting,
    Connected,
    Reconnecting,
    Faulted
}

public enum PlcFailureKind
{
    None,
    Transport,
    Timeout,
    Configuration,
    Protocol,
    QueueFull,
    UnknownWrite,
    GenerationChanged,
    Stopped
}

public sealed class PlcCommunicationException : Exception
{
    public PlcCommunicationException(string operation, PlcFailureKind kind, bool writeOutcomeUnknown, string message, Exception inner)
        : base(message, inner)
    {
        Operation = operation;
        Kind = kind;
        WriteOutcomeUnknown = writeOutcomeUnknown;
    }

    public string Operation { get; private set; }
    public PlcFailureKind Kind { get; private set; }
    public bool WriteOutcomeUnknown { get; private set; }
}

public sealed class S7ConnectionSnapshot
{
    public PlcConnectionState State { get; set; }
    public bool IsConnected { get; set; }
    public int ConnectionGeneration { get; set; }
    public int ReconnectFailureCount { get; set; }
    public DateTime? LastSuccessfulIoUtc { get; set; }
    public PlcFailureKind LastFailureKind { get; set; }
    public string LastError { get; set; }
}
