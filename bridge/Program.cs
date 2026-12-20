using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

const string AllowedOrigin = "https://tdpkokchahai.mywebapp.website";
const string ListenUrl = "http://127.0.0.1:17842";

var localDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TDP");
Directory.CreateDirectory(localDir);
var keyPath = Path.Combine(localDir, "bridge.key");
string bridgeKey;
if (File.Exists(keyPath))
{
    bridgeKey = (await File.ReadAllTextAsync(keyPath)).Trim();
}
else
{
    bridgeKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .Replace("+", "-").Replace("/", "_").TrimEnd('=');
    await File.WriteAllTextAsync(keyPath, bridgeKey, Encoding.UTF8);
    try { File.SetAttributes(keyPath, File.GetAttributes(keyPath) | FileAttributes.Hidden); } catch { }
}

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("TDP Local Bridge");
Console.WriteLine("กำลังเปิดบริการเฉพาะภายในโน้ตบุ๊ก: " + ListenUrl);
Console.WriteLine("รหัสเชื่อมต่อสำหรับหน้าเว็บ (เก็บไว้เป็นความลับ):");
Console.WriteLine(bridgeKey);
Console.WriteLine("ห้ามส่งรหัสนี้ให้บุคคลอื่น · กด Ctrl+C เพื่อปิดบริการ");

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(ListenUrl);
builder.Logging.ClearProviders();
var app = builder.Build();

app.Use(async (context, next) =>
{
    var origin = context.Request.Headers["Origin"].ToString();

    if (context.Request.Method == "OPTIONS")
    {
        if (origin != AllowedOrigin)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        SetCors(context);
        context.Response.StatusCode = StatusCodes.Status204NoContent;
        return;
    }

    if (origin != AllowedOrigin)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new { error = "Origin is not allowed." });
        return;
    }

    SetCors(context);
    var supplied = context.Request.Headers["X-TDP-Bridge-Key"].ToString();
    var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
    var expectedBytes = Encoding.UTF8.GetBytes(bridgeKey);
    if (suppliedBytes.Length != expectedBytes.Length ||
        !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { error = "Bridge key is invalid." });
        return;
    }

    await next();
});

app.MapGet("/api/status", () =>
{
    try
    {
        return (IResult)Results.Ok(new { ok = true, readers = SmartCard.GetReaders() });
    }
    catch (Exception ex)
    {
        return (IResult)Results.Problem(title: "ตรวจสอบเครื่องอ่านบัตรไม่สำเร็จ", detail: ex.Message, statusCode: 503);
    }
});

app.MapPost("/api/read", (ReadRequest request) =>
{
    try
    {
        var result = SmartCard.ReadCard(request.ReaderName);
        return (IResult)Results.Ok(result);
    }
    catch (Exception ex)
    {
        // Never log card fields, card numbers, addresses or photographs.
        return (IResult)Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/api/ping", () => Results.Ok(new { ok = true, service = "TDP Local Bridge" }));

await app.RunAsync();

static void SetCors(HttpContext context)
{
    context.Response.Headers["Access-Control-Allow-Origin"] = AllowedOrigin;
    context.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
    context.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type, X-TDP-Bridge-Key";
    context.Response.Headers["Access-Control-Max-Age"] = "600";
    context.Response.Headers["Access-Control-Allow-Private-Network"] = "true";
    context.Response.Headers["Vary"] = "Origin";
}

public sealed record ReadRequest(string? ReaderName);

internal static class SmartCard
{
    private const int Success = 0;
    private const int NoReadersAvailable = unchecked((int)0x8010002E);
    private const uint ScopeSystem = 2;
    private const uint ShareShared = 2;
    private const uint ProtocolT0 = 1;
    private const uint ProtocolT1 = 2;
    private const uint LeaveCard = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct IoRequest
    {
        public uint Protocol;
        public uint PciLength;
    }

    [DllImport("winscard.dll")]
    private static extern int SCardEstablishContext(uint scope, IntPtr reserved1, IntPtr reserved2, out IntPtr context);

    [DllImport("winscard.dll", CharSet = CharSet.Unicode)]
    private static extern int SCardListReaders(IntPtr context, string? groups, StringBuilder? readers, ref uint characters);

    [DllImport("winscard.dll", CharSet = CharSet.Unicode)]
    private static extern int SCardConnect(IntPtr context, string readerName, uint shareMode, uint preferredProtocols, out IntPtr card, out uint activeProtocol);

    [DllImport("winscard.dll")]
    private static extern int SCardTransmit(IntPtr card, ref IoRequest sendPci, byte[] sendBuffer, uint sendLength, IntPtr receivePci, byte[] receiveBuffer, ref uint receiveLength);

    [DllImport("winscard.dll")]
    private static extern int SCardDisconnect(IntPtr card, uint disposition);

    [DllImport("winscard.dll")]
    private static extern int SCardReleaseContext(IntPtr context);

    public static string[] GetReaders()
    {
        IntPtr context = IntPtr.Zero;
        Check(SCardEstablishContext(ScopeSystem, IntPtr.Zero, IntPtr.Zero, out context), "เปิด Windows Smart Card Service ไม่สำเร็จ");
        try
        {
            uint size = 0;
            var rc = SCardListReaders(context, null, null, ref size);
            if (rc == NoReadersAvailable || size == 0) return Array.Empty<string>();
            if (rc != 0 && rc != unchecked((int)0x80100008)) Check(rc, "ค้นหาเครื่องอ่านบัตรไม่สำเร็จ");

            var buffer = new StringBuilder((int)size);
            Check(SCardListReaders(context, null, buffer, ref size), "อ่านรายชื่อเครื่องอ่านบัตรไม่สำเร็จ");
            return buffer.ToString().Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        finally
        {
            SCardReleaseContext(context);
        }
    }

    public static object ReadCard(string? requestedReader)
    {
        var readers = GetReaders();
        if (readers.Length == 0) throw new InvalidOperationException("ไม่พบเครื่องอ่านบัตร กรุณาเสียบ Zoweetek และตรวจสอบ Windows Smart Card Service");
        var readerName = string.IsNullOrWhiteSpace(requestedReader) ? readers[0] : requestedReader;
        if (!readers.Contains(readerName, StringComparer.Ordinal))
            throw new InvalidOperationException("เครื่องอ่านบัตรที่เลือกไม่อยู่ในรายการอุปกรณ์ที่ตรวจพบ");

        IntPtr context = IntPtr.Zero;
        IntPtr card = IntPtr.Zero;
        Check(SCardEstablishContext(ScopeSystem, IntPtr.Zero, IntPtr.Zero, out context), "เปิด Smart Card Context ไม่สำเร็จ");
        try
        {
            Check(SCardConnect(context, readerName, ShareShared, ProtocolT0 | ProtocolT1, out card, out var protocol), "เชื่อมต่อบัตรไม่สำเร็จ กรุณาใส่บัตรให้ถูกด้าน");
            var select = new byte[] { 0x00, 0xA4, 0x04, 0x00, 0x08, 0xA0, 0x00, 0x00, 0x00, 0x54, 0x48, 0x00, 0x01 };
            _ = Exchange(card, protocol, select);

            var citizenId = Ascii(ReadBinary(card, protocol, 0x0004, 13));
            var thaiRaw = Decode(ReadBinary(card, protocol, 0x0011, 100));
            var englishRaw = Decode(ReadBinary(card, protocol, 0x0075, 100));
            var birthDate = FormatDate(Ascii(ReadBinary(card, protocol, 0x00D9, 8)));
            var genderBytes = ReadBinary(card, protocol, 0x00E1, 1);
            var gender = genderBytes.Length > 0 && (genderBytes[0] == 1 || genderBytes[0] == (byte)'1') ? "ชาย"
                : genderBytes.Length > 0 && (genderBytes[0] == 2 || genderBytes[0] == (byte)'2') ? "หญิง" : "ไม่ระบุ";
            var issuer = Decode(ReadBinary(card, protocol, 0x00F6, 100));
            var issueDate = FormatDate(Ascii(ReadBinary(card, protocol, 0x0167, 8)));
            var expiryDate = FormatDate(Ascii(ReadBinary(card, protocol, 0x016F, 8)));
            var address = Decode(ReadBinary(card, protocol, 0x1579, 100));

            var photoBytes = new List<byte>(6000);
            for (var part = 0; part < 20; part++)
            {
                var offset = 0x017B + (part * 0x00FF);
                photoBytes.AddRange(ReadBinary(card, protocol, offset, 0xFF));
            }
            var photo = TrimJpeg(photoBytes.ToArray());
            string? photoDataUrl = photo.Length > 100 ? "data:image/jpeg;base64," + Convert.ToBase64String(photo) : null;

            string requestId = "";
            try { requestId = Decode(ReadBinary(card, protocol, 0x1619, 14)); } catch { }

            var th = SplitName(thaiRaw);
            var en = SplitName(englishRaw);
            return new
            {
                citizenId = Clean(citizenId),
                fullNameTh = JoinName(th),
                fullNameEn = JoinName(en),
                nameTh = new { title = th.ElementAtOrDefault(0), firstName = th.ElementAtOrDefault(1), lastName = th.ElementAtOrDefault(2) },
                nameEn = new { title = en.ElementAtOrDefault(0), firstName = en.ElementAtOrDefault(1), lastName = en.ElementAtOrDefault(2) },
                birthDate,
                gender,
                cardIssuer = Clean(issuer),
                issueDate,
                expiryDate,
                address = Clean(address),
                requestId = Clean(requestId),
                photoDataUrl,
                readAt = DateTimeOffset.Now
            };
        }
        finally
        {
            if (card != IntPtr.Zero) SCardDisconnect(card, LeaveCard);
            SCardReleaseContext(context);
        }
    }

    private static byte[] ReadBinary(IntPtr card, uint protocol, int offset, int length)
    {
        var apdu = new byte[] { 0x80, 0xB0, (byte)(offset >> 8), (byte)(offset & 0xFF), 0x02, 0x00, (byte)(length == 256 ? 0 : length) };
        return Exchange(card, protocol, apdu);
    }

    private static byte[] Exchange(IntPtr card, uint protocol, byte[] command, int depth = 0)
    {
        if (depth > 3) throw new InvalidOperationException("บัตรตอบกลับเกินจำนวนครั้งที่รองรับ");
        var response = TransmitRaw(card, protocol, command);
        if (response.Length < 2) throw new InvalidOperationException("ได้รับคำตอบจากบัตรไม่สมบูรณ์");
        var sw1 = response[^2];
        var sw2 = response[^1];
        var payload = response[..^2];

        if (sw1 == 0x6C)
        {
            var corrected = (byte[])command.Clone();
            corrected[^1] = sw2;
            return Exchange(card, protocol, corrected, depth + 1);
        }
        if (sw1 == 0x61)
        {
            var more = Exchange(card, protocol, new byte[] { 0x00, 0xC0, 0x00, 0x00, sw2 }, depth + 1);
            return payload.Concat(more).ToArray();
        }
        if (sw1 != 0x90 || sw2 != 0x00)
            throw new InvalidOperationException($"อ่านข้อมูลจากชิปไม่สำเร็จ (สถานะ {sw1:X2}{sw2:X2})");
        return payload;
    }

    private static byte[] TransmitRaw(IntPtr card, uint protocol, byte[] command)
    {
        var sendPci = new IoRequest { Protocol = protocol, PciLength = (uint)Marshal.SizeOf<IoRequest>() };
        var receive = new byte[4096];
        uint receiveLength = (uint)receive.Length;
        var rc = SCardTransmit(card, ref sendPci, command, (uint)command.Length, IntPtr.Zero, receive, ref receiveLength);
        Check(rc, "ส่งคำสั่งไปยังบัตรไม่สำเร็จ");
        return receive[..(int)receiveLength];
    }

    private static string Decode(byte[] data)
    {
        var text = Encoding.GetEncoding(874).GetString(data);
        return Clean(text);
    }

    private static string Ascii(byte[] data) => Encoding.ASCII.GetString(data);

    private static string Clean(string? text) =>
        (text ?? "").Replace("\0", "").Replace("\r", " ").Replace("\n", " ").Trim().Trim('#').Trim();

    private static string[] SplitName(string raw) =>
        raw.Split('#', StringSplitOptions.TrimEntries).Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();

    private static string JoinName(string[] parts) => string.Join(" ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));

    private static string FormatDate(string raw)
    {
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length != 8) return Clean(raw);
        // Keep the year exactly as supplied by the card; do not silently convert Buddhist/Gregorian calendar.
        return digits.Substring(6, 2) + "/" + digits.Substring(4, 2) + "/" + digits.Substring(0, 4);
    }

    private static byte[] TrimJpeg(byte[] bytes)
    {
        var start = -1;
        for (var i = 0; i < bytes.Length - 1; i++)
        {
            if (bytes[i] == 0xFF && bytes[i + 1] == 0xD8) { start = i; break; }
        }
        if (start < 0) return Array.Empty<byte>();
        for (var i = start + 2; i < bytes.Length - 1; i++)
            if (bytes[i] == 0xFF && bytes[i + 1] == 0xD9) return bytes[start..(i + 2)];
        return bytes[start..];
    }

    private static void Check(int code, string message)
    {
        if (code != Success) throw new InvalidOperationException($"{message} (Windows Smart Card code 0x{code:X8})");
    }
}
