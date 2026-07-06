using System;
using System.Linq;
using System.Text;
using HidLibrary;

const int DEVICE_VID = 0x35e6;
const int DEVICE_PID = 0xa4ac;

string? cmd = args.Length > 0 ? args[0].ToLowerInvariant() : "help";

switch (cmd)
{
    case "list": ListDevices(); break;
    case "info": InfoDevice(); break;
    case "read": ReadDevice(args); break;
    case "send": SendDevice(args); break;
    case "view": ViewDevice(args); break;
    case "help":
    default: PrintHelp(); break;
}

static string Str(byte[]? b) => b == null ? "(unknown)" : Encoding.ASCII.GetString(b).TrimEnd('\0', ' ');

static void ListDevices()
{
    Console.WriteLine("=== HID devices ===");
    var all = HidDevices.Enumerate().ToList();
    int idx = 0;
    foreach (var d in all)
    {
        bool match = d.Attributes.VendorId == DEVICE_VID && d.Attributes.ProductId == DEVICE_PID;
        string mark = match ? "  <== TARGET" : "";
        Console.WriteLine($"[{idx}] VID=0x{d.Attributes.VendorId:X4} PID=0x{d.Attributes.ProductId:X4}{mark}");
        Console.WriteLine($"     Description: {d.Description ?? "(unknown)"}");
        idx++;
    }
    Console.WriteLine($"\nTotal: {all.Count} device(s). Target matches: {all.Count(x => x.Attributes.VendorId == DEVICE_VID && x.Attributes.ProductId == DEVICE_PID)}");
}

static HidDevice? FindTarget()
{
    var devs = HidDevices.Enumerate().Where(d => d.Attributes.VendorId == DEVICE_VID && d.Attributes.ProductId == DEVICE_PID).ToList();
    return devs.Count == 0 ? null : devs[0];
}

static void InfoDevice()
{
    using var d = FindTarget();
    if (d == null)
    {
        Console.WriteLine($"ERROR: no HID device found for VID=0x{DEVICE_VID:X4} PID=0x{DEVICE_PID:X4}");
        Console.WriteLine("Run 'hid-dock list' to see all connected HID devices.");
        return;
    }

    Console.WriteLine($"FOUND target device: VID=0x{d.Attributes.VendorId:X4} PID=0x{d.Attributes.ProductId:X4}");
    Console.WriteLine($"Description: {d.Description ?? "(unknown)"}");
    Console.WriteLine($"DevicePath:  {d.DevicePath}");
    Console.WriteLine($"IsConnected: {d.IsConnected}");

    d.OpenDevice();
    if (!d.IsOpen)
    {
        Console.WriteLine("ERROR: OpenDevice() failed - device may be in use by another program.");
        Console.WriteLine("Close any app holding the HID device (e.g. AcasisFlowDeskAi) and retry.");
        return;
    }

    try
    {
        Console.WriteLine("OPENED successfully.");
        Console.WriteLine($"  Version:                0x{d.Attributes.Version:X4}");
        Console.WriteLine($"  UsagePage:              0x{d.Capabilities.UsagePage:X4}");
        Console.WriteLine($"  Usage:                  0x{d.Capabilities.Usage:X4}");
        Console.WriteLine($"  InputReportByteLength:  {d.Capabilities.InputReportByteLength}");
        Console.WriteLine($"  OutputReportByteLength: {d.Capabilities.OutputReportByteLength}");
        Console.WriteLine($"  FeatureReportByteLength:{d.Capabilities.FeatureReportByteLength}");

        byte[]? mfg = null, prod = null, serial = null;
        d.ReadManufacturer(out mfg);
        d.ReadProduct(out prod);
        d.ReadSerialNumber(out serial);
        Console.WriteLine($"  Manufacturer:           {Str(mfg)}");
        Console.WriteLine($"  Product:                {Str(prod)}");
        Console.WriteLine($"  SerialNumber:           {Str(serial)}");
        Console.WriteLine("CONNECTED. Device is open and ready.");
    }
    finally { d.CloseDevice(); }
}

static void ReadDevice(string[] args)
{
    int count = 1, timeout = 2000;
    for (int i = 1; i < args.Length; i++)
        if (int.TryParse(args[i], out int v)) { if (i == 1) count = v; else timeout = v; }

    using var d = FindTarget();
    if (d == null) { Console.WriteLine("ERROR: target device not found."); return; }
    d.OpenDevice();
    if (!d.IsOpen) { Console.WriteLine("ERROR: OpenDevice() failed."); return; }

    try
    {
        Console.WriteLine($"Reading {count} report(s), timeout={timeout}ms each...");
        for (int i = 0; i < count; i++)
        {
            var r = d.ReadReport(timeout);
            if (r.ReadStatus == HidDeviceData.ReadStatus.Success)
                Console.WriteLine($"[{i}] ({r.Data.Length}B) {ToHex(r.Data)}");
            else
                Console.WriteLine($"[{i}] no report: {r.ReadStatus}");
        }
    }
    finally { d.CloseDevice(); }
}

static void ViewDevice(string[] args)
{
    if (args.Length < 2) { Console.WriteLine("usage: hid-dock view <dataSync|shortcuts|video|pcRemote>"); Console.WriteLine("  dataSync=数据同步, shortcuts=快捷操作, video=视频, pcRemote=PC遥控"); return; }
    var viewMap = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase)
    {
        { "dataSync", 0 },
        { "shortcuts", 1 },
        { "video", 2 },
        { "pcRemote", 3 },
    };
    string key = args[1];
    if (!viewMap.TryGetValue(key, out byte viewByte)) { Console.WriteLine($"ERROR: unknown view '{key}'. Use dataSync|shortcuts|video|pcRemote."); return; }

    using var d = FindTarget();
    if (d == null) { Console.WriteLine("ERROR: target device not found."); return; }
    d.OpenDevice();
    if (!d.IsOpen) { Console.WriteLine("ERROR: OpenDevice() failed - device may be held by another app (close AcasisFlowDeskAi)."); return; }

    try
    {
        // 64-byte protocol packet: [0]=action(4=SET_DASHBOARD_VIEW) [1..5]=0 [6]=viewByte [7..63]=0
        var packet = new byte[64];
        packet[0] = 0x04;            // ACTION.SET_DASHBOARD_VIEW
        packet[6] = viewByte;        // view byte (dataSync=0, shortcuts=1, video=2, pcRemote=3)
        // packet[7]=0, rest already 0

        // HID frame = 1-byte report id + 64-byte packet
        int outLen = d.Capabilities.OutputReportByteLength;
        var frame = new byte[outLen];
        frame[0] = 0x00;             // report id
        for (int i = 0; i < Math.Min(64, outLen - 1); i++) frame[i + 1] = packet[i];

        bool ok = d.Write(frame);
        if (ok)
            Console.WriteLine($"SENT view='{key}' (viewByte={viewByte}). 64-byte packet: {ToHex(packet)}");
        else
            Console.WriteLine("ERROR: Write failed.");
    }
    finally { d.CloseDevice(); }
}

static void SendDevice(string[] args)
{
    if (args.Length < 2) { Console.WriteLine("usage: hid-dock send <hex>   e.g. hid-dock send 01020304"); return; }
    var bytes = ParseHex(args[1]);
    if (bytes == null) { Console.WriteLine("ERROR: invalid hex string."); return; }

    using var d = FindTarget();
    if (d == null) { Console.WriteLine("ERROR: target device not found."); return; }
    d.OpenDevice();
    if (!d.IsOpen) { Console.WriteLine("ERROR: OpenDevice() failed."); return; }

    try
    {
        int outLen = d.Capabilities.OutputReportByteLength;
        var data = new byte[outLen];
        data[0] = 0x00; // report id
        for (int i = 0; i < Math.Min(bytes.Length, outLen - 1); i++) data[i + 1] = bytes[i];
        bool ok = d.Write(data);
        Console.WriteLine(ok ? $"SENT {bytes.Length} byte(s) payload ({outLen}B frame)." : "ERROR: Write failed.");
    }
    finally { d.CloseDevice(); }
}

static void PrintHelp()
{
    Console.WriteLine("hid-dock - connect to Acasis Flow HID dock (VID=0x35e6 PID=0xa4ac)");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  info            Open target device and print capabilities (verifies connection)");
    Console.WriteLine("  list            List all connected HID devices");
    Console.WriteLine("  read [n] [ms]   Read n input reports (default 1, timeout 2000ms)");
    Console.WriteLine("  view <name>     Switch dock view (dataSync|shortcuts|video|pcRemote)");
    Console.WriteLine("  send <hex>      Write output report payload (hex bytes, e.g. 01020304)");
}

static byte[]? ParseHex(string s)
{
    s = s.Replace(" ", "").Replace("0x", "");
    if (s.Length % 2 != 0) return null;
    var b = new byte[s.Length / 2];
    for (int i = 0; i < b.Length; i++)
        if (!byte.TryParse(s.AsSpan(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out b[i])) return null;
    return b;
}

static string ToHex(byte[] data) => string.Join(" ", data.Select(b => b.ToString("X2")));
