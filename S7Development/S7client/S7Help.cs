using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml;
using XHS.BLL;
using XHS.Model;

/// <summary>
/// S7 client runtime. One runtime instance owns one configured PLC only.
/// PLC I/O is performed through S7ConnectionManager; SQL work is performed
/// by the business worker and never by the PLC communication scheduler.
/// </summary>
public sealed class S7Help : IDisposable
{
    private const string PlcResultAbnormalCode = "0";
    private const string PlcResultQualifiedCode = "1";
    private const string PlcResultUnqualifiedCode = "2";

    private readonly object lifecycleSync = new object();
    private readonly object snapshotSync = new object();
    private readonly object barcodeCacheSync = new object();
    private readonly MESHelp mesHelp = new MESHelp();
    private readonly XHSPartPartProcess partPartProcess = new XHSPartPartProcess();
    private readonly BLL.ScanFlowStep scanFlowStep = new BLL.ScanFlowStep();
    private readonly BLL.ScanFlowScanRecord scanFlowScanRecord = new BLL.ScanFlowScanRecord();
    private readonly XHS.BLL.PLCResultProcessService plcResultProcessService = new XHS.BLL.PLCResultProcessService();
    private readonly PLCResult plcResult = new PLCResult();
    private readonly object localResultFileSync = new object();
    private readonly string sessionId = Guid.NewGuid().ToString("N");

    private HeartbeatConfig runningConfig;
    private PlcConfig target;
    private Action<string> messageReceived;
    private Action<string> faultReceived;
    private S7ConnectionManager connectionManager;
    private BlockingCollection<BusinessRequest> businessQueue;
    private BlockingCollection<FeedbackCommand> feedbackQueue;
    private BlockingCollection<TestCommand> testQueue;
    private Thread communicationThread;
    private Thread businessThread;
    private Thread plcResultThread;
    private ManualResetEventSlim stopEvent;
    private bool runtimeRunning;
    private bool runtimeStopping;
    private Mutex plcInstanceMutex;
    private string plcInstanceMutexName;
    private int plcInstanceMutexOwnerThreadId;
    private long requestSequence;
    private BusinessRequest activeBarcodeRequest;
    private BusinessRequest activeSaveRequest;
    private string lastSuccessfulBarcode;
    private S7RuntimeSnapshot snapshot = S7RuntimeSnapshot.Offline("未启动");
    private bool mesBusinessHealthy;
    private string mesBusinessStatus = "未知";
    private bool plcResultProcessorHealthy;
    private string plcResultProcessorStatus = "未启用";
    private string lastCommunicationError;
    private bool lastCommunicationErrorWasReported;

    public bool IsHeartbeatMonitoring
    {
        get { lock (lifecycleSync) return runtimeRunning && communicationThread != null && communicationThread.IsAlive; }
    }

    public bool IsBarcodeMonitoring
    {
        get { lock (lifecycleSync) return runtimeRunning && communicationThread != null && communicationThread.IsAlive; }
    }

    public bool IsTestMode
    {
        get { lock (lifecycleSync) return runningConfig != null && runningConfig.TestMode; }
    }

    public bool IsDatabaseAccessAllowedInTestMode
    {
        get
        {
            lock (lifecycleSync)
                return runningConfig != null && runningConfig.AllowDatabaseAccessInTestMode;
        }
    }

    public S7RuntimeSnapshot GetSnapshot()
    {
        lock (snapshotSync) return snapshot.Clone();
    }

    public void StartHeartbeatMonitor(string configPath, Action<string> messageCallback, Action<string> faultCallback)
    {
        StartRuntime(configPath, messageCallback, faultCallback, null, null);
    }

    public void StartHeartbeatMonitor(string configPath, string moduleId, string ip,
        Action<string> messageCallback, Action<string> faultCallback)
    {
        StartRuntime(configPath, messageCallback, faultCallback, moduleId, ip);
    }

    public void StartBarcodeMonitor(string configPath, Action<string> messageCallback, Action<string> faultCallback)
    {
        // Barcode and heartbeat processing are one scheduler now. Keeping this
        // entry point preserves the existing MainForm lifecycle calls.
        StartRuntime(configPath, messageCallback, faultCallback, null, null);
    }

    public void StartBarcodeMonitor(string configPath, string moduleId, string ip,
        Action<string> messageCallback, Action<string> faultCallback)
    {
        StartRuntime(configPath, messageCallback, faultCallback, moduleId, ip);
    }

    public void StopHeartbeatMonitor() { StopRuntime(); }
    public void StopBarcodeMonitor() { StopRuntime(); }

    public void CheckHeartbeats(string configPath, Action<string> messageCallback, Action<string> faultCallback)
    {
        HeartbeatConfig config = ReadHeartbeatConfig(configPath);
        PlcConfig configuredTarget = GetSingleTarget(config);
        if (config.TestMode && !IsTestPlcAddressAllowed(config, configuredTarget))
        {
            Publish(faultCallback, "PLC=" + configuredTarget.Ip + " CHECK_HEARTBEAT rejected: 测试模式目标地址不在模拟器白名单中。 ");
            return;
        }
        try
        {
            lock (lifecycleSync)
            {
                if (runtimeRunning || runtimeStopping)
                {
                    Publish(faultCallback, "PLC=" + configuredTarget.Ip + " CHECK_HEARTBEAT rejected: runtime already owns the PLC connection.");
                    return;
                }
                AcquirePlcInstanceMutex(configuredTarget.Ip);
            }
        }
        catch (Exception ex)
        {
            Publish(faultCallback, "PLC=" + configuredTarget.Ip + " CHECK_HEARTBEAT rejected: " + ex);
            return;
        }
        S7ConnectionManager manager = new S7ConnectionManager(configuredTarget, config.Communication, messageCallback);
        try
        {
            manager.Start();
            manager.Connect();
            byte[] bytes = manager.ReadBlock(configuredTarget.Db, configuredTarget.ByteOffset, 1);
            bool nextMesHeartbeat = !IsBitSet(bytes[0], configuredTarget.MesHeartbeatBit);
            manager.WriteBit(configuredTarget.Db, configuredTarget.ByteOffset, configuredTarget.MesHeartbeatBit, nextMesHeartbeat);
            Publish(messageCallback, "PLC=" + configuredTarget.Ip + " CHECK_HEARTBEAT OK PLC="
                + (IsBitSet(bytes[0], configuredTarget.PlcHeartbeatBit) ? 1 : 0)
                + " MES_WRITE=" + (nextMesHeartbeat ? 1 : 0));
        }
        catch (Exception ex)
        {
            Publish(faultCallback, "PLC=" + configuredTarget.Ip + " CHECK_HEARTBEAT error=" + ex);
        }
        finally
        {
            manager.Dispose();
            if (!manager.IsWorkerAlive)
            {
                lock (lifecycleSync) ReleasePlcInstanceMutex();
            }
            else
            {
                Publish(faultCallback, "PLC=" + configuredTarget.Ip + " CHECK_HEARTBEAT worker stop timeout; PLC Mutex retained.");
            }
        }
    }

    public bool QueueTestBarcode(string barcode, Action<string> completed)
    {
        if (!IsTestMode) return RejectTestCommand(completed, "当前不是测试模式，禁止写入 PLC。 ");
        if (!IsTestPlcAddressAllowed()) return RejectTestCommand(completed, "测试模式只允许连接配置白名单中的模拟器地址，已拒绝 PLC 写入。 ");
        if (string.IsNullOrWhiteSpace(barcode)) return RejectTestCommand(completed, "条码不能为空。 ");
        return TryQueueTest(new TestCommand
        {
            Description = "条码请求测试",
            Action = delegate(S7ConnectionManager manager)
            {
                byte[] barcodeBytes = Encoding.ASCII.GetBytes(barcode);
                if (barcodeBytes.Length > target.Barcode.MaxLength)
                    throw new InvalidOperationException("条码长度不能超过 " + target.Barcode.MaxLength + " 字节。 ");
                byte[] block = new byte[target.Barcode.MaxLength + 2];
                block[0] = (byte)target.Barcode.MaxLength;
                block[1] = (byte)barcodeBytes.Length;
                Buffer.BlockCopy(barcodeBytes, 0, block, 2, barcodeBytes.Length);
                manager.WriteBlock(target.Barcode.Db, target.Barcode.ByteOffset, block);
                manager.WriteBit(target.Interaction.Db, target.Interaction.ByteOffset, target.Interaction.Bit, true);
                return "条码请求已发送：" + barcode;
            },
            Completed = completed
        });
    }

    public bool QueueTestRead(float testValue, int detectionResult, Action<string> completed)
    {
        if (!IsTestMode) return RejectTestCommand(completed, "当前不是测试模式，禁止写入 PLC。 ");
        if (!IsTestPlcAddressAllowed()) return RejectTestCommand(completed, "测试模式只允许连接配置白名单中的模拟器地址，已拒绝 PLC 写入。 ");
        if (detectionResult < 0 || detectionResult > 2)
            return RejectTestCommand(completed, "检测结果必须输入 0、1 或 2。 ");
        return TryQueueTest(new TestCommand
        {
            Description = "读取保存测试",
            Action = delegate(S7ConnectionManager manager)
            {
                byte[] permissionBytes = manager.ReadBlock(target.ReadPermission.Db, target.ReadPermission.ByteOffset, 1);
                if (IsBitSet(permissionBytes[0], target.ReadPermission.Bit))
                    throw new InvalidOperationException("上一次保存请求仍为 1，请先由 PLC 清零后再测试。 ");
                byte[] barcodeBytes = manager.ReadBlock(target.Barcode.Db, target.Barcode.ByteOffset, target.Barcode.MaxLength + 2);
                string barcode = mesHelp.DecodeBarcode(barcodeBytes, target.Barcode);
                if (string.IsNullOrWhiteSpace(barcode)) throw new InvalidOperationException("PLC 没有读取到二维码。 ");
                byte[] realBytes = BitConverter.GetBytes(testValue);
                if (BitConverter.IsLittleEndian) Array.Reverse(realBytes);
                manager.WriteBlock(target.TestValue.Db, target.TestValue.ByteOffset, realBytes);
                byte[] judgementBytes = new byte[target.Judgement.Length];
                judgementBytes[0] = (byte)((detectionResult >> 8) & 0xFF);
                judgementBytes[1] = (byte)(detectionResult & 0xFF);
                manager.WriteBlock(target.Judgement.Db, target.Judgement.ByteOffset, judgementBytes);
                manager.WriteBit(target.ReadPermission.Db, target.ReadPermission.ByteOffset, target.ReadPermission.Bit, true);
                return string.Format("读取测试数据已写入：barcode={0}, result={1}, REAL={2}", barcode, detectionResult, testValue);
            },
            Completed = completed
        });
    }

    public bool QueueRawReadWriteTest(int db, int offset, int length, Action<string> completed)
    {
        if (!IsTestMode) return RejectTestCommand(completed, "当前不是测试模式，禁止写入 PLC。 ");
        if (!IsTestPlcAddressAllowed()) return RejectTestCommand(completed, "测试模式只允许连接配置白名单中的模拟器地址，已拒绝 PLC 写入。 ");
        if (db < 1 || offset < 0 || length < 1) return RejectTestCommand(completed, "测试地址参数无效。 ");
        return TryQueueTest(new TestCommand
        {
            Description = "原始读写验证",
            Action = delegate(S7ConnectionManager manager)
            {
                byte[] expected = Enumerable.Range(1, length).Select(i => (byte)(i * 0x10)).ToArray();
                byte[] before = manager.ReadBlock(db, offset, length);
                manager.WriteBlock(db, offset, expected);
                byte[] after = manager.ReadBlock(db, offset, length);
                if (!expected.SequenceEqual(after)) throw new InvalidOperationException("读回数据与写入数据不一致。 ");
                return "TEST VERIFY SUCCESS db=" + db + " offset=" + offset + " before=" + ToHex(before) + " after=" + ToHex(after);
            },
            Completed = completed
        });
    }

    public bool SaveReadTestResult(string barcode, double testValue, int result, Action<string> callback)
    {
        if (IsTestMode && !IsDatabaseAccessAllowedInTestMode)
            return RejectTestCommand(callback, "测试模式禁止连接生产 SQL Server 或写入真实报工记录。 ");
        XHSPartPartProcessInfo partProcessInfo = null;
        try
        {
            List<XHSPartPartProcessInfo> processes = partPartProcess.GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
                barcode, GetScanFlowCode(), "Ready");
            if (processes != null)
                partProcessInfo = processes.FirstOrDefault(IsConfiguredModule);
        }
        catch (Exception ex) { Publish(callback, "READ_TEST 查询工序失败：" + ex.Message); }

        if (partProcessInfo == null)
        {
            Publish(callback, "READ_TEST 拒绝：条码没有匹配配置的 ModuleId=" + GetConfiguredModuleId() + " 的工序。");
            return false;
        }

        PLCResultInfo info = new PLCResultInfo
        {
            ProcessNo = partProcessInfo == null || !partProcessInfo.ProcessNo.HasValue ? 0 : partProcessInfo.ProcessNo.Value,
            PartProcessId = partProcessInfo == null || !partProcessInfo.Id.HasValue ? 0 : partProcessInfo.Id.Value,
            CreateDate = DateTime.Now,
            ResultValue = testValue,
            Result = result
        };
        bool databaseSaved;
        string databaseFailureReason = null;
        try
        {
            databaseSaved = plcResult.InsertPLCResult(info);
        }
        catch (Exception ex)
        {
            databaseSaved = false;
            databaseFailureReason = "PLCResult.InsertPLCResult 异常：" + ex;
        }
        if (databaseSaved)
            databaseFailureReason = null;
        else if (string.IsNullOrWhiteSpace(databaseFailureReason))
            databaseFailureReason = "PLCResult.InsertPLCResult 返回 false（SQL Server 异常或写入未生效）";
        bool localSaved = !databaseSaved && SaveFailedPLCResultLog(info, databaseFailureReason);
        if (!databaseSaved)
            Publish(callback, "MES_SAVE_FAILED barcode=" + barcode + ", reason=" + databaseFailureReason
                + ", failureLog=" + (localSaved ? "OK" : "FAILED"));
        Publish(callback, string.Format("READ_TEST barcode={0}, processno={1}, partprocessid={2}, result={3}, save={4}",
            barcode, info.ProcessNo, info.PartProcessId, result,
            databaseSaved ? "OK" : (localSaved ? "FAILED_LOGGED" : "FAILED")));
        return databaseSaved;
    }

    private void StartRuntime(string configPath, Action<string> messageCallback, Action<string> faultCallback,
        string moduleIdOverride, string ipOverride)
    {
        HeartbeatConfig config = ReadHeartbeatConfig(configPath, !string.IsNullOrWhiteSpace(ipOverride));
        PlcConfig configuredTarget = GetSingleTarget(config);
        ApplyCommandLineIdentity(configuredTarget, moduleIdOverride, ipOverride);
        ValidateTiming(config);
        if (config.TestMode && !IsTestPlcAddressAllowed(config, configuredTarget))
            throw new InvalidDataException("测试模式只允许连接配置白名单中的模拟器地址，已拒绝建立 PLC 连接。 ");

        lock (lifecycleSync)
        {
            if (runtimeStopping) throw new InvalidOperationException("S7 通讯线程仍在停止，不能启动重复实例。 ");
            if (runtimeRunning) return;
            AcquirePlcInstanceMutex(configuredTarget.Ip);
            try
            {
                runningConfig = config;
                target = configuredTarget;
                messageReceived = messageCallback;
                faultReceived = faultCallback;
                mesBusinessHealthy = false;
                mesBusinessStatus = "未知";
                bool startPLCResultProcessor = config.EnablePLCResultProcessor
                    && (!config.TestMode || config.AllowDatabaseAccessInTestMode);
                plcResultProcessorHealthy = !startPLCResultProcessor;
                plcResultProcessorStatus = startPLCResultProcessor
                    ? "未知" : (config.TestMode ? "测试模式禁用" : "未启用");
                activeBarcodeRequest = null;
                activeSaveRequest = null;
                ClearLastSuccessfulBarcode();
                stopEvent = new ManualResetEventSlim(false);
                businessQueue = new BlockingCollection<BusinessRequest>(Math.Max(1, config.Communication.BusinessQueueCapacity));
                feedbackQueue = new BlockingCollection<FeedbackCommand>(Math.Max(1, config.Communication.FeedbackQueueCapacity));
                testQueue = new BlockingCollection<TestCommand>(Math.Max(1, config.Communication.TestQueueCapacity));
                connectionManager = new S7ConnectionManager(target, config.Communication, PublishRuntimeMessage);
                connectionManager.Start();
                communicationThread = new Thread(CommunicationLoop) { IsBackground = true, Name = "S7 PLC scheduler" };
                businessThread = new Thread(BusinessLoop) { IsBackground = true, Name = "S7 MES business worker" };
                plcResultThread = startPLCResultProcessor
                    ? new Thread(PLCResultLoop) { IsBackground = true, Name = "PLC Result processor" }
                    : null;
                runtimeRunning = true;
                communicationThread.Start();
                businessThread.Start();
                if (plcResultThread != null) plcResultThread.Start();
            }
            catch
            {
                runtimeRunning = false;
                runtimeStopping = true;
                if (stopEvent != null) stopEvent.Set();
                CompleteAdding(businessQueue);
                CompleteAdding(feedbackQueue);
                CompleteAdding(testQueue);
                S7ConnectionManager failedManager = connectionManager;
                Thread failedCommunication = communicationThread;
                Thread failedBusiness = businessThread;
                Thread failedPLCResult = plcResultThread;
                ManualResetEventSlim failedStop = stopEvent;
                int failedJoinTimeout = runningConfig == null || runningConfig.Communication == null
                    ? 5000 : Math.Max(1000, runningConfig.Communication.StopJoinTimeoutMs);
                if (failedManager != null) failedManager.Dispose();
                bool failedManagerStopped = failedManager == null || !failedManager.IsWorkerAlive;
                bool failedThreadsStopped = JoinThread(failedCommunication, failedJoinTimeout)
                    && JoinThread(failedBusiness, failedJoinTimeout)
                    && JoinThread(failedPLCResult, failedJoinTimeout);
                if (failedManagerStopped && failedThreadsStopped
                    && (plcInstanceMutex == null
                        || plcInstanceMutexOwnerThreadId == Thread.CurrentThread.ManagedThreadId))
                {
                    DisposeQueue(businessQueue);
                    DisposeQueue(feedbackQueue);
                    DisposeQueue(testQueue);
                    if (failedStop != null) failedStop.Dispose();
                    connectionManager = null;
                    businessQueue = null;
                    feedbackQueue = null;
                    testQueue = null;
                    stopEvent = null;
                    communicationThread = null;
                    businessThread = null;
                    plcResultThread = null;
                    activeBarcodeRequest = null;
                    activeSaveRequest = null;
                    runningConfig = null;
                    target = null;
                    runtimeStopping = false;
                    ReleasePlcInstanceMutex();
                }
                else
                {
                    PublishRuntimeFault("PLC Runtime 启动失败后仍有线程或通讯资源未退出；保留 Mutex 和资源，禁止重复启动。 ");
                }
                throw;
            }
        }
        PublishRuntimeMessage("PLC=" + target.Ip + " runtime started, PLCResultProcessor="
            + (config.EnablePLCResultProcessor
                && (!config.TestMode || config.AllowDatabaseAccessInTestMode) ? "ENABLED" : "DISABLED")
            + ", TestMode=" + (config.TestMode ? "ENABLED" : "DISABLED"));
    }

    private void StopRuntime()
    {
        Thread communication;
        Thread business;
        Thread plcResult;
        ManualResetEventSlim stop;
        S7ConnectionManager manager;
        int joinTimeout;
        lock (lifecycleSync)
        {
            if (!runtimeRunning && !runtimeStopping) return;
            runtimeStopping = true;
            communication = communicationThread;
            business = businessThread;
            plcResult = plcResultThread;
            stop = stopEvent;
            manager = connectionManager;
            joinTimeout = runningConfig == null || runningConfig.Communication == null
                ? 5000 : Math.Max(1000, runningConfig.Communication.StopJoinTimeoutMs);
            if (stop != null) stop.Set();
            CompleteAdding(businessQueue);
            CompleteAdding(feedbackQueue);
            CompleteAdding(testQueue);
        }
        lock (snapshotSync)
        {
            snapshot = S7RuntimeSnapshot.Offline("正在停止");
        }

        if (manager != null) manager.Dispose();
        if (manager != null && manager.IsWorkerAlive)
        {
            PublishRuntimeFault("PLC 通讯工作线程停止超时；保留仍在使用的 Plc 资源。 ");
            return;
        }
        bool stopped = JoinThread(communication, joinTimeout) && JoinThread(business, joinTimeout) && JoinThread(plcResult, joinTimeout);
        if (!stopped)
        {
            PublishRuntimeFault("线程停止超时；保留仍在运行的线程和通讯资源，不启动新的重复线程。 ");
            return;
        }

        lock (lifecycleSync)
        {
            if (plcInstanceMutex != null
                && plcInstanceMutexOwnerThreadId != Thread.CurrentThread.ManagedThreadId)
            {
                PublishRuntimeFault("PLC Mutex 只能由获取线程释放；当前停止调用线程不同，保留停止状态等待原线程完成清理。 ");
                lock (snapshotSync)
                {
                    snapshot = S7RuntimeSnapshot.Offline("已停止，等待原线程释放 Mutex");
                }
                return;
            }
        }

        lock (lifecycleSync)
        {
            BlockingCollection<BusinessRequest> stoppedBusinessQueue = businessQueue;
            BlockingCollection<FeedbackCommand> stoppedFeedbackQueue = feedbackQueue;
            BlockingCollection<TestCommand> stoppedTestQueue = testQueue;
            if (stopEvent == stop) stopEvent = null;
            runtimeRunning = false;
            runtimeStopping = false;
            communicationThread = null;
            businessThread = null;
            plcResultThread = null;
            connectionManager = null;
            businessQueue = null;
            feedbackQueue = null;
            testQueue = null;
            activeBarcodeRequest = null;
            activeSaveRequest = null;
            runningConfig = null;
            target = null;
            DisposeQueue(stoppedBusinessQueue);
            DisposeQueue(stoppedFeedbackQueue);
            DisposeQueue(stoppedTestQueue);
        }
        if (stop != null) stop.Dispose();
        lock (snapshotSync)
        {
            snapshot = S7RuntimeSnapshot.Offline("已停止");
        }
        lock (lifecycleSync) ReleasePlcInstanceMutex();
        PublishRuntimeMessage("PLC runtime stopped.");
    }

    private void CommunicationLoop()
    {
        Stopwatch clock = Stopwatch.StartNew();
        HeartbeatRuntimeState heartbeat = new HeartbeatRuntimeState();
        long nextPoll = 0;
        long nextHeartbeat = 0;
        int lastConnectionGeneration = -1;
        bool resyncPending = true;
        bool barcodeRequestStateInitialized = false;
        bool barcodeRequestWasActive = false;
        bool readPermissionStateInitialized = false;
        bool readPermissionWasActive = false;
        FeedbackCommand pendingFeedback = null;
        TestCommand pendingTest = null;
        PublishRuntimeMessage("PLC scheduler started.");

        while (!stopEvent.IsSet)
        {
            long now = clock.ElapsedMilliseconds;
            bool heartbeatDue = now >= nextHeartbeat;
            bool pollDue = now >= nextPoll;
            if (heartbeatDue || pollDue)
            {
                try
                {
                    S7ConnectionSnapshot before = connectionManager.GetSnapshot();
                    if (lastConnectionGeneration < 0) lastConnectionGeneration = before.ConnectionGeneration;
                    byte flags;
                    string barcode;
                    PollState(clock.ElapsedMilliseconds, heartbeatDue, heartbeat, out flags, out barcode);
                    S7ConnectionSnapshot after = connectionManager.GetSnapshot();
                    if (after.ConnectionGeneration != lastConnectionGeneration)
                    {
                        lastConnectionGeneration = after.ConnectionGeneration;
                        heartbeat.ResetForConnection(lastConnectionGeneration);
                        barcodeRequestStateInitialized = false;
                        barcodeRequestWasActive = false;
                        readPermissionStateInitialized = false;
                        readPermissionWasActive = false;
                        resyncPending = true;
                        PublishRuntimeMessage("PLC=" + target.Ip + " TCP_STATE_SYNC generation="
                            + lastConnectionGeneration);
                    }
                    if (resyncPending)
                    {
                        resyncPending = false;
                        ClearAmbiguousRequestsAfterResync(flags, barcode);
                        PublishRuntimeMessage("PLC=" + target.Ip + " RESYNC completed generation=" + lastConnectionGeneration);
                    }
                    long scheduleNow = clock.ElapsedMilliseconds;
                    nextPoll = scheduleNow + Math.Max(100, runningConfig.Communication.StatePollIntervalMs);
                    if (heartbeatDue)
                        nextHeartbeat = scheduleNow + Math.Max(100, runningConfig.Communication.HeartbeatIntervalMs);

                    // Heartbeat is performed first by PollState and is never
                    // queued as a backlog. One low-priority PLC task is still
                    // admitted after every successful poll, including a poll
                    // whose heartbeat was due, so a slow PLC cannot starve
                    // business requests forever.
                    if (!resyncPending)
                    {
                        long businessBudgetMs = Math.Max(50,
                            Math.Min(500, runningConfig.Communication.StatePollIntervalMs));
                        long businessStarted = clock.ElapsedMilliseconds;
                        if (pendingFeedback == null) feedbackQueue.TryTake(out pendingFeedback);
                        if (pendingFeedback != null)
                        {
                            ProcessFeedback(pendingFeedback, flags, barcode);
                            pendingFeedback = null;
                        }
                        if (clock.ElapsedMilliseconds - businessStarted <= businessBudgetMs)
                            DetectBusinessRequests(flags, barcode, lastConnectionGeneration,
                                ref barcodeRequestStateInitialized, ref barcodeRequestWasActive,
                                ref readPermissionStateInitialized, ref readPermissionWasActive);
                        if (clock.ElapsedMilliseconds - businessStarted <= businessBudgetMs)
                        {
                            if (pendingTest == null) testQueue.TryTake(out pendingTest);
                            if (pendingTest != null) ProcessTest(pendingTest, ref pendingTest);
                        }
                    }
                    lastCommunicationError = null;
                    lastCommunicationErrorWasReported = false;
                }
                catch (PlcCommunicationException ex)
                {
                    HandleCommunicationFailure(ex);
                    long failureNow = clock.ElapsedMilliseconds;
                    if (heartbeatDue) nextHeartbeat = failureNow + Math.Max(100, runningConfig.Communication.HeartbeatIntervalMs);
                    if (pollDue) nextPoll = failureNow + Math.Max(100, runningConfig.Communication.StatePollIntervalMs);
                }
                catch (Exception ex)
                {
                    HandleCommunicationFailure(new PlcCommunicationException("Scheduler", PlcFailureKind.Protocol, false, ex.Message, ex));
                }
            }
            long waitMs = Math.Max(20, Math.Min(Math.Max(20, nextPoll - clock.ElapsedMilliseconds),
                Math.Max(20, nextHeartbeat - clock.ElapsedMilliseconds)));
            stopEvent.Wait((int)Math.Min(250, waitMs));
        }
        PublishRuntimeMessage("PLC scheduler stopped.");
    }

    private void PollState(long now, bool writeHeartbeat, HeartbeatRuntimeState heartbeat, out byte flags, out string barcode)
    {
        flags = connectionManager.ReadBlock(target.Db, target.ByteOffset, 1)[0];
        int expectedGeneration = connectionManager.GetSnapshot().ConnectionGeneration;
        if (writeHeartbeat)
        {
            bool nextMesHeartbeat = !IsBitSet(flags, target.MesHeartbeatBit);
            try
            {
                connectionManager.WriteBit(target.Db, target.ByteOffset, target.MesHeartbeatBit,
                    nextMesHeartbeat, expectedGeneration);
            }
            catch (PlcCommunicationException ex)
            {
                PublishRuntimeFault("PLC=" + target.Ip + " MES_HEARTBEAT_WRITE_FAILED kind=" + ex.Kind
                    + " error=" + ex);
                throw;
            }
            flags = connectionManager.ReadBlock(target.Db, target.ByteOffset, 1, expectedGeneration)[0];
        }
        barcode = ReadBarcode(expectedGeneration);
        int finalGeneration = connectionManager.GetSnapshot().ConnectionGeneration;
        if (finalGeneration != expectedGeneration)
            throw new PlcCommunicationException("PollState", PlcFailureKind.GenerationChanged, false,
                "PLC 状态采集跨越连接代次，放弃本次采样。 expectedGeneration=" + expectedGeneration
                + ", currentGeneration=" + finalGeneration, null);
        heartbeat.ResetForConnection(expectedGeneration);
        HeartbeatTransition transition = heartbeat.Update(flags, now, runningConfig, expectedGeneration);
        if (transition == HeartbeatTransition.Recovered)
            PublishRuntimeMessage("PLC=" + target.Ip + " PLC_HEARTBEAT_RECOVERED PLC_HEARTBEAT_NORMAL");
        else if (transition == HeartbeatTransition.Timeout)
            PublishRuntimeFault("PLC=" + target.Ip + " PLC_HEARTBEAT_TIMEOUT");
        S7ConnectionSnapshot connection = connectionManager.GetSnapshot();
        GetMesBusinessStatus(out bool mesHealthy, out string mesStatus);
        GetPLCResultProcessorStatus(out bool processorHealthy, out string processorStatus);
        lock (snapshotSync)
        {
            snapshot = new S7RuntimeSnapshot
            {
                IsOnline = connection.IsConnected,
                TcpConnected = connection.IsConnected,
                PlcHeartbeatHealthy = heartbeat.IsHealthy(now, runningConfig),
                PlcHeartbeatStatus = heartbeat.GetStatus(now, runningConfig),
                MesBusinessHealthy = mesHealthy,
                MesBusinessStatus = mesStatus,
                PLCResultProcessorHealthy = processorHealthy,
                PLCResultProcessorStatus = processorStatus,
                ConnectionState = connection.State.ToString(),
                ConnectionGeneration = connection.ConnectionGeneration,
                LastSuccessfulCommunicationUtc = connection.LastSuccessfulIoUtc,
                LastError = connection.LastError,
                Flags = flags,
                Barcode = connection.IsConnected ? barcode : null
            };
        }
    }

    private string ReadBarcode()
    {
        return ReadBarcode(null);
    }

    private string ReadBarcode(int? expectedConnectionGeneration)
    {
        byte[] bytes = expectedConnectionGeneration.HasValue
            ? connectionManager.ReadBlock(target.Barcode.Db, target.Barcode.ByteOffset, target.Barcode.MaxLength + 2,
                expectedConnectionGeneration.Value)
            : connectionManager.ReadBlock(target.Barcode.Db, target.Barcode.ByteOffset, target.Barcode.MaxLength + 2);
        return mesHelp.DecodeBarcode(bytes, target.Barcode);
    }

    private void HandleCommunicationFailure(PlcCommunicationException exception)
    {
        if (stopEvent != null && stopEvent.IsSet && exception.Kind == PlcFailureKind.Stopped) return;
        S7ConnectionSnapshot connection = connectionManager.GetSnapshot();
        GetMesBusinessStatus(out bool mesHealthy, out string mesStatus);
        GetPLCResultProcessorStatus(out bool processorHealthy, out string processorStatus);
        bool connectionFault = exception.Kind == PlcFailureKind.Transport
            || exception.Kind == PlcFailureKind.Timeout || exception.Kind == PlcFailureKind.UnknownWrite
            || exception.Kind == PlcFailureKind.GenerationChanged
            || exception.Kind == PlcFailureKind.Protocol;
        string error = "PLC=" + target.Ip + " COMMUNICATION_" + (connectionFault ? "FAULT" : "ERROR")
            + " kind=" + exception.Kind + " operation=" + exception.Operation + " error=" + exception;
        bool wasConnected;
        lock (snapshotSync) wasConnected = snapshot.TcpConnected;
        lock (snapshotSync)
        {
            snapshot = new S7RuntimeSnapshot
            {
                IsOnline = connection.IsConnected,
                TcpConnected = connection.IsConnected,
                PlcHeartbeatHealthy = false,
                PlcHeartbeatStatus = "通讯失败",
                MesBusinessHealthy = mesHealthy,
                MesBusinessStatus = mesStatus,
                PLCResultProcessorHealthy = processorHealthy,
                PLCResultProcessorStatus = processorStatus,
                ConnectionState = connection.State.ToString(),
                ConnectionGeneration = connection.ConnectionGeneration,
                LastSuccessfulCommunicationUtc = connection.LastSuccessfulIoUtc,
                LastError = error,
                Flags = null,
                Barcode = null
            };
        }
        if (wasConnected && !connection.IsConnected)
            PublishRuntimeMessage("PLC=" + target.Ip + " TCP_DISCONNECTED");
        if (!string.Equals(lastCommunicationError, error, StringComparison.Ordinal))
        {
            lastCommunicationError = error;
            PublishRuntimeMessage(error);
        }
        if (!lastCommunicationErrorWasReported && connectionFault)
        {
            lastCommunicationErrorWasReported = true;
            PublishRuntimeFault(error);
        }
    }

    private void DetectBusinessRequests(byte flags, string barcode, int connectionGeneration,
        ref bool barcodeRequestStateInitialized, ref bool barcodeRequestWasActive,
        ref bool readPermissionStateInitialized, ref bool readPermissionWasActive)
    {
        bool barcodeRequested = IsBitSet(flags, target.Interaction.Bit);
        if (!barcodeRequested)
        {
            ClearInactiveRequest(ref activeBarcodeRequest, "barcode");
            bool clearFeedback = !barcodeRequestStateInitialized || barcodeRequestWasActive;
            if (clearFeedback) ClearBarcodeFeedback(connectionGeneration);
            barcodeRequestStateInitialized = true;
            barcodeRequestWasActive = false;
        }
        else
        {
            if (activeBarcodeRequest == null
                || !string.Equals(activeBarcodeRequest.Barcode ?? string.Empty, barcode ?? string.Empty,
                    StringComparison.OrdinalIgnoreCase))
                ClearLastSuccessfulBarcode();
            EnsureBusinessRequest(ref activeBarcodeRequest, BusinessRequestType.Barcode, barcode, null, 0, 0,
                target.Interaction, target.PartProcessResult, target.PartProcessFailure, connectionGeneration);
            barcodeRequestStateInitialized = true;
            barcodeRequestWasActive = true;
        }

        bool saveRequested = IsBitSet(flags, target.ReadPermission.Bit);
        if (!saveRequested)
        {
            string completedSaveBarcode = activeSaveRequest == null ? null : activeSaveRequest.Barcode;
            bool saveRequestWasActive = readPermissionWasActive;
            ClearInactiveRequest(ref activeSaveRequest, "save");
            if (saveRequestWasActive) ClearLastSuccessfulBarcodeIfMatches(completedSaveBarcode);
            bool clearFeedback = !readPermissionStateInitialized || readPermissionWasActive;
            if (clearFeedback) ClearSaveFeedback(connectionGeneration);
            readPermissionStateInitialized = true;
            readPermissionWasActive = false;
        }
        else
        {
            string confirmedBarcode = GetLastSuccessfulBarcode();
            SaveRequestData data = ReadSaveRequestData(confirmedBarcode, connectionGeneration);
            EnsureBusinessRequest(ref activeSaveRequest, BusinessRequestType.Save, confirmedBarcode, data,
                data.TestValue, data.Result,
                target.ReadPermission, target.SaveStatus, target.SaveFailure, connectionGeneration);
            readPermissionStateInitialized = true;
            readPermissionWasActive = true;
        }
    }

    private void ClearBarcodeFeedback(int expectedConnectionGeneration)
    {
        connectionManager.WriteBit(target.PartProcessResult.Db, target.PartProcessResult.ByteOffset,
            target.PartProcessResult.Bit, false, expectedConnectionGeneration);
        connectionManager.WriteBit(target.PartProcessFailure.Db, target.PartProcessFailure.ByteOffset,
            target.PartProcessFailure.Bit, false, expectedConnectionGeneration);
        PublishRuntimeMessage("PLC=" + target.Ip + " barcode feedback cleared because request bit=0");
    }

    private void ClearSaveFeedback(int expectedConnectionGeneration)
    {
        connectionManager.WriteBit(target.SaveStatus.Db, target.SaveStatus.ByteOffset,
            target.SaveStatus.Bit, false, expectedConnectionGeneration);
        connectionManager.WriteBit(target.SaveFailure.Db, target.SaveFailure.ByteOffset,
            target.SaveFailure.Bit, false, expectedConnectionGeneration);
        PublishRuntimeMessage("PLC=" + target.Ip + " save feedback cleared because read permission bit=0");
    }

    private void ClearLastSuccessfulBarcode()
    {
        lock (barcodeCacheSync) lastSuccessfulBarcode = null;
    }

    private void RememberLastSuccessfulBarcode(string barcode)
    {
        lock (barcodeCacheSync)
            lastSuccessfulBarcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode;
    }

    private string GetLastSuccessfulBarcode()
    {
        lock (barcodeCacheSync) return lastSuccessfulBarcode;
    }

    private void ClearLastSuccessfulBarcodeIfMatches(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode)) return;
        lock (barcodeCacheSync)
        {
            if (string.Equals(lastSuccessfulBarcode, barcode, StringComparison.OrdinalIgnoreCase))
                lastSuccessfulBarcode = null;
        }
    }

    private void ClearInactiveRequest(ref BusinessRequest active, string requestName)
    {
        if (active == null) return;
        if (active.Status != RequestStatus.FeedbackApplied)
        {
            active.Status = RequestStatus.AwaitingConfirmation;
            PublishRuntimeFault("PLC=" + target.Ip + " " + requestName
                + " request became inactive before feedback confirmation; requestId=" + active.RequestId
                + ", status=AWAITING_CONFIRMATION");
        }
        active = null;
    }

    private SaveRequestData ReadSaveRequestData(string barcode)
    {
        return ReadSaveRequestData(barcode, null);
    }

    private SaveRequestData ReadSaveRequestData(string barcode, int? expectedConnectionGeneration)
    {
        byte[] realBytes = expectedConnectionGeneration.HasValue
            ? connectionManager.ReadBlock(target.TestValue.Db, target.TestValue.ByteOffset, target.TestValue.Length,
                expectedConnectionGeneration.Value)
            : connectionManager.ReadBlock(target.TestValue.Db, target.TestValue.ByteOffset, target.TestValue.Length);
        byte[] judgementBytes = expectedConnectionGeneration.HasValue
            ? connectionManager.ReadBlock(target.Judgement.Db, target.Judgement.ByteOffset, target.Judgement.Length,
                expectedConnectionGeneration.Value)
            : connectionManager.ReadBlock(target.Judgement.Db, target.Judgement.ByteOffset, target.Judgement.Length);
        int result = judgementBytes.Length >= 2 ? (judgementBytes[0] << 8) | judgementBytes[1] : 0;
        if (!IsValidPlcResultCode(result)) result = int.Parse(PlcResultAbnormalCode, CultureInfo.InvariantCulture);
        return new SaveRequestData { Barcode = barcode, TestValue = ReadS7Real(realBytes), Result = result };
    }

    private void EnsureBusinessRequest(ref BusinessRequest active, BusinessRequestType type, string barcode,
        SaveRequestData data, double testValue, int result, PlcBitConfig requestBit, PlcBitConfig okBit, PlcBitConfig ngBit,
        int connectionGeneration)
    {
        string fingerprint = type + "|" + (barcode ?? string.Empty) + "|" + testValue.ToString(CultureInfo.InvariantCulture) + "|" + result;
        if (active != null)
        {
            if (!string.Equals(active.Fingerprint, fingerprint, StringComparison.OrdinalIgnoreCase))
            {
                active.Status = RequestStatus.Ambiguous;
                PublishRuntimeFault("PLC=" + target.Ip + " request fingerprint changed; stop automatic feedback. requestId=" + active.RequestId);
            }
            else
            {
                // A full queue must not discard the request. Retry admission on
                // later PLC polls without enqueueing duplicates.
                TryEnqueueBusiness(active);
            }
            return;
        }
        active = new BusinessRequest
        {
            RequestId = sessionId + "-" + Interlocked.Increment(ref requestSequence).ToString("D8"),
            Type = type,
            Barcode = barcode ?? string.Empty,
            Fingerprint = fingerprint,
            TestValue = testValue,
            Result = result,
            RequestBit = requestBit,
            OkBit = okBit,
            NgBit = ngBit,
            Data = data,
            ConnectionGeneration = connectionGeneration,
            CapturedAt = DateTime.Now,
            Status = RequestStatus.Received
        };
        TryEnqueueBusiness(active);
    }

    private void TryEnqueueBusiness(BusinessRequest request)
    {
        if (request == null) return;
        if (Interlocked.CompareExchange(ref request.EnqueueInProgress, 1, 0) != 0) return;

        bool added = false;
        bool admissionClaimed = false;
        try
        {
            // Publish the complete processing state before the item becomes visible
            // to BusinessLoop. The admission flag prevents concurrent retries from
            // adding the same request twice.
            if (request.Status != RequestStatus.Received || request.Enqueued) return;
            admissionClaimed = true;
            request.Status = RequestStatus.Processing;
            request.Enqueued = true;
            added = businessQueue != null && businessQueue.TryAdd(request);
            if (added)
            {
                request.QueueFullReported = false;
                PublishRuntimeMessage("PLC=" + target.Ip + " " + request.Type + " queued requestId=" + request.RequestId);
            }
        }
        catch (InvalidOperationException)
        {
            added = false;
        }
        finally
        {
            if (admissionClaimed && !added)
            {
                request.Enqueued = false;
                if (request.Status == RequestStatus.Processing) request.Status = RequestStatus.Received;
                if (!request.QueueFullReported)
                {
                    request.QueueFullReported = true;
                    PublishRuntimeFault("PLC=" + target.Ip + " business queue full; request retained requestId=" + request.RequestId);
                }
            }
            Volatile.Write(ref request.EnqueueInProgress, 0);
        }
    }

    private void ProcessFeedback(FeedbackCommand command, byte flags, string barcode)
    {
        BusinessRequest active = command.Type == BusinessRequestType.Barcode ? activeBarcodeRequest : activeSaveRequest;
        if (active == null || !string.Equals(active.RequestId, command.RequestId, StringComparison.Ordinal))
        {
            PublishRuntimeFault("PLC=" + target.Ip + " stale feedback discarded requestId=" + command.RequestId);
            return;
        }
        if (active.Status == RequestStatus.Ambiguous || active.Status == RequestStatus.AwaitingConfirmation)
        {
            PublishRuntimeFault("PLC=" + target.Ip + " feedback awaiting manual confirmation requestId="
                + command.RequestId + ", status=" + active.Status);
            return;
        }
        if (command.ConnectionGeneration != active.ConnectionGeneration
            || command.ConnectionGeneration != connectionManager.GetSnapshot().ConnectionGeneration)
        {
            active.Status = RequestStatus.AwaitingConfirmation;
            PublishRuntimeFault("PLC=" + target.Ip + " feedback stopped after connection generation changed; requestId="
                + command.RequestId + ", requestGeneration=" + command.ConnectionGeneration
                + ", currentGeneration=" + connectionManager.GetSnapshot().ConnectionGeneration
                + ", status=AWAITING_CONFIRMATION");
            return;
        }

        bool writeStarted = false;
        try
        {
            int expectedGeneration = command.ConnectionGeneration;
            if (!ConfirmCurrentRequest(command, active, flags, barcode, expectedGeneration))
            {
                active.Status = RequestStatus.AwaitingConfirmation;
                PublishRuntimeFault("PLC=" + target.Ip + " feedback stopped because request confirmation failed; requestId="
                    + command.RequestId + ", status=AWAITING_CONFIRMATION");
                return;
            }

            if (connectionManager.GetSnapshot().ConnectionGeneration != expectedGeneration)
            {
                active.Status = RequestStatus.AwaitingConfirmation;
                PublishRuntimeFault("PLC=" + target.Ip + " feedback generation changed after confirmation; requestId="
                    + command.RequestId + ", status=AWAITING_CONFIRMATION");
                return;
            }

            writeStarted = true;
            connectionManager.WriteBit(command.OkBit.Db, command.OkBit.ByteOffset, command.OkBit.Bit, false,
                expectedGeneration);
            connectionManager.WriteBit(command.NgBit.Db, command.NgBit.ByteOffset, command.NgBit.Bit, false,
                expectedGeneration);
            if (command.OkValue)
                connectionManager.WriteBit(command.OkBit.Db, command.OkBit.ByteOffset, command.OkBit.Bit, true,
                    expectedGeneration);
            else if (command.NgValue)
                connectionManager.WriteBit(command.NgBit.Db, command.NgBit.ByteOffset, command.NgBit.Bit, true,
                    expectedGeneration);

            byte verifiedFlags = connectionManager.ReadBlock(target.Db, target.ByteOffset, 1, expectedGeneration)[0];
            if (connectionManager.GetSnapshot().ConnectionGeneration != expectedGeneration)
                throw new PlcCommunicationException("FeedbackVerify", PlcFailureKind.GenerationChanged, true,
                    "PLC 反馈回读期间连接代次发生变化，结果未知。", null);
            bool verifiedOk = IsBitSet(verifiedFlags, command.OkBit.Bit);
            bool verifiedNg = IsBitSet(verifiedFlags, command.NgBit.Bit);
            if (verifiedOk != command.OkValue || verifiedNg != command.NgValue)
            {
                active.Status = RequestStatus.FeedbackUnknown;
                PublishRuntimeFault("PLC=" + target.Ip + " feedback verification failed; outcome unknown, requestId="
                    + command.RequestId + ", expectedOk=" + (command.OkValue ? 1 : 0)
                    + ", actualOk=" + (verifiedOk ? 1 : 0) + ", expectedNg=" + (command.NgValue ? 1 : 0)
                    + ", actualNg=" + (verifiedNg ? 1 : 0));
                return;
            }
            active.Status = RequestStatus.FeedbackApplied;
            PublishRuntimeMessage("PLC=" + target.Ip + " feedback applied requestId=" + command.RequestId
                + " ok=" + (command.OkValue ? 1 : 0) + " ng=" + (command.NgValue ? 1 : 0));
        }
        catch (PlcCommunicationException ex)
        {
            active.Status = writeStarted ? RequestStatus.FeedbackUnknown : RequestStatus.AwaitingConfirmation;
            PublishRuntimeFault("PLC=" + target.Ip + " feedback "
                + (writeStarted ? "outcome unknown; automatic retry stopped" : "confirmation failed; no feedback written")
                + " requestId=" + command.RequestId + " error=" + ex);
        }
    }

    private bool ConfirmCurrentRequest(FeedbackCommand command, BusinessRequest active, byte observedFlags,
        string observedBarcode, int expectedGeneration)
    {
        if (command.ConnectionGeneration != active.ConnectionGeneration
            || !string.Equals(command.Fingerprint, active.Fingerprint, StringComparison.OrdinalIgnoreCase)) return false;
        if (connectionManager.GetSnapshot().ConnectionGeneration != expectedGeneration) return false;
        bool barcodeRequest = active.Type == BusinessRequestType.Barcode;
        if (!IsBitSet(observedFlags, active.RequestBit.Bit)
            || (barcodeRequest && !string.Equals(active.Barcode ?? string.Empty, observedBarcode ?? string.Empty,
                StringComparison.OrdinalIgnoreCase))) return false;
        if (!barcodeRequest && !string.Equals(GetLastSuccessfulBarcode() ?? string.Empty,
            active.Barcode ?? string.Empty, StringComparison.OrdinalIgnoreCase)) return false;

        byte currentFlags = connectionManager.ReadBlock(target.Db, target.ByteOffset, 1, expectedGeneration)[0];
        string currentBarcode = barcodeRequest ? ReadBarcode(expectedGeneration) : null;
        if (!IsBitSet(currentFlags, active.RequestBit.Bit)
            || (barcodeRequest && !string.Equals(active.Barcode ?? string.Empty, currentBarcode ?? string.Empty,
                StringComparison.OrdinalIgnoreCase))) return false;

        if (active.Type == BusinessRequestType.Save)
        {
            SaveRequestData currentData = ReadSaveRequestData(active.Barcode, expectedGeneration);
            if (command.Data == null || active.Data == null
                || !AreSaveDataEqual(command.Data, active.Data)
                || !AreSaveDataEqual(active.Data, currentData)) return false;
            if (!string.Equals(GetLastSuccessfulBarcode() ?? string.Empty,
                active.Barcode ?? string.Empty, StringComparison.OrdinalIgnoreCase)) return false;
        }
        return connectionManager.GetSnapshot().ConnectionGeneration == expectedGeneration;
    }

    private static bool AreSaveDataEqual(SaveRequestData expected, SaveRequestData actual)
    {
        return expected != null && actual != null
            && string.Equals(expected.Barcode ?? string.Empty, actual.Barcode ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            && BitConverter.DoubleToInt64Bits(expected.TestValue) == BitConverter.DoubleToInt64Bits(actual.TestValue)
            && expected.Result == actual.Result;
    }

    private void ProcessTest(TestCommand command, ref TestCommand pending)
    {
        try { Publish(command.Completed, command.Action(connectionManager)); }
        catch (Exception ex) { Publish(command.Completed, command.Description + "失败：" + ex.Message); }
        pending = null;
    }

    private void BusinessLoop()
    {
        while (!stopEvent.IsSet)
        {
            BusinessRequest request;
            try
            {
                if (!businessQueue.TryTake(out request, 250)) continue;
            }
            catch (InvalidOperationException) { break; }
            if (request == null) continue;
            if (request.Status != RequestStatus.Processing)
            {
                PublishRuntimeFault("PLC=" + target.Ip + " stale business request skipped requestId="
                    + request.RequestId + ", status=" + request.Status);
                continue;
            }
            S7ConnectionSnapshot requestConnection = connectionManager.GetSnapshot();
            if (!requestConnection.IsConnected
                || requestConnection.ConnectionGeneration != request.ConnectionGeneration)
            {
                request.Status = RequestStatus.AwaitingConfirmation;
                PublishRuntimeFault("PLC=" + target.Ip + " business request skipped after connection generation changed; requestId="
                    + request.RequestId + ", requestGeneration=" + request.ConnectionGeneration
                    + ", currentGeneration=" + requestConnection.ConnectionGeneration
                    + ", status=AWAITING_CONFIRMATION");
                continue;
            }
            if (runningConfig != null
                && runningConfig.TestMode
                && !runningConfig.AllowDatabaseAccessInTestMode)
            {
                request.Status = RequestStatus.Stale;
                SetMesBusinessStatus(false, "测试模式禁止生产数据库业务");
                PublishRuntimeFault("PLC=" + target.Ip + " TEST_MODE business request rejected before SQL; requestId="
                    + request.RequestId);
                continue;
            }
            try
            {
                BusinessExecutionResult result = request.Type == BusinessRequestType.Barcode
                    ? ProcessBarcodeRequest(request) : ProcessSaveRequest(request);
                SetMesBusinessStatus(result.MesHealthy, result.Status);
            }
            catch (Exception ex)
            {
                SetMesBusinessStatus(false, "异常");
                PublishRuntimeFault("PLC=" + target.Ip + " MES business error requestId=" + request.RequestId + " error=" + ex);
                if (request.Type == BusinessRequestType.Save)
                    HandleSaveFailure(request, CreatePLCResultInfo(request, null), "MES 业务异常：" + ex, false);
                else
                    EnqueueFeedback(new FeedbackCommand(request, false, true));
            }
        }
    }

    private BusinessExecutionResult ProcessBarcodeRequest(BusinessRequest request)
    {
        XHSPartPartProcessInfo partProcessInfo = null;
        bool databaseHealthy = true;
        ClearLastSuccessfulBarcode();
        try
        {
            if (!string.IsNullOrWhiteSpace(request.Barcode))
                partProcessInfo = partPartProcess.GetBarcodePartProcess(request.Barcode, GetScanFlowCode(), "Ready");
            if (partProcessInfo != null && !IsConfiguredModule(partProcessInfo))
            {
                PublishRuntimeMessage("PLC=" + target.Ip + " BARCODE_MODULE_REJECTED barcode=" + request.Barcode
                    + ", actualModuleId=" + (partProcessInfo.ModuleId ?? "空")
                    + ", expectedModuleId=" + GetConfiguredModuleId());
                partProcessInfo = null;
            }
            SaveScanHistory(request.Barcode, target.Ip, partProcessInfo != null, messageReceived);
        }
        catch (Exception ex)
        {
            databaseHealthy = false;
            PublishRuntimeFault("PLC=" + target.Ip + " BARCODE_QUERY_FAULT requestId=" + request.RequestId + " error=" + ex.Message);
        }
        bool accepted = partProcessInfo != null && partProcessInfo.ProcessNo.HasValue;
        if (accepted) RememberLastSuccessfulBarcode(request.Barcode);
        EnqueueFeedback(new FeedbackCommand(request, accepted, !accepted));
        PublishRuntimeMessage("PLC=" + target.Ip + " BARCODE_REQUEST barcode=" + request.Barcode
            + ", processno=" + (accepted ? partProcessInfo.ProcessNo.Value.ToString() : "未找到")
            + ", requestId=" + request.RequestId);
        return new BusinessExecutionResult(databaseHealthy, databaseHealthy
            ? (accepted ? "正常" : "业务拒绝") : "数据库异常");
    }

    private BusinessExecutionResult ProcessSaveRequest(BusinessRequest request)
    {
        PLCResultInfo info = CreatePLCResultInfo(request, null);
        if (string.IsNullOrWhiteSpace(request.Barcode))
        {
            return HandleSaveFailure(request, info, "SAVE_REQUEST 缺少最近一次已确认条码", true);
        }
        XHSPartPartProcessInfo partProcessInfo;
        try
        {
            partProcessInfo = partPartProcess.GetBarcodePartProcess(request.Barcode, GetScanFlowCode(), "Ready");
        }
        catch (Exception ex)
        {
            return HandleSaveFailure(request, info, "SAVE_REQUEST 查询工序失败：" + ex, false);
        }
        if (partProcessInfo == null || !partProcessInfo.ProcessNo.HasValue || !partProcessInfo.Id.HasValue)
        {
            return HandleSaveFailure(request, info, "SAVE_REQUEST 未找到有效工序", true);
        }
        if (!IsConfiguredModule(partProcessInfo))
        {
            return HandleSaveFailure(request, info,
                "SAVE_REQUEST ModuleId 不匹配：实际=" + (partProcessInfo.ModuleId ?? "空")
                + "，配置=" + GetConfiguredModuleId(), true);
        }
        info.ProcessNo = partProcessInfo.ProcessNo.Value;
        info.PartProcessId = partProcessInfo.Id.Value;

        bool databaseSaved;
        try
        {
            databaseSaved = plcResult.InsertPLCResult(info);
        }
        catch (Exception ex)
        {
            return HandleSaveFailure(request, info, "PLCResult.InsertPLCResult 异常：" + ex, false);
        }
        if (!databaseSaved)
            return HandleSaveFailure(request, info,
                "PLCResult.InsertPLCResult 返回 false（SQL Server 异常或写入未生效）", false);

        PublishRuntimeMessage(string.Format("PLC={0} SAVE_REQUEST barcode={1}, processno={2}, db={3}, local={4}, requestId={5}",
            target.Ip, request.Barcode, partProcessInfo.ProcessNo.Value, "OK",
            "NOT_USED", request.RequestId));
        EnqueueFeedback(new FeedbackCommand(request, true, false));
        return new BusinessExecutionResult(true, "正常");
    }

    private BusinessExecutionResult HandleSaveFailure(BusinessRequest request, PLCResultInfo info,
        string reason, bool mesHealthy)
    {
        if (Interlocked.Exchange(ref request.SaveFailureRecorded, 1) != 0)
            return new BusinessExecutionResult(mesHealthy, mesHealthy ? "业务拒绝" : "数据库异常");

        // Put the PLC failure feedback in the communication queue first. The
        // file write remains on the MES business thread and never holds the PLC
        // communication worker or its connection lock.
        EnqueueFeedback(new FeedbackCommand(request, false, true));
        bool logged = SaveFailedPLCResultLog(info, reason);
        PublishRuntimeFault("PLC=" + target.Ip + " MES_SAVE_FAILED barcode=" + request.Barcode
            + ", requestId=" + request.RequestId + ", reason=" + reason
            + ", failureLog=" + (logged ? "OK" : "FAILED"));
        if (mesHealthy)
            return new BusinessExecutionResult(true, "业务拒绝，失败数据已记录");
        return new BusinessExecutionResult(false, logged ? "数据库异常，失败数据已记录" : "数据库异常，失败日志写入失败");
    }

    private static PLCResultInfo CreatePLCResultInfo(BusinessRequest request, XHSPartPartProcessInfo partProcessInfo)
    {
        return new PLCResultInfo
        {
            ProcessNo = partProcessInfo == null ? (int?)null : partProcessInfo.ProcessNo,
            PartProcessId = partProcessInfo == null ? (int?)null : partProcessInfo.Id,
            CreateDate = request == null || request.CapturedAt == default(DateTime) ? DateTime.Now : request.CapturedAt,
            ResultValue = request == null ? (double?)null : request.TestValue,
            Result = request == null ? 0 : request.Result
        };
    }

    private void EnqueueFeedback(FeedbackCommand command)
    {
        bool reported = false;
        while (!stopEvent.IsSet)
        {
            try
            {
                if (feedbackQueue.TryAdd(command, 250)) return;
                if (!reported)
                {
                    reported = true;
                    PublishRuntimeFault("PLC=" + target.Ip + " feedback queue full; feedback retained in MES worker until PLC scheduler accepts it. requestId="
                        + command.RequestId);
                }
            }
            catch (InvalidOperationException) { return; }
        }
    }

    private void PLCResultLoop()
    {
        while (!stopEvent.IsSet)
        {
            try
            {
                string message = plcResultProcessService.ProcessLatestUndealt(target.ModuleId);
                SetPLCResultProcessorStatus(true, "正常");
                if (!string.IsNullOrWhiteSpace(message)) PublishRuntimeMessage("PLC_RESULT_PROCESS " + message);
            }
            catch (Exception ex)
            {
                SetPLCResultProcessorStatus(false, "异常");
                PublishRuntimeFault("PLC_RESULT_PROCESS error=" + ex.Message
                    + "; " + GetDatabaseConnectionDiagnostic());
            }
            stopEvent.Wait(GetPLCResultProcessIntervalMs());
        }
    }

    private void SetMesBusinessStatus(bool healthy, string status)
    {
        lock (snapshotSync)
        {
            mesBusinessHealthy = healthy;
            mesBusinessStatus = status;
            snapshot.MesBusinessHealthy = healthy;
            snapshot.MesBusinessStatus = status;
        }
    }

    private void SetPLCResultProcessorStatus(bool healthy, string status)
    {
        lock (snapshotSync)
        {
            plcResultProcessorHealthy = healthy;
            plcResultProcessorStatus = status;
            snapshot.PLCResultProcessorHealthy = healthy;
            snapshot.PLCResultProcessorStatus = status;
        }
    }

    private void GetMesBusinessStatus(out bool healthy, out string status)
    {
        lock (snapshotSync)
        {
            healthy = mesBusinessHealthy;
            status = mesBusinessStatus;
        }
    }

    private void GetPLCResultProcessorStatus(out bool healthy, out string status)
    {
        lock (snapshotSync)
        {
            healthy = plcResultProcessorHealthy;
            status = plcResultProcessorStatus;
        }
    }

    private void ClearAmbiguousRequestsAfterResync(byte flags, string barcode)
    {
        int generation = connectionManager.GetSnapshot().ConnectionGeneration;
        if (activeBarcodeRequest != null)
        {
            if (activeBarcodeRequest.ConnectionGeneration != generation)
            {
                activeBarcodeRequest.Status = RequestStatus.AwaitingConfirmation;
                PublishRuntimeFault("PLC=" + target.Ip + " barcode request requires confirmation after reconnect; requestId="
                    + activeBarcodeRequest.RequestId + ", requestGeneration=" + activeBarcodeRequest.ConnectionGeneration
                    + ", currentGeneration=" + generation);
            }
            if (!IsBitSet(flags, target.Interaction.Bit)
                || !string.Equals(activeBarcodeRequest.Barcode, barcode, StringComparison.OrdinalIgnoreCase))
            {
                if (activeBarcodeRequest.Status != RequestStatus.FeedbackApplied)
                    PublishRuntimeFault("PLC=" + target.Ip + " barcode request cleared after resync; requestId="
                        + activeBarcodeRequest.RequestId + ", status=" + activeBarcodeRequest.Status);
                activeBarcodeRequest = null;
            }
        }
        if (activeSaveRequest != null)
        {
            if (activeSaveRequest.ConnectionGeneration != generation)
            {
                activeSaveRequest.Status = RequestStatus.AwaitingConfirmation;
                PublishRuntimeFault("PLC=" + target.Ip + " save request requires confirmation after reconnect; requestId="
                    + activeSaveRequest.RequestId + ", requestGeneration=" + activeSaveRequest.ConnectionGeneration
                    + ", currentGeneration=" + generation);
            }
            if (!IsBitSet(flags, target.ReadPermission.Bit)
                || !string.Equals(activeSaveRequest.Barcode, barcode, StringComparison.OrdinalIgnoreCase))
            {
                if (activeSaveRequest.Status != RequestStatus.FeedbackApplied)
                    PublishRuntimeFault("PLC=" + target.Ip + " save request cleared after resync; requestId="
                        + activeSaveRequest.RequestId + ", status=" + activeSaveRequest.Status);
                activeSaveRequest = null;
            }
        }
    }

    private bool TryQueueTest(TestCommand command)
    {
        lock (lifecycleSync)
        {
            if (testQueue == null || !runtimeRunning || runtimeStopping) return RejectTestCommand(command.Completed, "PLC 运行线程尚未启动。 ");
            if (!testQueue.TryAdd(command)) return RejectTestCommand(command.Completed, "测试队列已满，请稍后重试。 ");
            return true;
        }
    }

    private bool IsTestPlcAddressAllowed()
    {
        lock (lifecycleSync)
        {
            if (target == null || runningConfig == null) return false;
            return IsTestPlcAddressAllowed(runningConfig, target);
        }
    }

    private static bool IsTestPlcAddressAllowed(HeartbeatConfig config, PlcConfig configuredTarget)
    {
        if (config == null || configuredTarget == null || string.IsNullOrWhiteSpace(configuredTarget.Ip)) return false;
        string[] whitelist = config.TestPlcIpWhitelist ?? HeartbeatConfig.DefaultTestPlcIpWhitelist;
        return whitelist.Any(item => !string.IsNullOrWhiteSpace(item)
            && string.Equals(item.Trim(), configuredTarget.Ip.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private void AcquirePlcInstanceMutex(string ip)
    {
        if (plcInstanceMutex != null) throw new InvalidOperationException("PLC 实例 Mutex 已被当前对象占用。 ");
        string hash;
        using (SHA256 sha = SHA256.Create())
            hash = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes((ip ?? string.Empty).Trim()))
                .Select(value => value.ToString("X2", CultureInfo.InvariantCulture)));
        string name = "Local\\XHS.S7.PLC." + hash;
        var mutex = new Mutex(false, name);
        bool acquired = false;
        try
        {
            try { acquired = mutex.WaitOne(0); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired)
                throw new InvalidOperationException("同一台电脑上已经有实例正在管理 PLC：" + ip);
            plcInstanceMutex = mutex;
            plcInstanceMutexName = name;
            plcInstanceMutexOwnerThreadId = Thread.CurrentThread.ManagedThreadId;
        }
        catch
        {
            mutex.Dispose();
            throw;
        }
    }

    private void ReleasePlcInstanceMutex()
    {
        if (plcInstanceMutex == null) return;
        if (plcInstanceMutexOwnerThreadId != Thread.CurrentThread.ManagedThreadId)
            return;
        Mutex mutex = plcInstanceMutex;
        try
        {
            mutex.ReleaseMutex();
            plcInstanceMutex = null;
            plcInstanceMutexName = null;
            plcInstanceMutexOwnerThreadId = 0;
            mutex.Dispose();
        }
        catch (ApplicationException) { }
    }

    private static bool RejectTestCommand(Action<string> callback, string message)
    {
        Publish(callback, message);
        return false;
    }

    private static bool IsBitSet(byte value, int bit) { return bit >= 0 && bit <= 7 && (value & (1 << bit)) != 0; }
    private void PublishRuntimeMessage(string message) { Publish(messageReceived, message); }
    private void PublishRuntimeFault(string message) { Publish(faultReceived, message); }
    private static void Publish(Action<string> callback, string message) { if (callback != null) try { callback(message); } catch { } }

    private static void CompleteAdding<T>(BlockingCollection<T> queue)
    {
        if (queue == null) return;
        try { queue.CompleteAdding(); } catch (InvalidOperationException) { }
    }

    private static void DisposeQueue<T>(BlockingCollection<T> queue)
    {
        if (queue == null) return;
        try { queue.Dispose(); } catch (ObjectDisposedException) { }
    }

    private static bool JoinThread(Thread thread, int timeout)
    {
        return thread == null || !thread.IsAlive || thread.Join(timeout);
    }

    private static PlcConfig GetSingleTarget(HeartbeatConfig config)
    {
        if (config == null || config.Plc == null || config.Plc.Length == 0) throw new InvalidDataException("JSON 中没有配置 Plc。 ");
        if (config.Plc.Length != 1) throw new InvalidDataException("生产运行时必须且只能配置一台 PLC，当前配置了 " + config.Plc.Length + " 台。 ");
        return config.Plc[0];
    }

    private static void ApplyCommandLineIdentity(PlcConfig configuredTarget, string moduleId, string ip)
    {
        bool hasModuleId = !string.IsNullOrWhiteSpace(moduleId);
        bool hasIp = !string.IsNullOrWhiteSpace(ip);
        if (hasModuleId != hasIp)
            throw new InvalidDataException("--m 和 --ip 必须同时提供。 ");
        if (!hasModuleId) return;

        configuredTarget.ModuleId = moduleId.Trim();
        configuredTarget.Ip = ip.Trim();
    }

    private static void ValidateTiming(HeartbeatConfig config)
    {
        S7CommunicationConfig communication = config.Communication ?? new S7CommunicationConfig();
        if (config.PollIntervalMs < 100 || config.HeartbeatTimeoutSeconds < 1) throw new InvalidDataException("PLC 轮询和心跳超时配置无效。 ");
        if (communication.HeartbeatIntervalMs < 100 || communication.StatePollIntervalMs < 100) throw new InvalidDataException("PLC 通讯周期配置无效。 ");
        if (communication.PlcHeartbeatPeriodMs < 100 || communication.StatePollIntervalMs > communication.PlcHeartbeatPeriodMs / 2)
            throw new InvalidDataException("statePollIntervalMs 必须不大于 PLC 心跳翻转周期的一半，避免采样混叠。 ");
        if (communication.ConnectTimeoutMs < 100 || communication.ReadTimeoutMs < 100 || communication.WriteTimeoutMs < 100)
            throw new InvalidDataException("PLC 连接、读取和写入超时配置无效。 ");
        if (communication.CommunicationQueueCapacity < 1 || communication.BusinessQueueCapacity < 1
            || communication.FeedbackQueueCapacity < 1 || communication.TestQueueCapacity < 1
            || communication.QueueEnqueueTimeoutMs < 0 || communication.StopJoinTimeoutMs < 100)
            throw new InvalidDataException("PLC 通讯队列和停止超时配置无效。 ");
        if (communication.ReconnectDelaysMs == null || communication.ReconnectDelaysMs.Length == 0
            || communication.ReconnectDelaysMs.Any(value => value <= 0))
            throw new InvalidDataException("PLC 重连退避配置无效。 ");
        long timeoutMs = config.HeartbeatTimeoutSeconds * 1000L;
        long expectedPeriod = Math.Max(communication.PlcHeartbeatPeriodMs, communication.HeartbeatIntervalMs);
        if (timeoutMs < expectedPeriod * 3L) throw new InvalidDataException("heartbeatTimeoutSeconds 必须至少覆盖三个 PLC 心跳周期。 ");
    }

    public HeartbeatConfig ReadHeartbeatConfig(string configPath)
    {
        return ReadHeartbeatConfig(configPath, false);
    }

    public HeartbeatConfig ReadHeartbeatConfig(string configPath, bool allowMissingIp)
    {
        if (string.IsNullOrWhiteSpace(configPath)) throw new ArgumentException("心跳配置文件路径不能为空。", nameof(configPath));
        using (var stream = File.OpenRead(configPath))
        {
            var serializer = new DataContractJsonSerializer(typeof(HeartbeatConfig));
            var config = (HeartbeatConfig)serializer.ReadObject(stream);
            if (config == null || config.Plc == null || config.Plc.Length == 0) throw new InvalidDataException("JSON 中没有配置 Plc。 ");
            if (config.Communication == null) config.Communication = new S7CommunicationConfig();
            if (config.TestPlcIpWhitelist == null || config.TestPlcIpWhitelist.Length == 0)
                config.TestPlcIpWhitelist = HeartbeatConfig.DefaultTestPlcIpWhitelist;
            ValidateTiming(config);
            foreach (PlcConfig plc in config.Plc)
            {
                if (plc == null || (!allowMissingIp && string.IsNullOrWhiteSpace(plc.Ip)))
                    throw new InvalidDataException("每台 PLC 的配置都必须包含 ip 地址，或通过 --ip 参数提供。 ");
                if (string.IsNullOrWhiteSpace(plc.ModuleId)) throw new InvalidDataException("每台 PLC 的配置都必须包含 moduleId。 ");
                plc.ModuleId = plc.ModuleId.Trim();
                if (plc.Db < 1 || plc.ByteOffset < 0 || plc.Rack < 0 || plc.Slot < 0)
                    throw new InvalidDataException("PLC 基础 DB、偏移、Rack 或 Slot 配置无效。 ");
                if (plc.Interaction == null || plc.ReadPermission == null || plc.Judgement == null || plc.TestValue == null
                    || plc.SaveStatus == null || plc.SaveFailure == null || plc.Barcode == null
                    || plc.PartProcessResult == null || plc.PartProcessFailure == null)
                    throw new InvalidDataException("PLC 必须完整配置交互、反馈、检测数据和条码地址。 ");
                ValidateBit(plc.PlcHeartbeatBit, "plcHeartbeatBit");
                ValidateBit(plc.MesHeartbeatBit, "mesHeartbeatBit");
                ValidateBitConfig(plc.Interaction);
                ValidateBitConfig(plc.PartProcessResult);
                ValidateBitConfig(plc.PartProcessFailure);
                ValidateBitConfig(plc.ReadPermission);
                ValidateBitConfig(plc.SaveStatus);
                ValidateBitConfig(plc.SaveFailure);
                ValidatePlcAddressLayout(plc);
                if (plc.Barcode.MaxLength < 1 || plc.Barcode.MaxLength > 254) throw new InvalidDataException("barcode.maxLength 无效。 ");
                if (plc.Barcode.Db < 1 || plc.Barcode.ByteOffset < 0
                    || plc.TestValue.Db < 1 || plc.TestValue.ByteOffset < 0
                    || plc.Judgement.Db < 1 || plc.Judgement.ByteOffset < 0
                    || plc.TestValue.Length != 4 || plc.Judgement.Length < 2)
                    throw new InvalidDataException("检测数据和条码地址配置无效。 ");
            }
            return config;
        }
    }

    private static void ValidatePlcAddressLayout(PlcConfig plc)
    {
        var bits = new[]
        {
            new KeyValuePair<string, int>("PLCHeartbeat", plc.PlcHeartbeatBit),
            new KeyValuePair<string, int>("MESHeartbeat", plc.MesHeartbeatBit),
            new KeyValuePair<string, int>("Interaction", plc.Interaction.Bit),
            new KeyValuePair<string, int>("ReadPermission", plc.ReadPermission.Bit),
            new KeyValuePair<string, int>("PartProcessResult", plc.PartProcessResult.Bit),
            new KeyValuePair<string, int>("PartProcessFailure", plc.PartProcessFailure.Bit),
            new KeyValuePair<string, int>("SaveStatus", plc.SaveStatus.Bit),
            new KeyValuePair<string, int>("SaveFailure", plc.SaveFailure.Bit)
        };
        var used = new Dictionary<int, string>();
        foreach (KeyValuePair<string, int> item in bits)
        {
            if (used.ContainsKey(item.Value))
                throw new InvalidDataException("PLC Bit 配置重复：" + used[item.Value] + " 与 " + item.Key + " 都使用 Bit " + item.Value + "。 ");
            used[item.Value] = item.Key;
        }
        PlcBitConfig[] configuredBits =
        {
            plc.Interaction, plc.PartProcessResult, plc.PartProcessFailure,
            plc.ReadPermission, plc.SaveStatus, plc.SaveFailure
        };
        foreach (PlcBitConfig bit in configuredBits)
        {
            if (bit.Db != plc.Db || bit.ByteOffset != plc.ByteOffset)
                throw new InvalidDataException("PLC 交互和反馈位必须位于 DB" + plc.Db + "." + plc.ByteOffset + " 同一字节。 ");
        }
    }

    private static void ValidateBitConfig(PlcBitConfig config)
    {
        if (config.Db < 1 || config.ByteOffset < 0) throw new InvalidDataException("PLC 位地址无效。 ");
        ValidateBit(config.Bit, "bit");
    }

    private static void ValidateBit(int bit, string name)
    {
        if (bit < 0 || bit > 7) throw new InvalidDataException(name + " 必须在 0 到 7 之间。 ");
    }

    private string GetConfiguredModuleId()
    {
        return target == null || string.IsNullOrWhiteSpace(target.ModuleId)
            ? string.Empty
            : target.ModuleId.Trim();
    }

    private bool IsConfiguredModule(XHSPartPartProcessInfo partProcessInfo)
    {
        string configuredModuleId = GetConfiguredModuleId();
        return partProcessInfo != null
            && !string.IsNullOrWhiteSpace(configuredModuleId)
            && !string.IsNullOrWhiteSpace(partProcessInfo.ModuleId)
            && string.Equals(partProcessInfo.ModuleId.Trim(), configuredModuleId,
                StringComparison.OrdinalIgnoreCase);
    }

    private static string GetScanFlowCode() { return GetAppSetting("ScanFlowCode"); }
    private static string GetScanStepCode() { return GetAppSetting("ScanStepCode"); }

    private static string GetAppSetting(string key)
    {
        string configPath = Path.Combine(AppContext.BaseDirectory, "S7client.exe.config");
        if (!File.Exists(configPath)) configPath = Path.Combine(AppContext.BaseDirectory, "App.config");
        if (!File.Exists(configPath)) return null;
        var document = new XmlDocument();
        document.Load(configPath);
        XmlElement element = document.SelectSingleNode("/configuration/appSettings/add[@key='" + key + "']") as XmlElement;
        return element == null ? null : element.GetAttribute("value");
    }

    private static int GetPLCResultProcessIntervalMs()
    {
        int interval;
        return int.TryParse(GetAppSetting("PLCResultProcessIntervalMs"), out interval) && interval >= 100 ? interval : 5000;
    }

    private static string GetDatabaseConnectionDiagnostic()
    {
        try
        {
            string connectionString = Utility.BarcodeDesignerConnectionStringUtil.GetConnectionString();
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            return "数据库连接=" + builder.DataSource
                + "; database=" + builder.InitialCatalog
                + "; user=" + builder.UserID;
        }
        catch (Exception ex)
        {
            return "数据库连接配置读取失败=" + ex.Message;
        }
    }

    private static bool IsValidPlcResultCode(int result)
    {
        string code = result.ToString(CultureInfo.InvariantCulture);
        return code == PlcResultAbnormalCode || code == PlcResultQualifiedCode || code == PlcResultUnqualifiedCode;
    }

    private void SaveScanHistory(string barcode, string deviceInfo, bool isReady, Action<string> callback)
    {
        string flowCode = GetScanFlowCode();
        string stepCode = GetScanStepCode();
        List<ScanFlowStepInfo> steps = scanFlowStep.GetStepsByFlowCode(flowCode);
        ScanFlowStepInfo step = steps == null ? null : steps.FirstOrDefault(item => item != null
            && string.Equals(item.StepCode, stepCode, StringComparison.OrdinalIgnoreCase));
        if (step == null || !step.FlowId.HasValue || !step.StepId.HasValue)
        {
            Publish(callback, "PLC=" + deviceInfo + " BARCODE_HISTORY skipped, flowCode=" + flowCode + ", stepCode=" + stepCode + " not found");
            return;
        }
        var record = new ScanFlowScanRecordInfo
        {
            FlowId = step.FlowId,
            FlowCode = flowCode,
            BindingTaskId = barcode,
            StepId = step.StepId,
            StepCode = step.StepCode,
            SeqNo = step.StepNo,
            ScanContent = barcode,
            Status = isReady ? "已完成" : "未通过",
            DeviceInfo = deviceInfo,
            ScanTime = DateTime.Now
        };
        string saveMessage = scanFlowScanRecord.SaveRecords(new List<ScanFlowScanRecordInfo> { record });
        Publish(callback, "PLC=" + deviceInfo + " BARCODE_HISTORY "
            + (string.IsNullOrWhiteSpace(saveMessage) ? "saved" : "failed: " + saveMessage)
            + ", barcode=" + barcode + ", status=" + record.Status);
    }

    private bool SaveFailedPLCResultLog(PLCResultInfo info, string reason)
    {
        try
        {
            string filePath = Path.Combine(AppContext.BaseDirectory, "faillog.txt");
            string line = string.Format(CultureInfo.InvariantCulture,
                "{0}\tPLCResultInfo{{ProcessNo={1}, PartProcessId={2}, CreateDate={3}, ResultValue={4}, Result={5}}}\tReason={6}",
                DateTime.Now.ToString("O", CultureInfo.InvariantCulture),
                FormatLogValue(info == null ? (object)null : info.ProcessNo),
                FormatLogValue(info == null ? (object)null : info.PartProcessId),
                FormatLogValue(info == null ? (object)null : info.CreateDate),
                FormatLogValue(info == null ? (object)null : info.ResultValue),
                FormatLogValue(info == null ? (object)null : info.Result),
                EscapeLogValue(reason));
            lock (localResultFileSync)
            {
                File.AppendAllText(filePath, line + Environment.NewLine, new UTF8Encoding(false));
            }
            return true;
        }
        catch (Exception ex)
        {
            PublishRuntimeFault("PLC=" + (target == null ? "unknown" : target.Ip)
                + " MES_FAILURE_LOG_FAILED error=" + ex);
            return false;
        }
    }

    private static string FormatLogValue(object value)
    {
        return value == null ? "<null>" : EscapeLogValue(Convert.ToString(value, CultureInfo.InvariantCulture));
    }

    private static string EscapeLogValue(string value)
    {
        return (value ?? string.Empty).Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
    }

    private static double ReadS7Real(byte[] data)
    {
        if (data == null || data.Length != 4) throw new ArgumentException("S7 REAL 必须是 4 字节。", nameof(data));
        byte[] copy = (byte[])data.Clone();
        if (BitConverter.IsLittleEndian) Array.Reverse(copy);
        return BitConverter.ToSingle(copy, 0);
    }

    private static string ToHex(byte[] bytes) { return string.Join(" ", bytes.Select(b => b.ToString("X2"))); }

    public void Dispose() { StopRuntime(); }

    private sealed class HeartbeatRuntimeState
    {
        private bool known;
        private bool value;
        private bool healthy;
        private int connectionGeneration = -1;
        private long lastChangeMs;
        private long firstSampleMs;
        private bool timeoutReported;

        public void ResetForConnection(int generation)
        {
            if (connectionGeneration == generation) return;
            connectionGeneration = generation;
            known = false;
            healthy = false;
            lastChangeMs = 0;
            firstSampleMs = 0;
            timeoutReported = false;
        }

        public HeartbeatTransition Update(byte flags, long nowMs, HeartbeatConfig config, int generation)
        {
            ResetForConnection(generation);
            bool current = IsBitSet(flags, config.Plc[0].PlcHeartbeatBit);
            if (!known)
            {
                known = true;
                value = current;
                lastChangeMs = nowMs;
                firstSampleMs = nowMs;
                return HeartbeatTransition.None;
            }
            if (current != value)
            {
                bool wasHealthy = healthy;
                value = current;
                lastChangeMs = nowMs;
                healthy = true;
                timeoutReported = false;
                return wasHealthy ? HeartbeatTransition.Normal : HeartbeatTransition.Recovered;
            }
            long timeoutMs = config.HeartbeatTimeoutSeconds * 1000L;
            if (healthy && nowMs - lastChangeMs > timeoutMs)
            {
                healthy = false;
                timeoutReported = true;
                return HeartbeatTransition.Timeout;
            }
            if (!healthy && !timeoutReported && nowMs - firstSampleMs > timeoutMs)
            {
                timeoutReported = true;
                return HeartbeatTransition.Timeout;
            }
            return HeartbeatTransition.None;
        }

        public bool IsHealthy(long nowMs, HeartbeatConfig config)
        {
            return healthy && nowMs - lastChangeMs <= config.HeartbeatTimeoutSeconds * 1000L;
        }

        public string GetStatus(long nowMs, HeartbeatConfig config)
        {
            if (!known) return "待确认";
            if (!healthy && !timeoutReported
                && nowMs - firstSampleMs <= config.HeartbeatTimeoutSeconds * 1000L) return "待确认";
            return IsHealthy(nowMs, config) ? "正常" : "超时";
        }
    }

    private enum HeartbeatTransition { None, Recovered, Normal, Timeout }

    private sealed class BusinessRequest
    {
        public string RequestId;
        public BusinessRequestType Type;
        public string Barcode;
        public string Fingerprint;
        public double TestValue;
        public int Result;
        public SaveRequestData Data;
        public PlcBitConfig RequestBit;
        public PlcBitConfig OkBit;
        public PlcBitConfig NgBit;
        public int ConnectionGeneration;
        public DateTime CapturedAt;
        public int EnqueueInProgress;
        public int SaveFailureRecorded;
        private int enqueued;
        private int queueFullReported;
        private int status = (int)RequestStatus.Received;

        public bool Enqueued
        {
            get { return Volatile.Read(ref enqueued) != 0; }
            set { Volatile.Write(ref enqueued, value ? 1 : 0); }
        }

        public bool QueueFullReported
        {
            get { return Volatile.Read(ref queueFullReported) != 0; }
            set { Volatile.Write(ref queueFullReported, value ? 1 : 0); }
        }

        public RequestStatus Status
        {
            get { return (RequestStatus)Volatile.Read(ref status); }
            set { Volatile.Write(ref status, (int)value); }
        }
    }

    private sealed class SaveRequestData
    {
        public string Barcode;
        public double TestValue;
        public int Result;
    }

    private sealed class FeedbackCommand
    {
        public FeedbackCommand(BusinessRequest request, bool ok, bool ng)
        {
            RequestId = request.RequestId;
            Type = request.Type;
            Barcode = request.Barcode;
            OkBit = request.OkBit;
            NgBit = request.NgBit;
            ConnectionGeneration = request.ConnectionGeneration;
            Fingerprint = request.Fingerprint;
            Data = request.Data == null ? null : new SaveRequestData
            {
                Barcode = request.Data.Barcode,
                TestValue = request.Data.TestValue,
                Result = request.Data.Result
            };
            OkValue = ok;
            NgValue = ng;
        }
        public string RequestId;
        public BusinessRequestType Type;
        public string Barcode;
        public PlcBitConfig OkBit;
        public PlcBitConfig NgBit;
        public int ConnectionGeneration;
        public string Fingerprint;
        public SaveRequestData Data;
        public bool OkValue;
        public bool NgValue;
    }

    private sealed class TestCommand
    {
        public string Description;
        public Func<S7ConnectionManager, string> Action;
        public Action<string> Completed;
    }

    private enum BusinessRequestType { Barcode, Save }
    private enum RequestStatus { Received, Processing, FeedbackApplied, FeedbackUnknown, Stale, Ambiguous, AwaitingConfirmation }

    private sealed class BusinessExecutionResult
    {
        public BusinessExecutionResult(bool mesHealthy, string status)
        {
            MesHealthy = mesHealthy;
            Status = status;
        }

        public bool MesHealthy;
        public string Status;
    }
}

public sealed class S7RuntimeSnapshot
{
    public bool IsOnline { get; set; }
    public bool TcpConnected { get; set; }
    public bool PlcHeartbeatHealthy { get; set; }
    public string PlcHeartbeatStatus { get; set; }
    public bool MesBusinessHealthy { get; set; }
    public string MesBusinessStatus { get; set; }
    public bool PLCResultProcessorHealthy { get; set; }
    public string PLCResultProcessorStatus { get; set; }
    public string ConnectionState { get; set; }
    public int ConnectionGeneration { get; set; }
    public DateTime? LastSuccessfulCommunicationUtc { get; set; }
    public string LastError { get; set; }
    public byte? Flags { get; set; }
    public string Barcode { get; set; }

    public S7RuntimeSnapshot Clone()
    {
        return new S7RuntimeSnapshot
        {
            IsOnline = IsOnline,
            TcpConnected = TcpConnected,
            PlcHeartbeatHealthy = PlcHeartbeatHealthy,
            PlcHeartbeatStatus = PlcHeartbeatStatus,
            MesBusinessHealthy = MesBusinessHealthy,
            MesBusinessStatus = MesBusinessStatus,
            PLCResultProcessorHealthy = PLCResultProcessorHealthy,
            PLCResultProcessorStatus = PLCResultProcessorStatus,
            ConnectionState = ConnectionState,
            ConnectionGeneration = ConnectionGeneration,
            LastSuccessfulCommunicationUtc = LastSuccessfulCommunicationUtc,
            LastError = LastError,
            Flags = Flags,
            Barcode = Barcode
        };
    }

    public static S7RuntimeSnapshot Offline(string reason)
    {
        return new S7RuntimeSnapshot
        {
            IsOnline = false,
            TcpConnected = false,
            PlcHeartbeatHealthy = false,
            PlcHeartbeatStatus = "已停止",
            MesBusinessHealthy = false,
            MesBusinessStatus = "未知",
            PLCResultProcessorHealthy = false,
            PLCResultProcessorStatus = "未启用",
            ConnectionState = "Stopped",
            LastError = reason
        };
    }
}

[DataContract]
public sealed class HeartbeatConfig
{
    public static readonly string[] DefaultTestPlcIpWhitelist = { "127.0.0.1", "localhost", "::1" };
    [DataMember(Name = "pollIntervalMs")] public int PollIntervalMs { get; set; } = 1000;
    [DataMember(Name = "heartbeatTimeoutSeconds")] public int HeartbeatTimeoutSeconds { get; set; } = 5;
    [DataMember(Name = "enablePLCResultProcessor")] public bool EnablePLCResultProcessor { get; set; } = false;
    [DataMember(Name = "testMode")] public bool TestMode { get; set; } = false;
    [DataMember(Name = "allowDatabaseAccessInTestMode")] public bool AllowDatabaseAccessInTestMode { get; set; } = false;
    [DataMember(Name = "testPlcIpWhitelist")] public string[] TestPlcIpWhitelist { get; set; } = DefaultTestPlcIpWhitelist;
    [DataMember(Name = "communication")] public S7CommunicationConfig Communication { get; set; } = new S7CommunicationConfig();
    [DataMember(Name = "plc")] public PlcConfig[] Plc { get; set; }

    [OnDeserializing]
    private void OnDeserializing(StreamingContext context)
    {
        PollIntervalMs = 1000;
        HeartbeatTimeoutSeconds = 5;
        EnablePLCResultProcessor = false;
        TestMode = false;
        AllowDatabaseAccessInTestMode = false;
        TestPlcIpWhitelist = (string[])DefaultTestPlcIpWhitelist.Clone();
        Communication = new S7CommunicationConfig();
    }
}

[DataContract]
public sealed class S7CommunicationConfig
{
    [DataMember(Name = "connectTimeoutMs")] public int ConnectTimeoutMs { get; set; } = 3000;
    [DataMember(Name = "readTimeoutMs")] public int ReadTimeoutMs { get; set; } = 3000;
    [DataMember(Name = "writeTimeoutMs")] public int WriteTimeoutMs { get; set; } = 3000;
    [DataMember(Name = "heartbeatIntervalMs")] public int HeartbeatIntervalMs { get; set; } = 1000;
    [DataMember(Name = "statePollIntervalMs")] public int StatePollIntervalMs { get; set; } = 500;
    [DataMember(Name = "plcHeartbeatPeriodMs")] public int PlcHeartbeatPeriodMs { get; set; } = 1000;
    [DataMember(Name = "communicationQueueCapacity")] public int CommunicationQueueCapacity { get; set; } = 16;
    [DataMember(Name = "businessQueueCapacity")] public int BusinessQueueCapacity { get; set; } = 32;
    [DataMember(Name = "feedbackQueueCapacity")] public int FeedbackQueueCapacity { get; set; } = 32;
    [DataMember(Name = "testQueueCapacity")] public int TestQueueCapacity { get; set; } = 8;
    [DataMember(Name = "queueEnqueueTimeoutMs")] public int QueueEnqueueTimeoutMs { get; set; } = 100;
    [DataMember(Name = "stopJoinTimeoutMs")] public int StopJoinTimeoutMs { get; set; } = 5000;
    [DataMember(Name = "reconnectDelaysMs")] public long[] ReconnectDelaysMs { get; set; } = new long[] { 1000, 2000, 5000, 10000 };

    [OnDeserializing]
    private void OnDeserializing(StreamingContext context)
    {
        ConnectTimeoutMs = 3000;
        ReadTimeoutMs = 3000;
        WriteTimeoutMs = 3000;
        HeartbeatIntervalMs = 1000;
        StatePollIntervalMs = 500;
        PlcHeartbeatPeriodMs = 1000;
        CommunicationQueueCapacity = 16;
        BusinessQueueCapacity = 32;
        FeedbackQueueCapacity = 32;
        TestQueueCapacity = 8;
        QueueEnqueueTimeoutMs = 100;
        StopJoinTimeoutMs = 5000;
        ReconnectDelaysMs = new long[] { 1000, 2000, 5000, 10000 };
    }
}

[DataContract]
public sealed class PlcConfig
{
    [DataMember(Name = "moduleId")] public string ModuleId { get; set; }
    [DataMember(Name = "ip")] public string Ip { get; set; }
    [DataMember(Name = "rack")] public int Rack { get; set; }
    [DataMember(Name = "slot")] public int Slot { get; set; }
    [DataMember(Name = "db")] public int Db { get; set; } = 50;
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; } = 266;
    [DataMember(Name = "plcHeartbeatBit")] public int PlcHeartbeatBit { get; set; } = 0;
    [DataMember(Name = "mesHeartbeatBit")] public int MesHeartbeatBit { get; set; } = 7;
    [DataMember(Name = "interaction")] public PlcBitConfig Interaction { get; set; }
    [DataMember(Name = "partProcessResult")] public PlcBitConfig PartProcessResult { get; set; }
    [DataMember(Name = "partProcessFailure")] public PlcBitConfig PartProcessFailure { get; set; }
    [DataMember(Name = "readPermission")] public PlcBitConfig ReadPermission { get; set; }
    [DataMember(Name = "judgement")] public UIntConfig Judgement { get; set; }
    [DataMember(Name = "testValue")] public RealConfig TestValue { get; set; }
    [DataMember(Name = "saveStatus")] public PlcBitConfig SaveStatus { get; set; }
    [DataMember(Name = "saveFailure")] public PlcBitConfig SaveFailure { get; set; }
    [DataMember(Name = "barcode")] public BarcodeConfig Barcode { get; set; }

    [OnDeserializing]
    private void OnDeserializing(StreamingContext context)
    {
        Db = 50;
        ByteOffset = 266;
        PlcHeartbeatBit = 0;
        MesHeartbeatBit = 7;
    }
}

[DataContract]
public sealed class PlcBitConfig
{
    [DataMember(Name = "name")] public string Name { get; set; }
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "bit")] public int Bit { get; set; }
    [DataMember(Name = "initialValue")] public bool InitialValue { get; set; }
    [DataMember(Name = "description")] public string Description { get; set; }
}

[DataContract]
public sealed class BarcodeConfig
{
    [DataMember(Name = "name")] public string Name { get; set; }
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "maxLength")] public int MaxLength { get; set; } = 64;
    [DataMember(Name = "encoding")] public string Encoding { get; set; } = "ASCII";
    [DataMember(Name = "description")] public string Description { get; set; }

    [OnDeserializing]
    private void OnDeserializing(StreamingContext context)
    {
        MaxLength = 64;
        Encoding = "ASCII";
    }
}

[DataContract]
public sealed class RealConfig
{
    [DataMember(Name = "name")] public string Name { get; set; }
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "length")] public int Length { get; set; } = 4;
    [DataMember(Name = "description")] public string Description { get; set; }

    [OnDeserializing]
    private void OnDeserializing(StreamingContext context)
    {
        Length = 4;
    }
}

[DataContract]
public sealed class UIntConfig
{
    [DataMember(Name = "name")] public string Name { get; set; }
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "length")] public int Length { get; set; } = 2;
    [DataMember(Name = "description")] public string Description { get; set; }

    [OnDeserializing]
    private void OnDeserializing(StreamingContext context)
    {
        Length = 2;
    }
}
