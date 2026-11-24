# SyncMind — BLUEPRINT
Sections last checked against real code: 2026-11-23 after UI Phase A (files read in full unless noted).

## Index
1 Overview · 10 Theme & UI · 11 Part 2 features · 2 Storage & packaging rules · 3 Startup & errors · 4 Tabs/WebView · 5 Sync engine · 6 Settings & About · 7 Tray · 8 Packaging · 9 Traps & past mistakes

## 1 Overview
WPF app, net10.0-windows10.0.19041.0, WinExe. Packages: Microsoft.Web.WebView2, Microsoft.ML.OnnxRuntime. Namespace SyncMind. Developer: Smartupworld. Pages: https://smartupworld.com/syncmind and /syncmind-privacy-policy/.

## 2 Storage & packaging rules
- ALL writable data under %LOCALAPPDATA%\SyncMind (MainWindow.AppDataDir): settings.json, Profiles\<TabId>\ (one WebView2 user-data folder per tab), crash.log. Under MSIX Windows redirects this per-package automatically.
- Install folder (AppContext.BaseDirectory) is READ-ONLY under MSIX: only read from it (Models\, Config\, Assets\). Never write there.
- Icons/tiles are real files in Assets/ made by Packaging/make-assets.py (needs pillow). Do not generate images at runtime.
- No database. Microsoft.Data.Sqlite was removed 2026-11-23 (unused).

## 3 Startup & errors (App.xaml.cs, MainWindow ctor/Loaded)
OnStartup: hook DispatcherUnhandledException + AppDomain.UnhandledException -> crash.log + friendly box; check WebView2 runtime (GetAvailableBrowserVersionString) and offer download link. MainWindow ctor: create folders, LoadUserSettings (bad JSON -> defaults), icon, tray. Loaded: SyncBrainService, build tabs, load first 3 enabled tabs in parallel.

## 4 Tabs / WebView (MainWindow.xaml.cs)
Settings.Tabs = list of AiTabProfile (Id, Name, ProviderType, Url, LastUrl, Enabled, selectors, AccountName, AccountEmail). Defaults in ProviderModels.cs (10 AIs; DefaultProviders.AccentFor = tab dot colour). RebuildTabsAndDropdowns builds tab headers (BuildTabHeader: colour dot, name, account badge, x button), the From/To lists and the broadcast pills. EnsureTabLoadedAsync creates CoreWebView2Environment with the tab's profile folder, navigates (waits NavigationCompleted up to 5 s); failures are caught per tab. Tab x button and middle-click only HIDE the tab (Enabled=false); re-enable in Settings. Drag-to-reorder starts only after a real drag distance. The dot is bright when the tab is loaded, dim when not (it is NOT a reply detector). Split View shows 2 tabs; Sleep unloads a tab.

## 5 Sync engine (WebViewBridge.cs, SyncBrainService.cs, Config/selectors.json)
Reads last reply or recent 8 messages from the source tab (cap = MaxChars, default 14,000), cleans boilerplate, injects into destination input using DOM nodes (sites block innerHTML), waits ~450 ms, clicks Send. SyncBrainService loads Models\sync-brain-int8.onnx + vocab.txt; if missing or failing it reports a status and the app keeps working. (WebViewBridge internals: reviewed only at overview level — re-read before changing.)

## 6 Settings & About (SettingsWindow.xaml/.cs)
Pages: General & Tray, AI Tabs & Accounts, Sync Engine (configuration only; About & Data removed 2026-11-24). AI Tabs page: list (enable checkbox, name, account name), Account name / Account email boxes for the selected tab, "Show on tabs and lists" (name or email = AppUserSettings.AccountLabelMode), move/duplicate/remove, add custom AI. The dialog works on COPIES of settings and tabs: any new field must be copied in the SettingsWindow constructor AND returned in ResultSettings, or it is lost on Save (this already bit once: BroadcastTabIds/AccountLabelMode are copied there). All app/developer info lives in AboutWindow (☰ > About): version, developer name, website, app page, email (mailto + copy), phone (copy), address, privacy link, data folder path + Open. Values are in AppLinks.cs only.

## 7 Tray (TrayIconManager.cs)
NotifyIcon from Assets\StoreLogo.png. Minimize behaviour is handled in MainWindow via settings (MinimizeToTray default false). Close can hide to tray when HideOnClose is on.

Single instance (added 2026-11-24, NOT yet compiled/tested on Windows): App.OnStartup first calls AcquireSingleInstance(): named Mutex `Local\SyncMind_SingleInstance_Mutex` + AutoReset EventWaitHandle `Local\SyncMind_Activate_Event`. Second launch signals the event and Shutdown(0) BEFORE base.OnStartup (StartupUri is processed there, so no window/tray icon is ever created). First instance runs a background listener thread that calls MainWindow.BringToFront() (public wrapper for RestoreAndFocusPrompt: tray restore + focus) via Dispatcher. `Local\` = one copy per Windows login session (Gemini suggested `Global\`, rejected: it would block a second user on the same PC). Mutex released in OnExit. If the guard throws, the app still starts (logged to crash.log).

## 8 Packaging (Packaging/)
AppxManifest.xml template ({{IDENTITY_NAME}}, {{PUBLISHER}}, {{VERSION}}, {{PUBLISHER_DISPLAY_NAME}}); capabilities: internetClient + runFullTrust only; MinVersion 10.0.17763.0; x64. build-msix.ps1: publish self-contained win-x64 -> fill manifest -> makeappx -> (test mode) self-signed cert + install; -Store gives unsigned .msix for Partner Center. Version in csproj (Version/AssemblyVersion) and the script's -Version must match 4-part, last part 0.

Installer (2026-11-24, checked against files, not yet run): Packaging/installer.iss (Inno Setup 6; AppId fixed GUID, never change it; per-user default, installs {autopf}\SyncMind; params AppVersion/SourceDir/OutDir) + build-installer.ps1 (publish to dist\installer-publish, run ISCC). CI: .github/workflows/build-windows.yml on windows-latest. build-msix.ps1 deletes dist\ at start, so run installer and MSIX in separate steps and upload each before the next. Version must be bumped in csproj, build-msix.ps1 -Version, and build-installer.ps1 -Version.

## 9 Traps & past mistakes
- Building on Linux needs `-p:EnableWindowsTargeting=true`; the exe still only runs on Windows.
- In App.xaml.cs, `MainWindow` means Application.MainWindow; use SyncMind.MainWindow for the class.
- PowerShell find/replace scripts from other AIs silently skip when text differs; check `git diff` after.
- Publisher in the test cert must equal Publisher in the manifest or install fails.

## 10 Theme & UI (Phase A, 2026-11-23)
- Theme.xaml (merged in App.xaml) holds ALL styles: DarkButton/DarkBtn, AccentButton/AccentBtn, NavButton, TabCloseButton, PillToggle, implicit styles for TabItem, ComboBox, ComboBoxItem, ListBoxItem. Rule: text is always #FFFFFF; hover only changes surface+border (normal #1C2033 -> hover #262C47 / border #4F5B93; accent #4338CA -> #4F46E5; pressed #141726 / #3730A3). Do NOT add local button styles in windows (a local style silently overrides the theme).
- Layout (revised after Phase A to give the chat full height): TOP bar, left to right = ☰ menu (MainMenu ContextMenu), StatusText (fills the space), Sync strip docked Right (SourceProviderCombo "Sync from", SwapButton, TargetProviderCombo "to", SyncModeCombo, SyncNowButton), StatusText (trimmed, tooltip = full text), icon-only tools (reload, new chat, sleep, split, sync log, ⚙ Settings). BOTTOM = one slim row `BroadcastBar` (pills in a horizontal ScrollViewer, PromptBox, SendButton, ▾ hide). Live hints are tooltips: SyncNowButton.ToolTip / SendButton.ToolTip (UpdateHints). Results go to StatusText.
- Broadcast bar visibility = AppUserSettings.ShowBroadcastBar (Settings > General checkbox, Ctrl+B, ☰ menu, ▾ button). ▾ hides the bar completely.
- Shortcuts: ShortcutFor(key, mods) is the single table (Ctrl+B, Ctrl+T, Ctrl+Shift+S, Ctrl+1..9, Ctrl+Tab). WPF path: Window_PreviewKeyDown. Web page path: the WPF WebView2 control does NOT expose a keyboard hook, so ShortcutScript (injected into every page with AddScriptToExecuteOnDocumentCreatedAsync) posts "omni:<code>:<shift>" and WebMessageReceived maps it back. Ctrl+Enter is handled only in PromptBox.
- Dialogs: AboutWindow (version, Developer, Developer Page, Privacy Policy, Open Data Folder) and DocsWindow (guide + shortcuts) open from the ☰ menu. URLs live in AppLinks.cs. Settings > About & Data still exists.
- "Copy from" marks the active tab "(Current)". "Paste into" never lists the From tab, plus "All other loaded AIs". Labels come from AppUserSettings.DisplayName(tab) = "Claude (Work)".
- Broadcast loads any ticked tab that is not loaded yet, then sends (before, only already-loaded tabs received it).
- Combo rebuilds are guarded by _updatingCombos/_uiReady so SelectionChanged cannot loop.
- Not built yet: email auto-detect from the page, reply-ready dot (Phase B/C).

## 11 Part 2 features (2026-11-23)
- Selectors: AiTabProfile.InputSelector / SendButtonSelector / LastMessageSelector editable in Settings > AI Tabs (DetailsGrid). DefaultProviders.DefaultFor(type) = built-in values (↺ Reset). Reply selector is only used when DefaultProviders.ReplySelectorIsCustom(tab) is true; then WebViewBridge.ExtractTranscriptAsync(..., replySelector) tries it FIRST and falls back to the built-in per-AI logic. Config/selectors.json is still NOT read by the app (old, unused file).
- AiTabProfile: Name/Url/AccountName/AccountEmail raise PropertyChanged (Settings list updates live); AccentColor optional (#RRGGBB) -> DefaultProviders.DotColorFor. Clone() copies without event handlers.
- Per-tab actions: MainWindow.ClearSessionAsync(id) (CoreWebView2.Profile.ClearBrowsingDataAsync if loaded, else deletes Profiles\<id>) and OpenDevToolsAsync(id); passed into SettingsWindow as delegates; also on each tab's right-click menu (BuildTabMenu).
- Export/Import (Settings): JSON {Version, App, AccountLabelMode, Tabs}. LastUrl stripped; logins never included. Import merges by Id (same Id replaced), only http/https URLs accepted. Save refuses invalid URLs.
- Stores.cs: prompts.json (PromptTemplate, seeded with 3 examples on first run) and sync_history.json (HistoryEntry, newest first, capped at 500), written via temp file + move, all in AppDataDir.
- PromptLibraryWindow: search, category filter, edit/save/delete, {{last_reply}} button; returns ChosenText + BroadcastNow. MainWindow.OpenPromptLibrary fills {{last_reply}} from the 'Sync from' tab, then inserts into PromptBox or sends.
- HistoryWindow: search + type filter, Copy, Re-send (returns ResendEntry; MainWindow.OpenHistory re-sends to ToIds still enabled, else puts the text in PromptBox), Clear all.
- Sending: SendTextToTabsAsync(text, targets, mode, from) is the one broadcast path (Broadcast button, Library, History) and logs history. Sync logs history itself.
- Type-name traps: with UseWindowsForms, ContextMenu/MenuItem/Separator/MessageBox/Clipboard are ambiguous - write System.Windows.* in full.


## 12 Prompt 2 Stage 1 (2026-11-24; checked against code at commit time)
- **Close confirm**: `HideTab(id, confirm)` in MainWindow.xaml.cs asks via `ConfirmWindow.Ask` (new ConfirmWindow.xaml/.cs). Loaded tab = always asks; unloaded asks unless `AppUserSettings.SkipCloseConfirmForUnloaded`. Every hide pushes id on `ClosedTabIds` (max 10). `ReopenClosedTab()` pops newest still-disabled tab, enables, rebuilds, selects. Shortcut Ctrl+Shift+T is in `ShortcutFor` AND in the page script `ShortcutScript` (shift+KeyT). Tabs hidden from Settings are not pushed on the stack.
- **Clear cache**: `ClearCacheAsync(id)` -> `Profile.ClearBrowsingDataAsync(DiskCache|CacheStorage)`; passed as 5th arg to `SettingsWindow`.
- **Prompt cache**: `Stores._promptCache`; `LoadPrompts` returns copies, `SavePrompts` replaces cache then writes file. Edit prompts.json by hand only while the app is closed.
- **Sync wrapper**: `AppUserSettings.SyncWrapper` ("raw","factcheck","improve","summarize","lib:<id>"); combo `WrapperCombo` filled by `FillWrapperCombo()` (called at load and after the Prompt Library closes); `WrapSyncPacket` used in `SyncNowButton_Click`; template uses `{{last_reply}}` else appends.
- **Zoom/CSS**: `AiTabProfile.ZoomPercent`, `CustomCss`; `ApplyTabLook(id)` on NavigationCompleted and `ApplyAllTabLooks()` after Settings save; CSS lives in `<style id="omni-custom-css">`.
- **Global hotkey**: `ApplyGlobalHotkey()` (user32 RegisterHotKey, HwndSource hook in `OnSourceInitialized`), settings `GlobalHotkeyEnabled`/`GlobalHotkey`; `RestoreAndFocusPrompt()` restores from tray and focuses `PromptBox`. Failure shows message in StatusText.
- **Export chat**: `ExportChatAsync(id)` uses `ExtractTranscriptAsync(lastReplyOnly=false, 200000)`; extractor sees only ~10 recent turns.
- **Trap**: every new setting must be copied in the `SettingsWindow` constructor and set in `Save_Click` (done for all new ones).
- Stage 2 done 2026-11-24, see section 13.


## 13 Stage 2 (2026-11-24; checked against code at commit time)
- **Tab loading**: `EnsureTabLoadedAsync(profile)` is now a thin wrapper that returns ONE shared Task per tab from `_loadTasks`; the real work is `LoadTabCoreAsync` (own `CoreWebView2Environment` with userDataFolder `AppDataDir\Profiles\<id>` = account isolation, unchanged). `_initializedIds` = "load started"; await the task to know it finished. Sleep tab and load failure remove the id from BOTH `_initializedIds` and `_loadTasks`.
- **Start-up**: `MainWindow_Loaded` awaits only the active tab, then `PreloadRemainingTabsAsync()` (600 ms between tabs, sequential, stops on exit) when `AppUserSettings.PreloadTabsInBackground` (Settings > General `PreloadBox`).
- **Sync "All"**: targets every enabled tab (each loaded on demand), not only open ones.
- **Synthesize**: `SynthesizeWindow.xaml/.cs` only collects choices (SourceIds, JudgeId, Instruction, AutoSend; needs 2+ sources not the Judge). `MainWindow.SynthesizeAsync()` loads each source, `ExtractTranscriptAsync(lastReplyOnly: true, MaxSyncChars, custom selector)`, builds "=== Response n: Name ===" blocks, sends ONE message to the Judge via `InjectAndSendAsync`, logs History Mode "Synthesize". Buttons: top bar `SynthesizeButton`, ☰ `MenuSynthesize_Click`.
- **Store safety**: every automated send is started by a user click; no loops between AIs.

- **Docs window directive section (2026-11-24)**: `DocsWindow.xaml` `DirectiveBox` + `CopyDirectiveButton`; `CopyDirective_Click` in DocsWindow.xaml.cs uses `System.Windows.Clipboard` (try/catch, falls back to select-all) and resets the label after 2 s. Menu paths for each AI are plain text in the XAML and will go stale when those sites rename menus.

## 14 Layout pass (2026-11-24)
- **Top bar** (MainWindow.xaml row 0): 2-column Grid. Left `*` = `LeftHalf` DockPanel: `MenuButton`, `TabsLeftArrow`, `QuickAddAiButton` (icon only), `TabsRightArrow`, then `TabsScroll` ScrollViewer holding `ProviderTabs`. Right `Auto` = Sync strip + tool icons (Reload, Sleep, Split, Synthesize, Settings). Arrows appear only when `ProviderTabs.ActualWidth` > space left after menu + add button (`UpdateTabArrows`); selected tab is scrolled into view in `ProviderTabs_SelectionChanged`; mouse wheel scrolls tabs.
- **Rows**: 0 bar, 1 workspace, 2 BroadcastBar, 3 `DevBar` (holds `StatusText` + developer credit link -> AppLinks.Website). All `StatusText.Text = ...` code unchanged.
- **Removed**: NewChatButton (+ handler). **Moved**: Sync log -> ☰ `MenuSyncLog_Click` (reuses `SyncLogButton_Click`).
- **Broadcast bar default off**: `ShowBroadcastBar=false` default plus one-time migration in `LoadUserSettings` using `AppUserSettings.SettingsVersion` (2). TRAP: `SettingsWindow` must copy `SettingsVersion` (done) or the migration repeats every start.
- **Icon**: `Assets/app.ico` is also an embedded `<Resource>`; `Window Icon="Assets/app.ico"`; `ApplyWindowIcon` is only a fallback.
- Fixed widths: Sync combos 128/128/104/136; right side needs about 925 px, so MinWidth 1260.

## 15 Layout pass 2 (2026-11-24)
- **Title bar**: `WindowTheme.Register()` (called in `App.OnStartup`) hooks every Window's Loaded event and sets DWM attributes (dark 20, caption 35 = #0F1117, text 36, border 34). Native chrome is kept (snap, resize, system buttons). Same class sets `SetCurrentProcessExplicitAppUserModelID("Smartupworld.SyncMind")` ONLY when unpackaged (GetCurrentPackageFullName == 15700); packaged MSIX keeps its own identity.
- **Metrics**: `ApplyLayoutMetrics()` sets Height of all bar buttons/combos (28, compact 24), tab pill height, DevBar height, then calls `ApplyResponsiveLayout()`. Called at load and after Settings save. New controls in the top bar must be added to the arrays there.
- **Responsive**: `TopBar_SizeChanged` -> `ApplyResponsiveLayout()`: inner < 1060 or compact => hide "Sync from"/"to" labels and narrow combos; if inner < right-side desired width + 340 (230 compact) => `_twoRows`: LeftHalf spans both columns, `RightHalf` (a WrapPanel) moves to row 1. `DevSite` hidden under 820 px.
- **Tab icons**: `BuildTabHeader` shows an Image from `GetCachedIcon(tabId)` else the colour dot; `LoadTabCoreAsync` hooks `CoreWebView2.FaviconChanged` -> `SaveFaviconAsync` (PNG to `%LOCALAPPDATA%\SyncMind\Icons\<tabId>.png`). Unloaded tabs show at 50% opacity. Compact mode: header = icon only, Height 24, no close button.
- **Settings**: `AppUserSettings.LayoutMode` ("default"/"compact"), page `DesignPanel` (copied in ctor, saved in Save_Click). ⚙ top-bar button and `SettingsButton_Click` removed.
- **TabControl margin trick**: `ProviderTabs Margin="-2,-1,0,1"` cancels the default TabPanel margin so tabs line up with the buttons; if tabs look 1-2 px off after a theme change, adjust there.

- **Tab strip snapping (2026-11-24)**: the left half is a non-filling DockPanel (menu, ‹, `TabsScroll`, ›, ＋ all docked left) so ＋ always sits right after the last visible tab. `UpdateTabArrows()` (queued via `QueueTabArrows`, never run inside a layout pass) measures every tab's `ActualWidth`; if they all fit no arrows; otherwise it sets `TabsScroll.Width` to the exact sum of the whole tabs that fit from `_firstTab` and scrolls to that tab's left edge, so no tab is ever cut in half. ‹ › and the mouse wheel step one tab (`StepTabs`); selecting a tab runs `EnsureSelectedTabVisible`. Needs every tab ActualWidth > 0 (skips until measured).

## 16. Title bar = top bar (window buttons) - checked against code at this commit
- MainWindow uses WindowChrome (CaptionHeight 0, ResizeBorderThickness 6, no glass, no Aero buttons) so the OS title bar is gone; the top bar (`TopBar`, full width, no margin/corners) is the title bar.
- `CaptionButtons` (third Auto column of `TopBarGrid`, row 0): Minimize / Maximize-Restore / Close, 46 px wide, full bar height, styles `CaptionButton` / `CaptionCloseButton` in Theme.xaml (Segoe Fluent Icons / MDL2 glyphs E921/E922/E923/E8BB; red hover on close).
- Drag: `TopBar_MouseLeftButtonDown` (empty bar space only; double-click toggles maximize). Maximized: `UpdateCaptionState` (called from `MainWindow_StateChanged`) pads `RootLayout` by `SystemParameters.WindowResizeBorderThickness` so nothing overhangs the screen - verify on Windows.
- Other rows (workspace, broadcast, dev bar) carry their own 6 px side margins now (root has none). Responsive code subtracts the caption width (138) in `ApplyResponsiveLayout`; two-row mode spans RightHalf over 3 columns. Bar row heights: `BarRow0.MinHeight` 39 / compact 31.
- Not available because CaptionHeight is 0: Win11 snap-layout flyout on the maximize button.

## 17. Add-AI picker, Settings restructure, themes (checked against code at this commit)
- `AiCatalog.cs` = the big list of AI sites (name, url, category). `AddAiWindow` (opened by the top-bar ＋, the ☰ New AI Tab item and Settings > Add AI...) lets the user tick AIs or type any address; the result tabs get default selectors via `DefaultProviders.DetectType/DefaultFor`; a host already present is added as "Account N" (own profile = own login). Chrome logins cannot be reused (stated in Docs); each tab signs in once.
- Settings > AI Tabs & Accounts is a ScrollViewer: toolbar (Add AI, Up, Down, Add another account, Remove, Log out, Clear cache, DevTools), list, "Selected tab" box (name, address, account, email, label mode), Advanced expander (selectors, zoom, custom CSS). Dot colour was removed from here.
- Settings > Design (ScrollViewer): Theme, Accent, Text size, Layout, per-tab Dot colours (swatches write `AiTabProfile.AccentColor`). New settings: `ThemeName`, `AccentName` ("auto" = theme's accent), `UiScalePercent` (90/100/115/130); copied in the SettingsWindow constructor and saved in Save_Click. Theme/accent preview live; Cancel restores (Closed handler).
- `ThemeManager.cs`: all XAML colours (except white/grey text) are DynamicResource keys `<Name>Brush` (Bg, Panel, PanelDeep, Panel2, Hover, Hover2, Hover3, Press, Line, Line2, Line3, HoverLine, Accent, AccentHover, AccentPress, AccentLine, AccentText, AccentSoft, AccentChip). Defaults live at the top of Theme.xaml; `ThemeManager.Apply` replaces them at run time; `ApplySaved()` runs in App.OnStartup (reads ThemeName/AccentName/UiScalePercent straight from settings.json). NEW XAML MUST USE THESE KEYS, not hex.
- Text size: main window scales TopBarGrid, the broadcast bar content and DevBar with a LayoutTransform (`ApplyUiScale`; web pages are NOT scaled); dialogs are scaled (max 115%) in `WindowTheme` on Loaded via `ThemeManager.ScaleWindow`.

- Layout rule (user decision 2026-11-24): Default layout = TWO rows in the top bar (row 1: menu, tabs, plus, window buttons; row 2: Sync strip + tools). Compact layout = ONE row. Narrow windows in Compact still drop to two rows. Set in `ApplyResponsiveLayout` (`twoRows = !compact || ...`).

- CORRECTION (user decision 2026-11-24, supersedes the "Layout rule" and the title-bar notes above): the window has a SEPARATE slim title bar (`TitleBar`, row 0, 32 px / 28 compact: app icon + "SyncMind" on the left, Minimize/Maximize/Close full height on the right, drag + double-click maximize). It stays free of toolbar items. Row 1 is the single merged toolbar (`TopBar`: menu, tabs, plus, Sync strip, tools; drops to two rows only when the window is narrow). Workspace is row 2, broadcast row 3, dev bar row 4. Do not move toolbar items into the title bar.

## 18. Settings split: AI Accounts vs Tabs (user decision 2026-11-24)
- Settings > AI Accounts (`ProvidersPanel`, list `TabsListBox`): add/remove accounts (Add AI, Add another account, Remove account, Log out, Clear cache, DevTools), selected account details (name, address, account label, email) and Advanced selectors. Removing here deletes the profile from settings.
- Settings > Tabs (`TabsPanel`, list `TabsOrderList`): show/hide tab (checkbox = `AiTabProfile.Enabled`), order (Move up/down = order of `Tabs`), Show all, per-tab page zoom and custom CSS, label mode (name/email). Hiding never removes an account or its login (profile folder stays). Both lists share one current item (IsSynchronizedWithCurrentItem), so Move up/down and the detail boxes work from either page.
- The model is unchanged: 1 account = 1 `AiTabProfile`; a tab is just `Enabled`. Default accounts stay the original 10 majors.
