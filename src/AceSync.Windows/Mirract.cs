using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AceSync.Core;

namespace AceSync.Windows;

/// <summary>Windows user-local adapter. Never starts the bridge, installs a driver or changes its configuration.</summary>
public sealed class Mirract : IDisposable
{
    private readonly HttpClient client;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static readonly string ProgramFolder = Path.Combine(Local,"Programs","Mirract");
    private static readonly string Config = Path.Combine(Local,"iPhoneMirror");
    private static readonly string ProgramFile = Path.Combine(ProgramFolder,"iPhoneMirror.exe");
    public static bool Installed => File.Exists(ProgramFile) && File.Exists(Path.Combine(Config,"automation-key.bin"));

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(IntPtr table, ref int length, bool sort, int family, int tableClass, int reserved);

    // Check the owner of the established server-side socket, including both ports, before sending headers.
    private static bool IsMirract(Socket socket)
    {
        const int AF_INET = 2, TCP_TABLE_OWNER_PID_CONNECTIONS = 4;
        int length = 0;
        GetExtendedTcpTable(IntPtr.Zero,ref length,false,AF_INET,TCP_TABLE_OWNER_PID_CONNECTIONS,0);
        if (length < 4 || length > 16000000) return false;
        var table = Marshal.AllocHGlobal(length);
        try
        {
            if (GetExtendedTcpTable(table,ref length,false,AF_INET,TCP_TABLE_OWNER_PID_CONNECTIONS,0) != 0) return false;
            int local = ((IPEndPoint)socket.LocalEndPoint!).Port;
            int remote = ((IPEndPoint)socket.RemoteEndPoint!).Port;
            int count = Marshal.ReadInt32(table);
            static int Port(IntPtr row,int offset) => (ushort)IPAddress.NetworkToHostOrder(Marshal.ReadInt16(row,offset));
            for (int n = 0; n < count && n < (length-4)/24; n++)
            {
                var row = table + 4 + n*24;
                if (Marshal.ReadInt32(row) != 5 || Port(row,8) != remote || Port(row,16) != local ||
                    Marshal.ReadInt32(row,4) != 0x0100007f || Marshal.ReadInt32(row,12) != 0x0100007f) continue;
                using var process = Process.GetProcessById(Marshal.ReadInt32(row,20));
                return string.Equals(process.MainModule?.FileName, ProgramFile, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }
        finally { Marshal.FreeHGlobal(table); }
    }

    public Mirract()
    {
        using var settings = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Config,"settings.json")));
        var api = settings.RootElement.GetProperty("AutomationApi");
        int port = api.GetProperty("Port").GetInt32();
        if (!api.GetProperty("Enabled").GetBoolean() || port is <1024 or >65535) throw new InvalidOperationException();
        var handler = new SocketsHttpHandler {
            AllowAutoRedirect = false, UseProxy = false, UseCookies = false,
            ConnectCallback = async (_,ct) =>
            {
                var socket = new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(IPAddress.Loopback,port,ct);
                    if (!IsMirract(socket)) throw new IOException("Fonte local não confirmada.");
                    return new NetworkStream(socket,true);
                }
                catch { socket.Dispose(); throw; }
            }
        };
        client = new HttpClient(handler) {
            BaseAddress = new Uri($"http://127.0.0.1:{port}/api/v1/"),
            Timeout = TimeSpan.FromSeconds(4), MaxResponseContentBufferSize = 32*1024*1024
        };
        var secret = ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(Config,"automation-key.bin")),
            "iPhoneMirror.Automation.v1"u8.ToArray(),DataProtectionScope.CurrentUser);
        try
        {
            if (secret.Length != 64 || !secret.All(b => char.IsAsciiHexDigit((char)b))) throw new InvalidDataException();
            client.DefaultRequestHeaders.Add("X-API-Key",Encoding.UTF8.GetString(secret));
        }
        finally { CryptographicOperations.ZeroMemory(secret); }
    }

    private static string Route(string id,string action)
    {
        if (string.IsNullOrWhiteSpace(id) || id is "." or "..") throw new InvalidDataException();
        return "devices/"+Uri.EscapeDataString(id)+"/"+action;
    }

    private async Task<T> Read<T>(string path,CancellationToken ct)
    {
        using var response = await client.GetAsync(path,ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json,ct))!;
    }

    private record Listing(PhoneInfo[] Devices);
    public async Task<PhoneInfo[]> List(CancellationToken ct) => (await Read<Listing>("devices",ct)).Devices;
    public Task<PhoneState> Status(string id,CancellationToken ct) => Read<PhoneState>(Route(id,"status"),ct);

    public async Task<Frame> Screenshot(string id,CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,Route(id,"screenshot"));
        request.Headers.Add("Accept","image/png");
        using var r = await client.SendAsync(request,ct);
        r.EnsureSuccessStatusCode();
        if (!r.Headers.TryGetValues("X-Screenshot-Geometry-Version",out var values)) throw new InvalidDataException();
        return new Frame(await r.Content.ReadAsByteArrayAsync(ct),values.Single());
    }

    private async Task<HttpResponseMessage> Post(string id,string action,object? data,string? token,CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,Route(id,action));
        if (data != null) request.Content = JsonContent.Create(data);
        if (token != null) request.Headers.Add("X-Control-Session",token);
        var result = await client.SendAsync(request,ct);
        if (!result.IsSuccessStatusCode)
        {
            using (result) result.EnsureSuccessStatusCode();
        }
        return result;
    }

    public async Task<Reservation> Acquire(string id,string? token,CancellationToken ct)
    {
        using var result = await Post(id,"control/acquire",new {durationSeconds=15},token,ct);
        return (await result.Content.ReadFromJsonAsync<Reservation>(Json,ct))!;
    }

    public async Task Release(string id,string token)
    {
        using var result = await Post(id,"control/release",null,token,CancellationToken.None);
    }

    public async Task Input(string id,string token,string action,object data,CancellationToken ct)
    {
        if (action is not ("tap" or "swipe" or "key" or "text" or "long-press")) throw new ArgumentException();
        using var result = await Post(id,"input/"+action,data,token,ct);
    }

    public void Dispose() => client.Dispose();
}
