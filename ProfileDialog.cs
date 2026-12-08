// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2026 Dennis.Z

namespace EasyIPSwitch;

public sealed class ProfileDialog : Form
{
    private readonly TextBox name = new(), address = new(), mask = new(), gateway = new(), dns = new();
    public IpProfile? Result { get; private set; }
    public ProfileDialog(IpProfile? initial)
    {
        Text = "固定 IP 設定";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(540, 410);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 2, RowCount = 7 };
        layout.ColumnStyles.Add(new(SizeType.Absolute, 115));
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        AddRow(layout, 0, "設定名稱", name, initial?.Name ?? "", "例如：公司、家裡、客戶現場");
        AddRow(layout, 1, "IP 位址", address, initial?.Address ?? "", "192.168.1.100");
        AddRow(layout, 2, "子網路遮罩", mask, initial?.Mask ?? "255.255.255.0", "255.255.255.0");
        AddRow(layout, 3, "預設閘道", gateway, initial?.Gateway ?? "", "192.168.1.1");
        AddRow(layout, 4, "DNS 伺服器", dns, string.Join(", ", initial?.Dns ?? []), "可填多個，以逗號或空白分隔");
        var note = new Label { Text = "請使用網管核配的固定 IP。\n保存 DHCP 位址為固定 IP 前，請確認可使用該位址。", AutoSize = true, Dock = DockStyle.Fill, ForeColor = Color.DimGray };
        layout.Controls.Add(note, 0, 5); layout.SetColumnSpan(note, 2);
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        var save = new Button { Text = "儲存", AutoSize = true, Height = 36 };
        var cancel = new Button { Text = "取消", AutoSize = true, Height = 36, DialogResult = DialogResult.Cancel };
        buttons.Controls.AddRange([save, cancel]);
        layout.Controls.Add(buttons, 0, 6); layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
        save.Click += (_, _) =>
        {
            var p = new IpProfile
            {
                Name = name.Text.Trim(), Address = address.Text.Trim(), Mask = mask.Text.Trim(), Gateway = gateway.Text.Trim(),
                Dns = dns.Text.Split([',', '，', ';', '；', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().ToArray()
            };
            var error = Ipv4.Validate(p);
            if (error is not null) { MessageBox.Show(this, error, "請檢查設定", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            Result = p; DialogResult = DialogResult.OK;
        };
    }
    private static void AddRow(TableLayoutPanel layout, int row, string label, TextBox field, string value, string hint)
    {
        layout.RowStyles.Add(new(SizeType.Absolute, 46));
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
        field.Text = value; field.PlaceholderText = hint; field.Dock = DockStyle.Top;
        layout.Controls.Add(field, 1, row);
    }
}
