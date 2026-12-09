using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;

internal static class Program
{
    private const string Snap7Library = "snap7.dll";
    private const int ServerDbArea = 5;

    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr Srv_Create();
    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl)] private static extern int Srv_Destroy(ref IntPtr server);
    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl)] private static extern int Srv_Start(IntPtr server);
    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl)] private static extern int Srv_Stop(IntPtr server);
    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl)] private static extern int Srv_RegisterArea(IntPtr server, int areaCode, ushort index, IntPtr data, int size);
    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl)] private static extern int Srv_UnregisterArea(IntPtr server, int areaCode, ushort index);
    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl)] private static extern int Srv_GetStatus(IntPtr server, out int serverStatus, out int cpuStatus, out int clients);
    [DllImport(Snap7Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)] private static extern int Srv_ErrorText(int error, IntPtr message, int textSize);

    private static void Main(string[] args)
    {
        try { Run(args); }
        catch (Exception ex)
        {
            Console.Error.WriteLine("SERVER FAILED type={0} message={1}", ex.GetType().FullName, ex.Message);
            Environment.ExitCode = 1;
        }
    }

    private static void Run(string[] args)
    {
        SimulatorPlcConfig configured = LoadConfiguredPlc(ReadString(args, "--config", null));
        int db = ReadInt(args, "--db", configured == null ? 1 : configured.Db);
        int heartbeatOffset = ReadInt(args, "--heartbeat-offset", configured == null ? 0 : configured.ByteOffset);
        int heartbeatBit = ReadInt(args, "--heartbeat-bit", configured == null ? 0 : configured.PlcHeartbeatBit);
        int heartbeatPeriod = ReadInt(args, "--heartbeat-period-ms", configured == null ? 1000 : configured.PlcHeartbeatPeriodMs);
        int length = ReadInt(args, "--length", CalculateLength(configured, heartbeatOffset));
        int stopAfterSeconds = ReadInt(args, "--stop-heartbeat-after-seconds", 0);

        if (db < 1 || db > ushort.MaxValue || length < 1) throw new ArgumentException("DB and length must be positive.");
        if (heartbeatOffset < 0 || heartbeatOffset >= length || heartbeatBit < 0 || heartbeatBit > 7)
            throw new ArgumentException("Heartbeat address is outside the registered DB or has an invalid bit.");
        if (heartbeatPeriod < 100) throw new ArgumentException("Heartbeat period must be at least 100 ms.");

        byte[] buffer = new byte[length];
        InitializeConfiguredBits(buffer, configured, db);
        GCHandle pinned = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        IntPtr server = IntPtr.Zero;
        Timer heartbeatTimer = null;
        Timer heartbeatStopTimer = null;
        int heartbeatEnabled = 1;
        object bufferSync = new object();
        try
        {
            server = Srv_Create();
            if (server == IntPtr.Zero) throw new InvalidOperationException("Srv_Create returned null.");
            Check(Srv_RegisterArea(server, ServerDbArea, (ushort)db, pinned.AddrOfPinnedObject(), buffer.Length), "Srv_RegisterArea");
            Check(Srv_Start(server), "Srv_Start (TCP 102 may be occupied or require a different service to stop)");

            heartbeatTimer = new Timer(_ =>
            {
                if (Volatile.Read(ref heartbeatEnabled) == 0) return;
                lock (bufferSync)
                {
                    buffer[heartbeatOffset] = (byte)(buffer[heartbeatOffset] ^ (1 << heartbeatBit));
                }
            }, null, heartbeatPeriod, heartbeatPeriod);

            if (stopAfterSeconds > 0)
            {
                heartbeatStopTimer = new Timer(_ =>
                {
                    if (Interlocked.Exchange(ref heartbeatEnabled, 0) != 0)
                        Console.WriteLine("HEARTBEAT_STOPPED afterSeconds={0}", stopAfterSeconds);
                }, null, stopAfterSeconds * 1000, Timeout.Infinite);
            }

            Console.WriteLine("READY db={0} length={1} port=102 heartbeat=DB{2}.DBX{3}.{4} intervalMs={5}",
                db, length, db, heartbeatOffset, heartbeatBit, heartbeatPeriod);
            Console.WriteLine("Press Enter to stop.");
            while (!Console.KeyAvailable) { PrintStatus(server); Thread.Sleep(1000); }
            Console.ReadKey(true);
            Srv_Stop(server);
            Srv_UnregisterArea(server, ServerDbArea, (ushort)db);
        }
        finally
        {
            if (heartbeatStopTimer != null) heartbeatStopTimer.Dispose();
            if (heartbeatTimer != null) heartbeatTimer.Dispose();
            if (server != IntPtr.Zero) Srv_Destroy(ref server);
            if (pinned.IsAllocated) pinned.Free();
        }
    }

    private static SimulatorPlcConfig LoadConfiguredPlc(string configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath)) return null;
        if (!File.Exists(configPath)) throw new FileNotFoundException("找不到模拟器配置文件。", configPath);
        var serializer = new DataContractJsonSerializer(typeof(SimulatorRootConfig));
        using (var stream = File.OpenRead(configPath))
        {
            var root = (SimulatorRootConfig)serializer.ReadObject(stream);
            if (root == null || root.Plc == null || root.Plc.Length != 1)
                throw new InvalidDataException("模拟器要求配置且只能配置一个 PLC。 ");
            root.Plc[0].Communication = root.Communication;
            return root.Plc[0];
        }
    }

    private static int CalculateLength(SimulatorPlcConfig config, int heartbeatOffset)
    {
        int length = Math.Max(512, heartbeatOffset + 1);
        if (config == null) return length;
        length = Math.Max(length, config.ByteOffset + 1);
        length = Math.Max(length, config.Barcode == null ? 0 : config.Barcode.ByteOffset + config.Barcode.MaxLength + 2);
        length = Math.Max(length, config.TestValue == null ? 0 : config.TestValue.ByteOffset + config.TestValue.Length);
        length = Math.Max(length, config.Judgement == null ? 0 : config.Judgement.ByteOffset + config.Judgement.Length);
        return length;
    }

    private static void InitializeConfiguredBits(byte[] buffer, SimulatorPlcConfig config, int db)
    {
        if (config == null || config.Db != db) return;
        SetInitialBit(buffer, config.ByteOffset, config.PlcHeartbeatBit, false);
        SetInitialBit(buffer, config.ByteOffset, config.MesHeartbeatBit, false);
        SetInitialBit(buffer, config.Interaction, db);
        SetInitialBit(buffer, config.PartProcessResult, db);
        SetInitialBit(buffer, config.PartProcessFailure, db);
        SetInitialBit(buffer, config.ReadPermission, db);
        SetInitialBit(buffer, config.SaveStatus, db);
        SetInitialBit(buffer, config.SaveFailure, db);
    }

    private static void SetInitialBit(byte[] buffer, SimulatorBitConfig bit, int db)
    {
        if (bit != null && bit.Db == db) SetInitialBit(buffer, bit.ByteOffset, bit.Bit, bit.InitialValue);
    }

    private static void SetInitialBit(byte[] buffer, int offset, int bit, bool value)
    {
        if (offset < 0 || offset >= buffer.Length || bit < 0 || bit > 7) return;
        if (value) buffer[offset] = (byte)(buffer[offset] | (1 << bit));
        else buffer[offset] = (byte)(buffer[offset] & ~(1 << bit));
    }

    private static void PrintStatus(IntPtr server)
    {
        int serverStatus, cpuStatus, clients;
        if (Srv_GetStatus(server, out serverStatus, out cpuStatus, out clients) == 0)
            Console.WriteLine("STATUS server={0} cpu={1} clients={2}", serverStatus, cpuStatus, clients);
    }

    private static void Check(int result, string operation)
    {
        if (result == 0) return;
        IntPtr text = Marshal.AllocHGlobal(1024);
        try
        {
            Srv_ErrorText(result, text, 1024);
            throw new InvalidOperationException(operation + " failed: " + Marshal.PtrToStringAnsi(text));
        }
        finally { Marshal.FreeHGlobal(text); }
    }

    private static int ReadInt(string[] args, string name, int fallback)
    {
        for (int i = 0; i + 1 < args.Length; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return int.Parse(args[i + 1]);
        return fallback;
    }

    private static string ReadString(string[] args, string name, string fallback)
    {
        for (int i = 0; i + 1 < args.Length; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return fallback;
    }
}

[DataContract]
internal sealed class SimulatorRootConfig
{
    [DataMember(Name = "plc")] public SimulatorPlcConfig[] Plc { get; set; }
    [DataMember(Name = "communication")] public SimulatorCommunicationConfig Communication { get; set; }
}

[DataContract]
internal sealed class SimulatorPlcConfig
{
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "plcHeartbeatBit")] public int PlcHeartbeatBit { get; set; }
    [DataMember(Name = "mesHeartbeatBit")] public int MesHeartbeatBit { get; set; }
    [DataMember(Name = "interaction")] public SimulatorBitConfig Interaction { get; set; }
    [DataMember(Name = "partProcessResult")] public SimulatorBitConfig PartProcessResult { get; set; }
    [DataMember(Name = "partProcessFailure")] public SimulatorBitConfig PartProcessFailure { get; set; }
    [DataMember(Name = "readPermission")] public SimulatorBitConfig ReadPermission { get; set; }
    [DataMember(Name = "saveStatus")] public SimulatorBitConfig SaveStatus { get; set; }
    [DataMember(Name = "saveFailure")] public SimulatorBitConfig SaveFailure { get; set; }
    [DataMember(Name = "judgement")] public SimulatorValueConfig Judgement { get; set; }
    [DataMember(Name = "testValue")] public SimulatorValueConfig TestValue { get; set; }
    [DataMember(Name = "barcode")] public SimulatorBarcodeConfig Barcode { get; set; }
    [DataMember(Name = "communication")] public SimulatorCommunicationConfig Communication { get; set; }

    public int PlcHeartbeatPeriodMs
    {
        get { return Communication == null || Communication.PlcHeartbeatPeriodMs < 100 ? 1000 : Communication.PlcHeartbeatPeriodMs; }
    }
}

[DataContract]
internal sealed class SimulatorCommunicationConfig
{
    [DataMember(Name = "plcHeartbeatPeriodMs")] public int PlcHeartbeatPeriodMs { get; set; }
}

[DataContract]
internal sealed class SimulatorBitConfig
{
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "bit")] public int Bit { get; set; }
    [DataMember(Name = "initialValue")] public bool InitialValue { get; set; }
}

[DataContract]
internal sealed class SimulatorValueConfig
{
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "length")] public int Length { get; set; }
}

[DataContract]
internal sealed class SimulatorBarcodeConfig
{
    [DataMember(Name = "db")] public int Db { get; set; }
    [DataMember(Name = "byteOffset")] public int ByteOffset { get; set; }
    [DataMember(Name = "maxLength")] public int MaxLength { get; set; }
}
