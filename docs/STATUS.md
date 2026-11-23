# OmniAI Hub — STATUS (updated 2026-11-23)

## What exists
Installed Windows desktop app (WPF, .NET 10, WebView2, ONNX). Repo: smartupworldwebsolutions/omniaihub (private, main). See BLUEPRINT.md.

## Done
- Multi-AI tabs, isolated profile per tab, Split View, Sleep tab, drag-reorder tabs, Sync (Last Reply / Recent 8), tray, Settings window.
- 2026-11-23 Store-readiness pass: real icon/tile PNGs + app.ico committed in Assets/ (no runtime generation); Microsoft.Data.Sqlite removed (was unused; fixed NU1903); version 1.0.0; crash handler (crash.log in app data folder); WebView2-missing message; accessibility names on toolbar/settings/tabs; About page shows Developer, Version, Developer Page and Privacy Policy buttons; Packaging/ folder with AppxManifest.xml template and build-msix.ps1.
- Verified: `dotnet build -c Release` 0 errors 0 warnings; `dotnet publish -r win-x64 --self-contained` gives a complete layout (Linux cross-build with -p:EnableWindowsTargeting=true). NOT run on real Windows by Claude: app launch, MSIX install, WACK.

## Next (in order)
1. On the PC: git pull, `dotnet run`, quick click-test (tabs, Sync, Settings > About).
2. Publish pages on smartupworld.com: /omni-ai-hub and /omni-ai-hub/privacy-policy (not created yet).
3. Reserve app name in Partner Center; copy Identity Name, Publisher, PublisherDisplayName.
4. `.\Packaging\build-msix.ps1` (test) then run WACK; fix anything it reports.
5. `.\Packaging\build-msix.ps1 -Store -IdentityName ... -Publisher ... -PublisherDisplayName ...` and upload the .msix.

## Open risks / bugs
- Selectors for AI sites (Config/selectors.json) break when sites change; no self-test yet.
- Store review / AI-site terms for automating their pages not checked.
- Package is ~219 MB (self-contained); x64 only.
- Close (X) can hide to tray (setting HideOnClose); confirm default is acceptable for Store reviewers.
