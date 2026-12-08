# EasyIPSwitch v1.0.0

繁體中文 Windows IPv4 切換工具，Developed by Dennis.Z @2026 v1.0。

- 一鍵切換 DHCP 與多組固定 IP。
- 自動辨識對外連線的實體乙太網路／Wi-Fi，首次保存可用設定。
- 支援新增、編輯、刪除與保存目前設定。
- 切換前備份，Windows 指令失敗時嘗試還原。
- 內建專屬圖示，採用 AGPL-3.0-only 授權。

## 下載與啟動

下載 `EasyIPSwitch-win-x64.zip`，解壓縮全部檔案後執行 `EasyIPSwitch.exe`。支援 Windows 10 / 11 x64，不需另外安裝 .NET，啟動時請允許管理員權限。

切換 IP 會短暫中斷連線。首次保存的 DHCP 位址是固定 IP 快照，套用前請確認該位址仍可使用。

## 驗證狀態

建置、自動驗證（25 項）、唯讀網卡偵測及介面預覽已完成；實際網路切換與還原尚未做端對端驗證，請先在可中斷連線的環境試用。本機建置時因網路限制，NuGet 弱點資料查詢未完成。

## 授權與對應原始碼

Copyright (C) 2026 Dennis.Z。採用 GNU AGPL version 3 only，詳見隨附 LICENSE；不提供任何擔保。

本版本完整對應原始碼與建置指令：
https://github.com/yaohjana/EasyIPSwitch/tree/v1.0.0

亦可下載本頁的 `EasyIPSwitch-v1.0.0-source.zip`。隨附 .NET 元件適用各自授權，詳見 ThirdParty。
