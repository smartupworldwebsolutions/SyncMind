# SyncMind — STATUS (updated 2026-11-24, after Stage 2)

## RENAMED 2026-11-24: OmniAI Hub -> SyncMind (this repo = smartupworldwebsolutions/syncmind; old repo `omniaihub` is the pre-rename copy, same history)
Store reservation: name SyncMind, Package/Identity/Name Smartupworld.SyncMind, Publisher CN=A10ED12C-0499-4FBE-8193-87C74DAFC0BB, PublisherDisplayName Smartupworld, Store ID 9N071G9JK9R2, PFN Smartupworld.SyncMind_d7c0160x3szs0. Namespace/exe/csproj/installer are all SyncMind now; data folder moves from %LOCALAPPDATA%\OmniAIHub to \SyncMind on first start (MigrateAppData). Website pages planned: smartupworld.com/syncmind and /syncmind-privacy-policy/. Older notes below still say OmniAI Hub / omniaihub (renamed by search-and-replace). Build of the renamed app NOT yet checked.

- 2026-11-24 Layout pass: ONE top bar (☰ + scrollable AI tabs with ‹ › arrows + ＋ icon on the left; Sync strip + Reload/Sleep/Split/Synthesize/Settings on the right), 💬 New chat button removed, Last Sync Log moved into ☰ menu, bottom Developer bar (status text + 'Developer: Smartupworld' link), Broadcast bar hidden by default (one-time migration SettingsVersion=2), window icon now an embedded resource (Icon="Assets/app.ico") for the taskbar; WFO0003 suppressed on purpose. MinWidth 1260. Builds 0/0; NOT seen on Windows.

- 2026-11-24 Layout pass 2: native title bar coloured to the app theme (DWM, WindowTheme.cs; Win11 colours, Win10 dark only); explicit AppUserModelID for unpackaged runs (taskbar icon refresh); ⚙ button removed (Settings via ☰); compact 28 px controls (24 in Compact mode) with matching tab pills/arrows/＋; responsive top bar (labels hide < 1060 px, Sync tools drop to 2nd row when too narrow; MinWidth 760, MinHeight 480); real AI icons on tabs from favicons (cached in Icons\<tabId>.png); Settings > Design page (Default / Compact = icon-only tabs); bottom bar: status | smartupworld.com | Developed By Smartupworld, 16 px. Builds 0/0; NOT seen on Windows.

## START HERE in the next chat (2026-11-24)
Code is v1.0-complete on main (latest commit: developer name fix after 18b6af1). User wants next: (A) Microsoft Store MSIX submission, (B) a normal Windows installer .exe for direct download (separate from the Store MSIX; plan: self-contained win-x64 publish + Inno Setup installer, unsigned or signed later; installer must not write to the install folder at run time).
Open items: user has NOT yet run commit 838e929+ (Stage 2: fast start, Synthesize) on his PC; About still shows phone/address (asked user keep/remove, no answer); privacy policy must say text sent to AI sites goes to those providers (do not claim "no data leaves the PC"); page copy for smartupworld.com/syncmind and /privacy-policy goes to Gemini with a fact sheet; Store listing also needs screenshots, short description, category, age rating, reviewer note for runFullTrust.

## 2026-11-24 (late) Packaging automation added — NOT yet run
- Added Packaging/installer.iss + build-installer.ps1 (Inno Setup, per-user by default, output dist/installer/SyncMind-Setup-1.0.0.exe), `-NoInstall` switch in build-msix.ps1, and .github/workflows/build-windows.yml (manual "Run workflow": build check, installer .exe, signed test MSIX, WACK via appcert.exe, unsigned Store MSIX; all uploaded as artifacts).
- Claude cannot run Windows tools; the GitHub Windows runner does it. NEXT: run the workflow, download artifacts, read wack-report.xml, fix failures. appcert on a hosted runner may not work headless; if it fails, run WACK on the PC (step 4 below). Installer/MSIX never test-installed on real Windows yet.
- Installer is unsigned: Windows SmartScreen will warn on direct download until a code-signing certificate is bought.

- RESULT of run 45241479615 (all green): installer 72 MB + Store MSIX 94 MB built. WACK (Server 2025, appcert 10.0.26100): no required failures. Only issues: DPIAwareness WARNING (fixed by app.manifest PerMonitorV2; re-run 45242853683 = WACK OVERALL PASS, only the optional Blocked-executables item remains) and OPTIONAL "Blocked executables" FAIL (only Process.Start/ShellExecute references in .NET DLLs + our link opening; optional, ignore). Still to do: user test-install of installer on his PC; Partner Center identity values then re-run workflow with them.

- 2026-11-24 Store/website/privacy copy saved in docs/STORE_LISTING.md (Gemini draft, Claude-checked and fixed). v1.1 idea (from Gemini): Sync mode "Last code block / artifact" so Markdown/code syncs without chat chrome ("Export", "Gemini said"). Still open: About phone/address keep-or-remove; pages not yet published on smartupworld.com.

- 2026-11-24 Sync Claude->Gemini fix (WebViewBridge.cs): cause = Gemini's Quill editor ignored DOM-replace injection so Send stayed disabled and the Enter fallback is ignored by Gemini. Now: Gemini-only injection via execCommand('insertText') then synthetic paste fallback (status INJECT_EMPTY_... if it still fails); send waits up to ~3 s for an enabled Send button before Enter fallback; reply extraction for Gemini/Claude strips buttons/icons/hidden labels ('Gemini said', Export, Copy) and has a Claude fallback. Claude/ChatGPT injection unchanged. NOT tested on Windows yet. Gemini 'file card' content is only what is in the DOM text (v1.1 idea: code-block/artifact sync mode).

- 2026-11-24 (later) DONE, build-checked only: About window = Developer/Website/Email/Privacy/data folder (phone+address removed from About and AppLinks, decision: Store needs only email+website); DevBar height 28 and maximize overhang now per-monitor DPI (GetSystemMetricsForDpi + DpiChanged) to fix top/bottom bars touching edges; new Sync mode "Code / file" (WebViewBridge.ExtractLastBlockAsync: artifact/canvas panels then last <pre>/code-block, raw text); status bar warns when reply has images/files ("text only"); STORE_LISTING.md says Sync is text only. Selectors for artifact/canvas panels are GUESSES: test on real Claude/Gemini pages. File/image/zip transfer = v1.2 idea, not built.

- 2026-11-24 Releases: pushing a tag like v1.0.0 (`git tag v1.0.0 && git push origin v1.0.0`) now makes the workflow build everything and publish a GitHub Release with the installer .exe, Store .msix and WACK report. Manual "Run workflow" still works (artifacts only). Not yet tested end-to-end.

- 2026-11-24 (later 2) Added: links that open a new window now go to the user's default browser (same-site links stay in the tab; Google/Microsoft/Apple/Auth0/Okta/GitHub sign-in popups stay in-app) via NewWindowRequested in InstallShortcutBridgeAsync; status bar (DevBarBorder) now has panel background, top line, padding, 12 px lighter text; new Sync mode "Page / selection" (WebViewBridge.ExtractPageAsync) so any website tab (e.g. Google) can feed an AI. User installed v1.0.0 installer on pain and it works. Next: Partner Center name + identity values -> Store MSIX; publish website pages (needs user yes); screenshots.

## What exists
Installed Windows desktop app (WPF, .NET 10, WebView2, ONNX). Repo: smartupworldwebsolutions/syncmind (private, main). See BLUEPRINT.md.

## Done
- Multi-AI tabs, isolated profile per tab, Split View, Sleep tab, drag-reorder tabs, Sync (Last Reply / Recent 8), tray, Settings window.
- 2026-11-23 Store-readiness pass: real icon/tile PNGs + app.ico committed in Assets/ (no runtime generation); Microsoft.Data.Sqlite removed (was unused; fixed NU1903); version 1.0.0; crash handler (crash.log in app data folder); WebView2-missing message; accessibility names on toolbar/settings/tabs; About page shows Developer, Version, Developer Page and Privacy Policy buttons; Packaging/ folder with AppxManifest.xml template and build-msix.ps1.
- Verified: `dotnet build -c Release` 0 errors 0 warnings; `dotnet publish -r win-x64 --self-contained` gives a complete layout (Linux cross-build with -p:EnableWindowsTargeting=true). NOT run on real Windows by Claude: app launch, MSIX install, WACK.

- 2026-11-23 UI Phase A: shared dark theme (no washed-out hover), pill tabs with colour dot/account badge/x (hides tab), two-section bottom bar (Broadcast with tick pills vs Sync) with plain labels, tooltips and live hints, smart From/To lists ((Current), no self-sync), Account name/email per tab with name-or-email display setting. Builds 0 errors 0 warnings. NOT yet seen running on Windows (XAML styles are only compile-checked).

- 2026-11-23 UI Part 1: Sync back in the top bar, slim one-row Broadcast bar (hide with ▾ / Ctrl+B / Settings), ☰ menu + icon-only ⚙, About and Documentation windows, shortcuts (Ctrl+B/T/Shift+S/1..9/Tab, also while a web page has focus). Builds 0 errors 0 warnings; not yet seen running on Windows.
- 2026-11-23 Part 2: editable selectors per tab (+ Reset, custom reply selector really used by Sync), tab name/URL/dot colour editing, Clear session, DevTools (Settings + tab right-click menu), Export/Import JSON, Prompt Library ({{last_reply}}), Sync & Broadcast History (500, search, copy, re-send). Builds 0/0; NOT yet run on Windows.
- 2026-11-24 Prompt 2 Stage 1: close-tab confirmation (own dark ConfirmWindow; setting to skip for never-opened tabs), Reopen Closed Tab Ctrl+Shift+T (stack of 10 in settings, ☰ + tab menu), Clear Cache keep-login (DiskCache+CacheStorage; Settings button + tab menu), prompts cached in memory (write-through), Sync wrapper dropdown (Raw/Fact-Check/Improve/Summarize + Prompt Library category "Wrapper"), per-tab zoom 80-150 and custom CSS (applied on NavigationCompleted + after Settings save), global hotkey (default Alt+Shift+Space, presets in Settings > General, RegisterHotKey), Export Chat (.md) (☰ + tab menu; only recent ~10 turns). Top bar MinWidth raised to 1180. Builds 0/0; NOT run on Windows.
- 2026-11-24 Stage 1 tested on Windows by user: works (incl. Ctrl+Shift+T).
- 2026-11-24 Stage 2: fast start (only visible tab loads; others preload one by one 600 ms apart, setting PreloadTabsInBackground; on-demand load on click/Sync/Broadcast; shared load task per tab fixes "loaded but page not ready" race), Sync "All" now includes not-yet-opened tabs, ⚖ Synthesize Replies (top bar + ☰; pick 2+ sources + Judge, editable instruction, one user-triggered send, logged as History mode Synthesize, History filter added). MinWidth 1220. Builds 0/0; NOT run on Windows yet.
- 2026-11-24 Docs window: new "Global AI Directive Setup" section (read-only directive box + Copy button, paste paths for ChatGPT/Claude/Gemini/others). Nothing is auto-sent. Builds 0/0.
- Dropped from v1.0 (Store-safety / fragility): multi-round AI Debate automation, MutationObserver reply-ready dot.

## Next (in order)
0. User: git pull, dotnet run; test start-up speed, two accounts of the same AI still separate, ⚖ Synthesize. Then MSIX packaging (steps below).
1. On the PC: git pull, `dotnet run`, quick click-test (tabs, Sync, Settings > About).
2. Website: /syncmind/ is LIVE (theme template page-syncmind.php). /syncmind-privacy-policy/ is a DRAFT (WP page 50821): Mahmud must say "publish" BEFORE the Store submission, since Partner Center needs the URL to open. Set $sm_store in the theme once the Store listing is live.
3. Reserve app name in Partner Center; copy Identity Name, Publisher, PublisherDisplayName.
4. `.\Packaging\build-msix.ps1` (test) then run WACK; fix anything it reports.
5. `.\Packaging\build-msix.ps1 -Store -IdentityName ... -Publisher ... -PublisherDisplayName ...` and upload the .msix.

## Open risks / bugs
- Selectors for AI sites (Config/selectors.json) break when sites change; no self-test yet.
- Store review / AI-site terms for automating their pages not checked.
- Package is ~219 MB (self-contained); x64 only.
- Close (X) can hide to tray (setting HideOnClose); confirm default is acceptable for Store reviewers.

- Title bar pass: top bar now acts as the title bar with full-height Minimize/Maximize/Close (BLUEPRINT 16). Built 0/0; NOT yet seen on Windows (check maximize edges, drag, double-click, narrow window).

- Add-AI picker + Settings/Design rework (BLUEPRINT 17): ＋ opens a picker with ~60 AIs; Settings AI Tabs page scrolls; themes/accent/text size/dot colours in Design. Built 0/0; NOT yet seen on Windows (check every theme, Large text size, the ＋ picker, Settings scrolling).

- Dependencies check: package is self-contained (.NET inside). WebView2 Runtime = preinstalled on Win11 / most Win10; app shows a download prompt if missing. VC++ runtime (needed by onnxruntime.dll) is now copied app-local by build-installer.ps1 and build-msix.ps1 (from the build PC System32). Sync brain fails soft if it ever cannot load.
