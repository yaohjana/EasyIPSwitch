# Easy IP Switch

簡單的繁體中文 Windows IPv4 切換工具，以 C# / .NET 8 Windows Forms 製作。

Developed by **Dennis.Z @2026 v1.0** · **AGPL-3.0-only**

## 下載

到 [Releases](https://github.com/yaohjana/EasyIPSwitch/releases/latest) 下載 `EasyIPSwitch-win-x64.zip`，解壓縮完整資料夾後執行 `EasyIPSwitch.exe`。支援 Windows 10 / 11 x64，不需另裝 .NET；啟動時需允許管理員權限。

![介面預覽（示範資料）](preview.png)

## 已打包版本

- `artifacts/standalone/EasyIPSwitch.exe`：Windows x64 免安裝 .NET 版本，請保留同資料夾內的 DLL。
- `artifacts/EasyIPSwitch-win-x64.zip`：完整可攜資料夾的壓縮檔，解壓縮後執行。
- `artifacts/app/EasyIPSwitch.exe`：較小的版本，需要 .NET 8 Desktop Runtime。

已完成 25 項自動測試、實機唯讀網卡偵測及主畫面／設定視窗預覽檢查。尚未完成實際 DHCP／固定 IP 切換與失敗還原的端對端驗證，請先在可中斷連線的測試環境使用。

## 使用方式

1. 開啟 `EasyIPSwitch.exe`，允許 Windows 的系統管理員權限提示。
2. 程式自動選擇可對外連線的實體乙太網路或 Wi-Fi。若有多張網卡，可從上方選單選擇。
3. 選擇「自動取得 IP（DHCP）」或已保存的設定，再按「套用選取設定」。
4. 用「＋ 新增」填寫名稱、IPv4、子網路遮罩、預設閘道及 DNS，也可直接「保存目前設定」。

首次成功偵測到可對外連線且可保存的設定，會自動加入「首次連線設定」。原本由 DHCP 分配的位址保存後是**固定 IP 快照**，套用前請確認位址仍可使用；回到 DHCP 請選擇內建的 DHCP 選項。DHCP 選項不可修改或刪除，並同時恢復自動 DNS。

## 偵測與保護

- 僅處理 Windows 回報為實體且已連線的 Ethernet / Wi-Fi，排除虛擬介面、VPN、隧道及沒有預設路由的無關網卡。
- 對每張候選網卡綁定本地 IPv4，測試連線至 `1.1.1.1:443` 與 `8.8.8.8:443`，優先選擇測試成功的網卡，再依預設路由與介面 metric 排序。這是基本 TCP 可達性檢查，不代表 DNS、網頁或登入入口一定正常；企業防火牆也可能阻擋測試。
- 曾辨識為對外連線的網卡即使失去預設閘道，仍會保留於選單，方便切回 DHCP。未曾辨識且無預設閘道的網卡，需要先在 Windows 完成初始連線。
- 僅變更選取網卡的 IPv4 與 IPv4 DNS，不變更 IPv6、其他網卡或自訂路由。多組 IPv4／閘道的進階配置不允許套用。
- 每次切換前重新確認網卡識別碼，並將原設定寫入 `%LOCALAPPDATA%\EasyIPSwitch\last-network-backup.json`；若 Windows 指令失敗，嘗試還原。備份只有最近一次，不會自動永久保存歷史紀錄。
- 沒有網際網路不會觸發自動還原，因為手動設定可能是尚未接上的另一個網路。可以直接選擇 DHCP 恢復自動取得。
- 切換期間會短暫斷線；DHCP 取得租約可能需要數秒，請稍後重新偵測。
- 設定保存在執行帳戶的 `%LOCALAPPDATA%\EasyIPSwitch\profiles.json`。設定檔損壞時會顯示錯誤並停止操作，不會直接覆寫原檔。

## 建置與驗證

需要 Windows 10 / 11 及 .NET 8 SDK。

```powershell
dotnet build -c Release
dotnet exec bin/Release/net8.0-windows/EasyIPSwitch.dll --self-test
dotnet publish -c Release --no-self-contained -o artifacts/app
```

`artifacts/app` 是可發佈的完整資料夾，目標電腦需要 .NET 8 Desktop Runtime。自動測試涵蓋 IPv4、遮罩、閘道、DNS 與設定保存，完全不會改動網路。實際 DHCP／靜態切換需在可中斷連線的 Windows 測試網卡上驗證。

如需免安裝 .NET 的版本，可在可下載 NuGet 套件的環境執行：

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts/standalone
```

## 授權與原始碼

Copyright (C) 2026 Dennis.Z

本專案採用 **GNU Affero General Public License version 3 only（AGPL-3.0-only）**，完整條款見 [LICENSE](LICENSE)。允許使用、修改及商業使用；散布本程式或衍生版本時，須遵守授權、保留相關聲明並提供對應原始碼。若修改後的版本支援使用者透過網路遠端互動，亦須依第 13 條向這些使用者提供取得對應原始碼的機會。

本程式不提供任何擔保，包括適售性或特定用途適用性的默示擔保，詳細內容以 LICENSE 為準。

- 原始碼：https://github.com/yaohjana/EasyIPSwitch
- v1.0.0 對應原始碼：https://github.com/yaohjana/EasyIPSwitch/tree/v1.0.0
- 問題回報：https://github.com/yaohjana/EasyIPSwitch/issues

免安裝版本隨附的 Microsoft .NET 執行階段與第三方元件保留各自的授權，相關聲明見 [ThirdParty](ThirdParty)。AGPL 授權聲明適用於本專案自有程式碼與圖示，不取代這些元件的授權。
