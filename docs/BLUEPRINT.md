# OmniAI Hub — BLUEPRINT
Sections last checked against real code: 2026-11-23 (files read in full unless noted).

## Index
1 Overview · 2 Storage & packaging rules · 3 Startup & errors · 4 Tabs/WebView · 5 Sync engine · 6 Settings & About · 7 Tray · 8 Packaging · 9 Traps & past mistakes

## 1 Overview
WPF app, net10.0-windows10.0.19041.0, WinExe. Packages: Microsoft.Web.WebView2, Microsoft.ML.OnnxRuntime. Namespace OmniAIHub. Developer: Smartupworld. Pages: https://smartupworld.com/omni-ai-hub and /omni-ai-hub/privacy-policy.

## 2 Storage & packaging rules
- ALL writable data under %LOCALAPPDATA%\OmniAIHub (MainWindow.AppDataDir): settings.json, Profiles\<TabId>\ (one WebView2 user-data folder per tab), crash.log. Under MSIX Windows redirects this per-package automatically.
- Install folder (AppContext.BaseDirectory) is READ-ONLY under MSIX: only read from it (Models\, Config\, Assets\). Never write there.
- Icons/tiles are real files in Assets/ made by Packaging/make-assets.py (needs pillow). Do not generate images at runtime.
- No database. Microsoft.Data.Sqlite was removed 2026-11-23 (unused).

## 3 Startup & errors (App.xaml.cs, MainWindow ctor/Loaded)
OnStartup: hook DispatcherUnhandledException + AppDomain.UnhandledException -> crash.log + friendly box; check WebView2 runtime (GetAvailableBrowserVersionString) and offer download link. MainWindow ctor: create folders, LoadUserSettings (bad JSON -> defaults), icon, tray. Loaded: SyncBrainService, build tabs, load first 3 enabled tabs in parallel.

## 4 Tabs / WebView (MainWindow.xaml.cs)
Settings.Tabs = list of AiTabProfile (Id, Name, Url, LastUrl, Enabled). Defaults in ProviderModels.cs (10 AIs). EnsureTabLoadedAsync creates CoreWebView2Environment with the tab's profile folder, navigates (waits NavigationCompleted up to 5 s). Failures are caught per tab and shown in StatusText. Tab headers are draggable; Split View shows 2 tabs; Sleep hibernates a tab.

## 5 Sync engine (WebViewBridge.cs, SyncBrainService.cs, Config/selectors.json)
Reads last reply or recent 8 messages from the source tab (cap = MaxChars, default 14,000), cleans boilerplate, injects into destination input using DOM nodes (sites block innerHTML), waits ~450 ms, clicks Send. SyncBrainService loads Models\sync-brain-int8.onnx + vocab.txt; if missing or failing it reports a status and the app keeps working. (WebViewBridge internals: reviewed only at overview level — re-read before changing.)

## 6 Settings & About (SettingsWindow.xaml/.cs)
Pages: General & Tray, AI Tabs & Accounts, Sync Engine, About & Data. About shows Developer: Smartupworld, Version (from assembly), Developer Page + Privacy Policy buttons, Open Profiles & Settings Folder.

## 7 Tray (TrayIconManager.cs)
NotifyIcon from Assets\StoreLogo.png. Minimize behaviour is handled in MainWindow via settings (MinimizeToTray default false). Close can hide to tray when HideOnClose is on.

## 8 Packaging (Packaging/)
AppxManifest.xml template ({{IDENTITY_NAME}}, {{PUBLISHER}}, {{VERSION}}, {{PUBLISHER_DISPLAY_NAME}}); capabilities: internetClient + runFullTrust only; MinVersion 10.0.17763.0; x64. build-msix.ps1: publish self-contained win-x64 -> fill manifest -> makeappx -> (test mode) self-signed cert + install; -Store gives unsigned .msix for Partner Center. Version in csproj (Version/AssemblyVersion) and the script's -Version must match 4-part, last part 0.

## 9 Traps & past mistakes
- Building on Linux needs `-p:EnableWindowsTargeting=true`; the exe still only runs on Windows.
- In App.xaml.cs, `MainWindow` means Application.MainWindow; use OmniAIHub.MainWindow for the class.
- PowerShell find/replace scripts from other AIs silently skip when text differs; check `git diff` after.
- Publisher in the test cert must equal Publisher in the manifest or install fails.
