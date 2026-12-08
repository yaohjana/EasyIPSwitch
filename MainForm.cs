// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2026 Dennis.Z

namespace EasyIPSwitch;

public sealed class MainForm : Form
{
    private readonly SettingsStore store = new();
    private readonly NetworkService network = new();
    private Settings settings = new();
    private readonly ComboBox adapters = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ListBox profiles = new() { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, ItemHeight = 32 };
    private readonly Label current = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly Label details = new() { AutoSize = true, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(65, 75, 90) };
    private readonly Label status = new() { AutoSize = true, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(35, 85, 145) };
    private readonly Button apply = Button("套用選取設定");
    private readonly Button refresh = Button("重新偵測");
    private readonly Button add = Button("＋ 新增");
    private readonly Button edit = Button("編輯");
    private readonly Button delete = Button("刪除");
    private readonly Button capture = Button("保存目前設定");
    private bool busy;
    private bool ready;

    public MainForm(bool preview = false)
    {
        Text = "Easy IP Switch · 輕鬆切換網路";
        using (var stream = typeof(MainForm).Assembly.GetManifestResourceStream("EasyIPSwitch.Assets.App.ico")!)
        using (var appIcon = new Icon(stream)) Icon = (Icon)appIcon.Clone();
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(740, 770);
        MinimumSize = new Size(740, 790);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(247, 249, 252);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(26), ColumnCount = 1, RowCount = 11 };
        layout.RowStyles.Add(new(SizeType.Absolute, 48));
        layout.RowStyles.Add(new(SizeType.Absolute, 25));
        layout.RowStyles.Add(new(SizeType.Absolute, 45));
        layout.RowStyles.Add(new(SizeType.Absolute, 70));
        layout.RowStyles.Add(new(SizeType.Absolute, 28));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.Absolute, 48));
        layout.RowStyles.Add(new(SizeType.Absolute, 82));
        layout.RowStyles.Add(new(SizeType.Absolute, 52));
        layout.RowStyles.Add(new(SizeType.Absolute, 65));
        layout.RowStyles.Add(new(SizeType.Absolute, 26));
        layout.Controls.Add(new Label { Text = "輕鬆切換 IP", AutoSize = true, Font = new Font(Font.FontFamily, 21, FontStyle.Bold) }, 0, 0);
        layout.Controls.Add(new Label { Text = "對外連線網卡", AutoSize = true }, 0, 1);
        var adapterRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        adapterRow.ColumnStyles.Add(new(SizeType.Percent, 100));
        adapterRow.ColumnStyles.Add(new(SizeType.Absolute, 125));
        adapterRow.Controls.Add(adapters, 0, 0); adapterRow.Controls.Add(refresh, 1, 0);
        layout.Controls.Add(adapterRow, 0, 2);
        layout.Controls.Add(current, 0, 3);
        layout.Controls.Add(new Label { Text = "選擇要使用的設定", AutoSize = true }, 0, 4);
        layout.Controls.Add(profiles, 0, 5);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        buttons.Controls.AddRange([add, edit, delete, capture]);
        layout.Controls.Add(buttons, 0, 6);
        layout.Controls.Add(details, 0, 7);
        apply.BackColor = Color.FromArgb(28, 99, 210); apply.ForeColor = Color.White;
        apply.FlatStyle = FlatStyle.Flat; apply.Dock = DockStyle.Fill;
        layout.Controls.Add(apply, 0, 8);
        layout.Controls.Add(status, 0, 9);
        layout.Controls.Add(new Label
        {
            Text = "Developed by Dennis.Z @2026 v1.0",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(105, 118, 138),
            Font = new Font("Segoe UI", 9F),
            AutoSize = true
        }, 0, 10);
        Controls.Add(layout);
        adapters.SelectedIndexChanged += (_, _) => ShowCurrent();
        profiles.SelectedIndexChanged += (_, _) => ShowProfile();
        refresh.Click += async (_, _) => await RefreshAsync();
        add.Click += (_, _) => EditProfile(false);
        edit.Click += (_, _) => EditProfile(true);
        delete.Click += (_, _) => DeleteProfile();
        capture.Click += (_, _) => CaptureCurrent();
        apply.Click += async (_, _) => await ApplyAsync();
        FormClosing += (_, e) => { if (busy) { e.Cancel = true; status.Text = "正在處理網路設定，請稍候完成再關閉。"; } };
        if (!preview) Shown += async (_, _) =>
        {
            try { settings = store.Load(); ready = true; RebindProfiles(); await RefreshAsync(); }
            catch (Exception ex) { Error($"無法讀取設定檔，為保留原始內容，本次不會覆寫。\n{ex.Message}\n設定位置：{store.DirectoryPath}"); SetBusy(false); }
        };
        if (preview)
        {
            Text += "（示範預覽）";
            ready = true;
            var sample = new AdapterInfo { Name = "乙太網路", Addresses = ["192.168.1.100"], Prefixes = [24], Gateways = ["192.168.1.1"], Dns = ["1.1.1.1", "8.8.8.8"], Reachable = true, Dhcp = true };
            settings.Profiles.Add(sample.Snapshot("首次連線設定（原為 DHCP）"));
            settings.Profiles.Add(sample.Snapshot("公司辦公室"));
            adapters.DataSource = new List<AdapterInfo> { sample };
            RebindProfiles();
            status.Text = "選擇設定後按「套用選取設定」即可切換。切換時連線會短暫中斷。";
        }
        SetBusy(false);
    }

    private static Button Button(string text) => new() { Text = text, AutoSize = true, Height = 36, MinimumSize = new Size(86, 36), Margin = new Padding(0, 4, 8, 4), Cursor = Cursors.Hand };
    private AdapterInfo? SelectedAdapter => adapters.SelectedItem as AdapterInfo;
    private IpProfile? SelectedProfile => profiles.SelectedItem as IpProfile;
    private void Error(string message) => MessageBox.Show(this, message, "無法完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    private void SetBusy(bool value)
    {
        busy = value;
        adapters.Enabled = profiles.Enabled = refresh.Enabled = add.Enabled = ready && !busy;
        capture.Enabled = ready && !busy && SelectedAdapter?.Addresses.Length == 1;
        edit.Enabled = delete.Enabled = ready && !busy && SelectedProfile is { Dhcp: false };
        apply.Enabled = ready && !busy && SelectedAdapter is not null && SelectedProfile is not null;
        UseWaitCursor = busy;
    }
    private void ShowCurrent()
    {
        var a = SelectedAdapter;
        current.Text = a is null ? "未找到可用的對外網卡。請連接 Wi-Fi 或網路線後重新偵測。" :
            $"目前：{(a.Dhcp ? "DHCP 自動取得" : "固定 IP")}　IP：{string.Join(", ", a.Addresses)}\n閘道：{string.Join(", ", a.Gateways)}\nDNS：{string.Join(", ", a.Dns)}";
        SetBusy(busy);
    }
    private void ShowProfile()
    {
        var p = SelectedProfile;
        details.Text = p is null ? "" : p.Dhcp ? "由路由器自動分配 IP 與 DNS。\n適合家用網路、飯店與多數 Wi-Fi。" :
            $"IP：{p.Address}　遮罩：{p.Mask}\n閘道：{p.Gateway}　DNS：{string.Join(", ", p.Dns)}\n固定 IP 請使用網管核配的位址，避免與其他裝置重複。";
        SetBusy(busy);
    }
    private void RebindProfiles(Guid? select = null)
    {
        profiles.DataSource = new[] { IpProfile.Automatic }.Concat(settings.Profiles).ToList();
        if (select is not null)
            profiles.SelectedItem = ((List<IpProfile>)profiles.DataSource).FirstOrDefault(p => p.Id == select) ?? profiles.Items[0];
    }
    private async Task RefreshAsync(string? completion = null)
    {
        SetBusy(true); status.Text = "正在偵測對外網路…";
        try
        {
            var selectedId = SelectedAdapter?.Id;
            var all = await network.DiscoverAsync();
            var available = all.Where(a => a.Gateways.Length > 0 || settings.KnownAdapters.Contains(a.Id)).ToList();
            adapters.DataSource = available;
            adapters.SelectedItem = available.FirstOrDefault(a => a.Id == selectedId) ?? available.FirstOrDefault();
            var online = available.FirstOrDefault(a => a.Reachable && a.Addresses.Length == 1 && a.Gateways.Length == 1);
            foreach (var a in available.Where(a => a.Gateways.Length > 0))
                if (!settings.KnownAdapters.Contains(a.Id)) settings.KnownAdapters.Add(a.Id);
            if (!settings.InitialCaptureDone && online is not null)
            {
                var snapshot = online.Snapshot(online.Dhcp ? "首次連線設定（原為 DHCP）" : "首次連線設定");
                if (Ipv4.Validate(snapshot) is null)
                {
                    settings.Profiles.Add(snapshot);
                    settings.InitialCaptureDone = true;
                    store.Save(settings);
                    RebindProfiles();
                    completion = "已保存首次連線設定；原為 DHCP 的位址套用後會成為固定 IP。";
                }
            }
            store.Save(settings);
            status.Text = completion ?? (available.Count == 0 ? "請先連上網路，再按「重新偵測」。" :
                online is null ? "已找到網卡，但未確認網際網路連線；仍可手動新增或切回 DHCP。" : "選擇設定後按「套用選取設定」即可切換。切換時連線會短暫中斷。");
            ShowCurrent();
        }
        catch (Exception ex) { status.Text = "偵測失敗，請重新偵測。"; Error(ex.Message); }
        finally { SetBusy(false); }
    }
    private void EditProfile(bool existing)
    {
        var original = existing ? SelectedProfile : null;
        if (existing && (original is null || original.Dhcp)) return;
        using var dialog = new ProfileDialog(original ?? SelectedAdapter?.Snapshot(""));
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var value = dialog.Result!;
        if (settings.Profiles.Any(p => p.Id != original?.Id && string.Equals(p.Name, value.Name, StringComparison.OrdinalIgnoreCase)))
        { Error("已有相同名稱，請換一個容易辨識的名稱。"); return; }
        var previous = settings.Profiles.ToList();
        if (original is not null) { value.Id = original.Id; settings.Profiles[settings.Profiles.IndexOf(original)] = value; }
        else settings.Profiles.Add(value);
        try { store.Save(settings); RebindProfiles(value.Id); }
        catch (Exception ex) { settings.Profiles = previous; Error(ex.Message); }
    }
    private void CaptureCurrent()
    {
        var a = SelectedAdapter;
        if (a is null) return;
        using var dialog = new ProfileDialog(a.Snapshot($"目前設定 {DateTime.Now:MM-dd HHmm}"));
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var p = dialog.Result!;
        if (settings.Profiles.Any(x => string.Equals(x.Name, p.Name, StringComparison.OrdinalIgnoreCase))) { Error("已有相同名稱。"); return; }
        settings.Profiles.Add(p);
        try { store.Save(settings); RebindProfiles(p.Id); }
        catch (Exception ex) { settings.Profiles.Remove(p); Error(ex.Message); }
    }
    private void DeleteProfile()
    {
        var p = SelectedProfile;
        if (p is null || p.Dhcp) return;
        if (MessageBox.Show(this, $"刪除「{p.Name}」？", "刪除設定", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var previous = settings.Profiles.ToList();
        settings.Profiles.Remove(p);
        try { store.Save(settings); RebindProfiles(); }
        catch (Exception ex) { settings.Profiles = previous; Error(ex.Message); }
    }
    private async Task ApplyAsync()
    {
        var a = SelectedAdapter; var p = SelectedProfile;
        if (a is null || p is null) return;
        SetBusy(true); status.Text = $"正在將「{p.Name}」套用至 {a.Name}，請稍候…";
        try
        {
            await network.ApplyAsync(a, p, store);
            await Task.Delay(2000);
            await RefreshAsync("設定指令已完成，正在確認連線…");
            var updated = SelectedAdapter;
            var matches = updated is not null && updated.Id == a.Id && updated.Dhcp == p.Dhcp &&
                (p.Dhcp ? updated.AutomaticDns : updated.Addresses.Contains(p.Address) && updated.Gateways.Contains(p.Gateway) && updated.Dns.SequenceEqual(p.Dns));
            status.Text = matches && updated is { Reachable: true } ? $"已套用「{p.Name}」，可對外連線。" :
                "設定指令已完成，尚未確認新設定與對外連線。請稍候重新偵測，或切回 DHCP。";
        }
        catch (Exception ex) { Error(ex.Message); await RefreshAsync("切換未完成，請檢查目前設定。必要時可選擇 DHCP 重試。"); }
        finally { SetBusy(false); }
    }
}
