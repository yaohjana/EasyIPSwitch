// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2026 Dennis.Z

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace EasyIPSwitch;

public sealed class NetworkService
{
    // Only physical Ethernet/Wi-Fi adapters; VPN, Hyper-V and tunnel adapters are excluded.
    private const string DiscoveryScript = """
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
        [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding
        try {
        $items = @(Get-NetAdapter -Physical | Where-Object { $_.Status -eq 'Up' -and $_.InterfaceType -in @(6,71) } | ForEach-Object {
            $a = $_
            $ipif = Get-NetIPInterface -InterfaceIndex $a.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue
            if ($null -eq $ipif) { return }
            $ips = @(Get-NetIPAddress -InterfaceIndex $a.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.AddressState -eq 'Preferred' } | Sort-Object SkipAsSource)
            $routes = @(Get-NetRoute -InterfaceIndex $a.ifIndex -AddressFamily IPv4 -DestinationPrefix '0.0.0.0/0' -ErrorAction SilentlyContinue | Sort-Object RouteMetric)
            $dns = @((Get-DnsClientServerAddress -InterfaceIndex $a.ifIndex -AddressFamily IPv4).ServerAddresses)
            $reg = Get-ItemProperty -LiteralPath ('HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\' + ([guid]$a.InterfaceGuid).ToString('B')) -ErrorAction SilentlyContinue
            [pscustomobject]@{
                Id = $a.InterfaceGuid.ToString(); Name = $a.Name; Index = [int]$a.ifIndex
                Dhcp = ($ipif.Dhcp -eq 'Enabled'); AutomaticDns = [string]::IsNullOrWhiteSpace($reg.NameServer)
                Addresses = @($ips | ForEach-Object { $_.IPAddress }); Prefixes = @($ips | ForEach-Object { [int]$_.PrefixLength })
                Gateways = @($routes | ForEach-Object { $_.NextHop } | Select-Object -Unique)
                Dns = $dns; Metric = [int]$ipif.InterfaceMetric + $(if ($routes.Count) { [int]$routes[0].RouteMetric } else { 100000 })
            }
        })
        ConvertTo-Json -InputObject $items -Depth 5 -Compress
        } catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }
        """;

    public async Task<List<AdapterInfo>> DiscoverAsync(bool probe = true)
    {
        var json = await RunAsync(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
            ["-NoProfile", "-NonInteractive", "-OutputFormat", "Text", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(DiscoveryScript))]);
        var adapters = JsonSerializer.Deserialize<List<AdapterInfo>>(json.Trim().TrimStart('\uFEFF')) ?? [];
        if (probe) await Task.WhenAll(adapters.Select(async a => a.Reachable = a.Gateways.Length > 0 && await ProbeAsync(a)));
        return adapters.OrderByDescending(a => a.Reachable).ThenBy(a => a.Metric).ToList();
    }

    public static async Task<bool> ProbeAsync(AdapterInfo adapter)
    {
        var address = adapter.Addresses.FirstOrDefault();
        if (!IPAddress.TryParse(address, out var local)) return false;
        var results = await Task.WhenAll(new[] { "1.1.1.1", "8.8.8.8" }.Select(async target =>
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                socket.Bind(new IPEndPoint(local, 0));
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await socket.ConnectAsync(new IPEndPoint(IPAddress.Parse(target), 443), timeout.Token);
                return true;
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException) { return false; }
        }));
        return results.Any(x => x);
    }

    public async Task ApplyAsync(AdapterInfo selected, IpProfile profile, SettingsStore store)
    {
        var validation = Ipv4.Validate(profile);
        if (validation is not null) throw new InvalidOperationException(validation);
        // Re-read identity and state immediately before writing; never trust an old interface index.
        var current = (await DiscoverAsync(false)).SingleOrDefault(a => a.Id == selected.Id)
            ?? throw new InvalidOperationException("網路介面已離線，請重新偵測。");
        if (current.Addresses.Length > 1 || current.Gateways.Length > 1)
            throw new InvalidOperationException("這張網卡具有多組 IP 或閘道，為保留進階設定，請使用 Windows 網路設定調整。");
        if (!current.Dhcp && (current.Addresses.Length != 1 || current.Prefixes.Length != 1))
            throw new InvalidOperationException("目前無法完整備份靜態 IP，請先使用 Windows 網路設定檢查。");
        store.Backup(current);
        try { await ConfigureAsync(current.Index, profile, profile.Dhcp); }
        catch (Exception failure)
        {
            try
            {
                var same = (await DiscoverAsync(false)).SingleOrDefault(a => a.Id == current.Id);
                if (same is null) throw new InvalidOperationException("網卡已離線。");
                var previous = current.Snapshot("還原");
                previous.Dhcp = current.Dhcp;
                await ConfigureAsync(same.Index, previous, current.AutomaticDns);
            }
            catch (Exception restore)
            {
                throw new InvalidOperationException($"套用失敗：{failure.Message}\n還原也失敗：{restore.Message}\n原設定保存在 {store.DirectoryPath}\\last-network-backup.json，請以 Windows 網路設定復原。");
            }
            throw new InvalidOperationException($"套用失敗，已送出原設定還原指令：{failure.Message}");
        }
    }

    private static async Task ConfigureAsync(int index, IpProfile p, bool automaticDns)
    {
        var name = $"name={index}";
        if (p.Dhcp) await Netsh("interface", "ipv4", "set", "address", name, "source=dhcp");
        else await Netsh("interface", "ipv4", "set", "address", name, "source=static", $"address={p.Address}", $"mask={p.Mask}", $"gateway={(p.Gateway.Length == 0 ? "none" : p.Gateway)}", "store=persistent");
        if (automaticDns) await Netsh("interface", "ipv4", "set", "dnsservers", name, "source=dhcp");
        else
        {
            await Netsh("interface", "ipv4", "set", "dnsservers", name, "source=static", $"address={p.Dns.FirstOrDefault() ?? "none"}", "validate=no");
            for (var i = 1; i < p.Dns.Length; i++)
                await Netsh("interface", "ipv4", "add", "dnsservers", name, $"address={p.Dns[i]}", $"index={i + 1}", "validate=no");
        }
    }

    private static Task<string> Netsh(params string[] args) => RunAsync(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "netsh.exe"), args);

    private static async Task<string> RunAsync(string executable, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("無法啟動 Windows 網路工具。");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            await process.WaitForExitAsync();
            throw new TimeoutException("Windows 網路設定逾時。");
        }
        var output = await outputTask;
        var error = await errorTask;
        if (process.ExitCode != 0) throw new InvalidOperationException($"網路工具錯誤 ({process.ExitCode})：{output.Trim()} {error.Trim()}");
        return output;
    }
}
