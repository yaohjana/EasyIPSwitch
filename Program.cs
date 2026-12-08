// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2026 Dennis.Z

namespace EasyIPSwitch;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--self-test")) { SelfTests.Run(); return; }
        if (args.Contains("--diagnose"))
        {
            try
            {
                var adapters = new NetworkService().DiscoverAsync().GetAwaiter().GetResult();
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(adapters, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); Environment.ExitCode = 1; }
            return;
        }
        using var mutex = new Mutex(true, "Local\\EasyIPSwitch", out var first);
        if (!first) { MessageBox.Show("IP 切換程式已在執行中。"); return; }
        ApplicationConfiguration.Initialize();
        Application.SetDefaultFont(new Font("Microsoft JhengHei UI", 10F));
        if (args.Length == 2 && args[0] == "--render-preview")
        {
            using var preview = new MainForm(true);
            preview.Show();
            Application.DoEvents();
            using var bitmap = new Bitmap(preview.Width, preview.Height);
            preview.DrawToBitmap(bitmap, new Rectangle(0, 0, preview.Width, preview.Height));
            bitmap.Save(args[1]);
            using var dialog = new ProfileDialog(new IpProfile { Name = "公司辦公室", Address = "192.168.1.100", Gateway = "192.168.1.1", Dns = ["1.1.1.1"] });
            dialog.Show();
            Application.DoEvents();
            using var dialogBitmap = new Bitmap(dialog.Width, dialog.Height);
            dialog.DrawToBitmap(dialogBitmap, new Rectangle(0, 0, dialog.Width, dialog.Height));
            dialogBitmap.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1]))!, "profile-preview.png"));
            return;
        }
        Application.Run(new MainForm());
    }
}
