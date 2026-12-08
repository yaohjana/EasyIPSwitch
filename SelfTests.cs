// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2026 Dennis.Z

namespace EasyIPSwitch;

internal static class SelfTests
{
    public static void Run()
    {
        var count = 0;
        void Check(bool condition, string message) { if (!condition) throw new Exception(message); count++; }
        IpProfile Valid() => new() { Name = "公司", Address = "192.168.1.20", Mask = "255.255.255.0", Gateway = "192.168.1.1", Dns = ["1.1.1.1", "8.8.8.8"] };
        Check(Ipv4.Validate(Valid()) is null, "Valid static profile rejected");
        Check(Ipv4.Validate(IpProfile.Automatic) is null, "DHCP rejected");
        foreach (var invalid in new[] { "127.0.0.1", "169.254.1.3", "224.0.0.1", "192.168.1.0", "192.168.1.255", "1.2.3", "0xC0.168.1.20", "256.1.1.1" })
        { var p = Valid(); p.Address = invalid; Check(Ipv4.Validate(p) is not null, $"Invalid IP accepted: {invalid}"); }
        foreach (var invalid in new[] { "255.0.255.0", "0.0.0.0", "255.255.255.255", "255.255.255.254" })
        { var p = Valid(); p.Mask = invalid; Check(Ipv4.Validate(p) is not null, $"Invalid mask accepted: {invalid}"); }
        foreach (var invalid in new[] { "192.168.2.1", "192.168.1.20", "192.168.1.0", "192.168.1.255", "" })
        { var p = Valid(); p.Gateway = invalid; Check(Ipv4.Validate(p) is not null, "Invalid gateway accepted"); }
        var missingDns = Valid(); missingDns.Dns = []; Check(Ipv4.Validate(missingDns) is not null, "Missing DNS accepted");
        Check(Ipv4.Mask(24) == "255.255.255.0" && Ipv4.Mask(0) == "0.0.0.0" && Ipv4.Mask(32) == "255.255.255.255", "Mask conversion failed");
        var directory = Path.Combine(Path.GetTempPath(), "EasyIPSwitch-test-" + Guid.NewGuid());
        try
        {
            var store = new SettingsStore(directory);
            Check(store.Load().Profiles.Count == 0, "Initial settings failed");
            var settings = new Settings { InitialCaptureDone = true, Profiles = [Valid()], KnownAdapters = ["test-adapter"] };
            store.Save(settings);
            var loaded = store.Load();
            Check(loaded.InitialCaptureDone && loaded.Profiles.Single().Name == "公司" && loaded.KnownAdapters.Single() == "test-adapter", "Round trip failed");
            settings.Profiles[0].Name = "家裡"; store.Save(settings);
            Check(store.Load().Profiles.Single().Name == "家裡", "Replace failed");
            File.WriteAllText(Path.Combine(directory, "profiles.json"), "broken-json");
            var threw = false; try { store.Load(); } catch (System.Text.Json.JsonException) { threw = true; }
            Check(threw, "Corrupt settings silently discarded");
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        Console.WriteLine($"PASS: {count} checks (no network configuration changes).");
    }
}
