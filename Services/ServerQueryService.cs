using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Daisy;

public sealed class ServerQueryService : IServerQueryService
{
    private const string DzsaServerListUrl = "https://dayzsalauncher.com/api/v1/launcher/servers/dayz";
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

    public async Task<ServerItem> QueryA2sAsync(string address, int gamePort, int queryPort)
    {
        using var client = new UdpClient();
        client.Connect(address, queryPort);
        client.Client.ReceiveTimeout = 3000;

        var request = BuildA2sInfoRequest(null);
        var stopwatch = Stopwatch.StartNew();
        await client.SendAsync(request, request.Length);
        var response = await ReceiveWithTimeoutAsync(client);

        if (response.Length >= 9 && response[4] == 0x41)
        {
            var challenge = BitConverter.ToInt32(response, 5);
            request = BuildA2sInfoRequest(challenge);
            await client.SendAsync(request, request.Length);
            response = await ReceiveWithTimeoutAsync(client);
        }

        stopwatch.Stop();
        var info = ParseA2sInfo(response);
        info.Address = address;
        info.GamePort = gamePort > 0 ? gamePort : (info.GamePort > 0 ? info.GamePort : queryPort);
        info.QueryPort = queryPort;
        info.PingMs = (int)Math.Max(1, stopwatch.ElapsedMilliseconds);
        info.LastSeen = DateTime.Now;
        info.Status = "Online";
        return info;
    }

    public async Task<List<ServerItem>> QueryDzsaPublicServersAsync()
    {
        using var response = await HttpClient.GetAsync(DzsaServerListUrl);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);
        var root = document.RootElement;
        if (!root.TryGetProperty("result", out var result) || result.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("DZSA response does not contain a server result list.");

        var servers = new List<ServerItem>();
        foreach (var item in result.EnumerateArray())
        {
            if (!item.TryGetProperty("endpoint", out var endpoint)) continue;

            var address = GetJsonString(endpoint, "ip");
            var queryPort = GetJsonInt(endpoint, "port");
            if (string.IsNullOrWhiteSpace(address) || queryPort <= 0) continue;

            var gamePort = GetJsonInt(item, "gamePort");
            var serverName = GetJsonString(item, "name", address);
            var map = GetJsonString(item, "map", "Map unknown");
            var classifierText = $"{serverName} {map} {GetJsonString(item, "description")} {GetJsonString(item, "mission")}";

            var serverMods = new List<ServerMod>();
            if (item.TryGetProperty("mods", out var modsEl) && modsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var m in modsEl.EnumerateArray())
                {
                    var modId = GetJsonIdString(m, "steamId")
                        ?? GetJsonIdString(m, "workshopId")
                        ?? GetJsonIdString(m, "id")
                        ?? string.Empty;
                    var modName = GetJsonString(m, "name");
                    if (!string.IsNullOrEmpty(modId) || !string.IsNullOrEmpty(modName))
                        serverMods.Add(new ServerMod { Id = modId, Name = modName });
                }
            }

            servers.Add(new ServerItem
            {
                Name = serverName,
                Address = address,
                GamePort = gamePort > 0 ? gamePort : queryPort,
                QueryPort = queryPort,
                Map = map,
                Players = GetJsonInt(item, "players"),
                MaxPlayers = GetJsonInt(item, "maxPlayers"),
                RequiresPassword = GetJsonBool(item, "password"),
                FirstPersonOnly = GetJsonBool(item, "firstPersonOnly") || IsFirstPersonOnlyServer(classifierText),
                IsPvp = ContainsServerTag(classifierText, "pvp"),
                IsPve = ContainsServerTag(classifierText, "pve"),
                Version = GetJsonString(item, "version"),
                LastSeen = DateTime.Now,
                Status = "DZSA index",
                Mods = serverMods
            });
        }

        if (servers.Count == 0)
            throw new InvalidDataException("DZSA server index returned no usable servers.");

        return servers;
    }

    public async Task<List<IPEndPoint>> QuerySteamMasterAsync(int limit)
    {
        var results = new List<IPEndPoint>();
        using var client = new UdpClient();
        var addresses = await Dns.GetHostAddressesAsync("hl2master.steampowered.com");
        var masterAddress = addresses.First(a => a.AddressFamily == AddressFamily.InterNetwork);
        var master = new IPEndPoint(masterAddress, 27011);
        var seed = "0.0.0.0:0";
        var filter = "\\appid\\221100";

        while (results.Count < limit)
        {
            var request = BuildMasterServerRequest(seed, filter);
            await client.SendAsync(request, request.Length, master);
            var response = await ReceiveWithTimeoutAsync(client);

            if (response.Length < 12 || response[4] != 0x66) break;

            var offset = 6;
            IPEndPoint? last = null;
            while (offset + 6 <= response.Length && results.Count < limit)
            {
                var ip = new IPAddress(new[] { response[offset], response[offset + 1], response[offset + 2], response[offset + 3] });
                var port = (response[offset + 4] << 8) | response[offset + 5];
                offset += 6;

                if (ip.Equals(IPAddress.Any) && port == 0) return results;

                last = new IPEndPoint(ip, port);
                results.Add(last);
            }

            if (last is null) break;
            seed = $"{last.Address}:{last.Port}";
        }

        return results;
    }

    private static byte[] BuildA2sInfoRequest(int? challenge)
    {
        var payload = new List<byte> { 0xFF, 0xFF, 0xFF, 0xFF, 0x54 };
        payload.AddRange(Encoding.ASCII.GetBytes("Source Engine Query"));
        payload.Add(0);
        if (challenge.HasValue) payload.AddRange(BitConverter.GetBytes(challenge.Value));
        return payload.ToArray();
    }

    private static async Task<byte[]> ReceiveWithTimeoutAsync(UdpClient client)
    {
        var receiveTask = client.ReceiveAsync();
        var completed = await Task.WhenAny(receiveTask, Task.Delay(3000));
        if (completed != receiveTask) throw new TimeoutException("No response within 3 seconds");
        return receiveTask.Result.Buffer;
    }

    private static ServerItem ParseA2sInfo(byte[] data)
    {
        if (data.Length < 6 || data[0] != 0xFF || data[1] != 0xFF || data[2] != 0xFF || data[3] != 0xFF || data[4] != 0x49)
            throw new InvalidDataException("Unexpected A2S_INFO response");

        var offset = 5;
        offset++;
        var name = ReadNullString(data, ref offset);
        var map = ReadNullString(data, ref offset);
        _ = ReadNullString(data, ref offset);
        _ = ReadNullString(data, ref offset);

        if (offset + 8 > data.Length) throw new InvalidDataException("Incomplete A2S_INFO response");

        offset += 2;
        var players = data[offset++];
        var maxPlayers = data[offset++];
        offset += 3;
        var visibility = data[offset++];
        offset++;
        var version = offset < data.Length ? ReadNullString(data, ref offset) : string.Empty;
        var gamePort = 0;

        if (offset < data.Length)
        {
            var edf = data[offset++];
            if ((edf & 0x80) != 0 && offset + 2 <= data.Length) { gamePort = BitConverter.ToUInt16(data, offset); offset += 2; }
            if ((edf & 0x10) != 0 && offset + 8 <= data.Length) { offset += 8; }
            if ((edf & 0x40) != 0 && offset < data.Length) { _ = ReadNullString(data, ref offset); if (offset + 2 <= data.Length) offset += 2; }
            if ((edf & 0x20) != 0 && offset < data.Length) { _ = ReadNullString(data, ref offset); }
            if ((edf & 0x01) != 0 && offset + 8 <= data.Length) { offset += 8; }
        }

        return new ServerItem
        {
            Name = string.IsNullOrWhiteSpace(name) ? "Unnamed server" : name,
            GamePort = gamePort,
            Map = map,
            Players = players,
            MaxPlayers = maxPlayers,
            RequiresPassword = visibility == 1,
            FirstPersonOnly = IsFirstPersonOnlyServer($"{name} {map}"),
            IsPvp = ContainsServerTag($"{name} {map}", "pvp"),
            IsPve = ContainsServerTag($"{name} {map}", "pve"),
            Version = version
        };
    }

    private static string ReadNullString(byte[] data, ref int offset)
    {
        var start = offset;
        while (offset < data.Length && data[offset] != 0) offset++;
        var value = Encoding.UTF8.GetString(data, start, offset - start);
        if (offset < data.Length) offset++;
        return value;
    }

    private static byte[] BuildMasterServerRequest(string seed, string filter)
    {
        var payload = new List<byte> { 0x31, 0xFF };
        payload.AddRange(Encoding.ASCII.GetBytes(seed));
        payload.Add(0);
        payload.AddRange(Encoding.ASCII.GetBytes(filter));
        payload.Add(0);
        return payload.ToArray();
    }

    private static string GetJsonString(JsonElement element, string prop, string fallback = "") =>
        element.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? fallback : fallback;

    private static string? GetJsonIdString(JsonElement element, string prop)
    {
        if (!element.TryGetProperty(prop, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number when v.TryGetInt64(out var n) => n.ToString(),
            _ => null
        };
    }

    private static int GetJsonInt(JsonElement element, string prop, int fallback = 0)
    {
        if (!element.TryGetProperty(prop, out var v)) return fallback;
        return v.ValueKind switch
        {
            JsonValueKind.Number when v.TryGetInt32(out var n) => n,
            JsonValueKind.String when int.TryParse(v.GetString(), out var n) => n,
            _ => fallback
        };
    }

    private static bool GetJsonBool(JsonElement element, string prop, bool fallback = false)
    {
        if (!element.TryGetProperty(prop, out var v)) return fallback;
        return v.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String when bool.TryParse(v.GetString(), out var parsed) => parsed,
            _ => fallback
        };
    }

    private static bool IsFirstPersonOnlyServer(string value) =>
        ContainsServerTag(value, "1pp")
        || value.Contains("first person", StringComparison.OrdinalIgnoreCase)
        || value.Contains("1st person", StringComparison.OrdinalIgnoreCase);

    private static bool ContainsServerTag(string value, string tag) =>
        !string.IsNullOrWhiteSpace(value) && value.Contains(tag, StringComparison.OrdinalIgnoreCase);
}
