// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2026 Dennis.Z

using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace EasyIPSwitch;

public sealed class IpProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public bool Dhcp { get; set; }
    public string Address { get; set; } = "";
    public string Mask { get; set; } = "255.255.255.0";
    public string Gateway { get; set; } = "";
    public string[] Dns { get; set; } = [];
    public override string ToString() => Name;
    public static IpProfile Automatic => new() { Id = Guid.Empty, Name = "自動取得 IP（DHCP）", Dhcp = true };
}

public sealed class AdapterInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Index { get; set; }
    public bool Dhcp { get; set; }
    public bool AutomaticDns { get; set; }
    public string[] Addresses { get; set; } = [];
    public int[] Prefixes { get; set; } = [];
    public string[] Gateways { get; set; } = [];
    public string[] Dns { get; set; } = [];
    public int Metric { get; set; }
    public bool Reachable { get; set; }
    public IpProfile Snapshot(string name) => new()
    {
        Name = name, Address = Addresses.FirstOrDefault() ?? "",
        Mask = Ipv4.Mask(Prefixes.FirstOrDefault()), Gateway = Gateways.FirstOrDefault() ?? "", Dns = Dns
    };
    public override string ToString() => $"{Name}{(Reachable ? " · 可對外連線" : " · 未確認對外連線")}";
}

public sealed class Settings
{
    public bool InitialCaptureDone { get; set; }
    public List<string> KnownAdapters { get; set; } = [];
    public List<IpProfile> Profiles { get; set; } = [];
}

public sealed class SettingsStore(string? directory = null)
{
    public string DirectoryPath { get; } = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EasyIPSwitch");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public Settings Load()
    {
        var path = Path.Combine(DirectoryPath, "profiles.json");
        if (!File.Exists(path)) return new();
        var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? throw new InvalidDataException("設定檔是空的。");
        if (settings.Profiles is null || settings.KnownAdapters is null || settings.Profiles.Any(p => p is null || p.Dns is null || p.Name is null))
            throw new InvalidDataException("設定檔格式不正確。");
        return settings;
    }
    public void Save(Settings settings) => Write("profiles.json", settings);
    public void Backup(AdapterInfo adapter) => Write("last-network-backup.json", adapter);
    private void Write<T>(string filename, T value)
    {
        Directory.CreateDirectory(DirectoryPath);
        var path = Path.Combine(DirectoryPath, filename);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(value, Json));
        File.Move(temporary, path, true);
    }
}

public static class Ipv4
{
    public static bool TryParse(string text, out uint value)
    {
        value = 0;
        var parts = text.Split('.');
        if (parts.Length != 4) return false;
        foreach (var part in parts)
        {
            if (part.Length == 0 || part.Any(c => c < '0' || c > '9') || !byte.TryParse(part, out var octet)) return false;
            value = (value << 8) | octet;
        }
        return true;
    }
    public static string Mask(int prefix)
    {
        var mask = prefix == 0 ? 0u : uint.MaxValue << (32 - prefix);
        return $"{mask >> 24}.{(mask >> 16) & 255}.{(mask >> 8) & 255}.{mask & 255}";
    }
    private static bool Unicast(uint address) => (address >> 24) is > 0 and < 224 && (address >> 24) != 127 && (address >> 16) != 0xA9FE;
    public static string? Validate(IpProfile p)
    {
        if (string.IsNullOrWhiteSpace(p.Name)) return "請輸入設定名稱。";
        if (p.Dhcp) return null;
        if (!TryParse(p.Address, out var ip) || !Unicast(ip)) return "請輸入有效的 IPv4 位址，例如 192.168.1.100。";
        if (!TryParse(p.Mask, out var mask) || mask == 0 || mask == uint.MaxValue || ((~mask + 1) & ~mask) != 0 || ~mask < 3)
            return "子網路遮罩必須連續，且介於 /1 至 /30，例如 255.255.255.0。";
        if ((ip & ~mask) == 0 || (ip & ~mask) == ~mask) return "IP 不可使用網段位址或廣播位址。";
        if (!TryParse(p.Gateway, out var gateway) || !Unicast(gateway) || (gateway & mask) != (ip & mask) || gateway == ip || (gateway & ~mask) == 0 || (gateway & ~mask) == ~mask)
            return "預設閘道必須是相同網段的有效位址，且不可與 IP 相同。";
        if (p.Dns.Length == 0 || p.Dns.Any(d => !TryParse(d, out var address) || !Unicast(address))) return "請填寫至少一個有效的 IPv4 DNS 伺服器。";
        return null;
    }
}
