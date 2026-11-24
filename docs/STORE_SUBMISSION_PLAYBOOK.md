# SyncMind — Microsoft Partner Center Submission Log & Playbook

**App Name:** SyncMind  
**Publisher:** Smartupworld (`https://smartupworld.com`)  
**Store ID:** `9N071G9JK9R2`  
**Package Identity Name:** `Smartupworld.SyncMind`  
**Publisher ID (CN):** `CN=A10ED12C-0499-4FBE-8193-87C74DAFC0BB`  
**Package Family Name (PFN):** `Smartupworld.SyncMind_d7c0160x3szs0`  
**Package SID:** `S-1-15-2-679227541-3196588288-3424178532-54856538-1302211710-2439691972-853477516`  
**Tech Stack:** Windows 10/11 (64-bit) .NET WPF desktop app using `runFullTrust` and Microsoft WebView2 Runtime  
**Submission Status:** Submitted & in certification (`Pre-processing`)

---

## 1. Summary of Conversation & Steps Completed

1. **Pricing and availability**
   - **Markets:** All worldwide markets (future markets included).
   - **Visibility:** Public audience, discoverable in the Microsoft Store.
   - **Pricing:** Under *Market groups → Default*, explicitly selected **Currency:** `USD` and **Retail price:** `Free`.
   - **Gotcha Resolved:** Leaving Currency/Retail price unselected disables the **Save draft** button (`No PriceSchedule created for purchasable product`).

2. **Properties**
   - **Category:** Productivity / Utilities & tools.
   - **Privacy Policy URL:** `https://smartupworld.com/syncmind-privacy-policy/`
   - **Gotcha Resolved:** The **Privacy policy URL** text box is hidden by default until you select **`Yes, my product uses personal information`** under *"Does this product access, collect, or transmit personal information?"*. Even though Smartupworld collects zero telemetry or user data on its own servers, internet-connected / `runFullTrust` desktop apps require a privacy policy URL in Partner Center.
   - **Website:** `https://smartupworld.com/syncmind/`
   - **Support contact info:** `https://smartupworld.com/contact/`
   - **Product declarations & System requirements:** Kept the 3 default checkboxes and left hardware requirements at `Not specified`.

3. **Age ratings (IARC Questionnaire)**
   - **Category:** `All Other App Types`
   - **Downloaded App:** `No`
   - **User Content Sharing:** `No` (SyncMind has no native user-to-user messaging or accounts).
   - **Online Content:** `Yes` (specifically because SyncMind accesses third-party AI websites that generate AI content over the internet).
   - **Gotcha Resolved (Dynamic Follow-up Sections):** Selecting `Yes` on **Online Content** dynamically reveals 4 extra sections right below it (**Violence**, **Sexuality**, **Language**, and **Controlled Substance**). All 4 were answered `No`.
   - **Promotion or Sale of Age-Restricted Products or Activities:** `No`
   - **Miscellaneous (all 5 questions):** `No` (physical location sharing, digital goods purchases, cash/crypto/NFT rewards, web browser/search engine, news/educational product).
   - **Ratings board / physical media distribution:** `No`
   - **Preview & Agreement:** Generated ratings (`ESRB: Everyone`, `IARC: 3+`, `PEGI: 3+`, `USK: Everyone`, `Microsoft: 3+`). Checked the **IARC Terms of Use / age of majority** box and clicked **Save**.

4. **Packages**
   - **Uploaded Package:** `SyncMind_1.0.0.0.msix` (95.2 MB, unsigned—Microsoft signs MSIX packages after certification).
   - **Device family availability:** Kept `Windows 10/11 Desktop` checked.
   - **Gotcha Resolved (`runFullTrust` Warning):** Partner Center showed `Package acceptance validation warning: The following restricted capabilities require approval before you can use them in your app: runFullTrust.` This is normal for packaged .NET/WPF desktop apps, does not block saving, and is justified in **Submission Options**.

5. **Store listings (English - United States)**
   - **Product name:** `SyncMind`
   - **What's new in this version:** Left blank (initial submission).
   - **Desktop Screenshot & Caption:** Uploaded desktop screenshot (`1366x768+` PNG) with caption:
     > All Your AIs in One Place: Open ChatGPT, Claude, Gemini, Copilot, and more in separate tabs with isolated logins.
   - **Gotcha Resolved (Store Logo & Tile Image Mapping):**
     - **Store logos → `9:16 Poster art` (720×1080):** `SyncMind-store-logo-720x1080.png`
     - **Store logos → `1:1 Box art` (2160×2160):** `SyncMind-logo-2160.png`
     - **Store display images → `1:1 App tile icon` (300×300):** `SyncMind-store-logo-300x300.png`
     - **`150×150` and `71×71` tiles:** Left empty (auto-scaled or pulled from MSIX).
     - **Trailers, `16:9 Super hero art`, and Xbox images:** Left empty.
   - **Supplemental & Additional Information:**
     - **Short title & Voice title:** Left blank (Xbox-only).
     - **Short description:** `Use ChatGPT, Claude, Gemini, Copilot, and other AI websites in one tabbed Windows app.`
     - **Keywords (7):** `AI chat`, `multi AI`, `AI workspace`, `AI assistant tabs`, `compare AI`, `AI browser`, `AI tabs`
     - **Copyright and trademark info:** `© 2026 Smartupworld`
     - **Additional license terms:** Left blank.
     - **Developed by:** `Smartupworld`

6. **Submission Options & Certification Notes**
   - **Publishing hold options:** Kept default (`Publish this submission as soon as it passes certification`).
   - **Gotcha Resolved (`Submission Options` vs. `Additional Testing Information`):**
     - **Submission Options** has only **one** text box (`Why do you need the runFullTrust capability, and how will it be used in your product?*`).
     - General **Notes for certification** live on the separate **`Additional Testing Information`** page in the left sidebar under *Supplemental info*.
   - **Submitted for Certification:** Clicked **Submit for certification**; app entered **Pre-processing**.

---

## 2. Exact Copy Used in SyncMind Store Listing

### Full Description
```text
SyncMind is a free Windows desktop application that brings your AI chat websites together in one organized, tabbed workspace. Instead of juggling browser windows or logging in and out to switch accounts, you can open multiple AI services side by side and move text between them with a single click.

Add popular AI services from a built-in list—including ChatGPT, Claude, Gemini, Copilot, Grok, DeepSeek, Perplexity, Kimi, Mistral Vibe, and DeepAI—or add any custom website you use. Every tab keeps its own separate login session, so you can run a personal account and a work account for the same AI service at the same time.

Every action in SyncMind is started by your click. The app never sends messages or loops between AI services on its own.

Key Features
- Separate Logins Per Tab: Run multiple AI services—or multiple accounts of the same AI—side by side without session conflicts.
- One-Click Add & Custom Sites: Pick from a built-in directory of AI chat websites or add your own URLs.
- Broadcast: Type one prompt and send it to several selected AI tabs at once.
- Sync: Copy the latest reply (or just the last code block or file text) from one AI tab directly into another AI's chat box in one click. Sync copies text only; images and file attachments are not transferred.
- Synthesize: Gather replies from several AI tabs and send them to a chosen AI to compare and write a combined answer.
- Split View: View two AI conversations side by side on the same screen.
- Prompt Library & Sync History: Save reusable prompts and review past syncs locally on your PC.
- Markdown Export & Tab Restore: Export conversations as Markdown files and restore closed tabs with Ctrl+Shift+T.
- Customizable & Fast: Fast start-up with themes, accent colors, adjustable interface size, per-tab page zoom, compact layout, system tray support, and an optional global shortcut.

Privacy & Requirements
SyncMind stores your settings, prompt library, sync history, and sign-in sessions locally on your PC. Smartupworld does not collect analytics, operate user accounts, or receive your chats or passwords. Text you send to an AI website goes directly to that website and is governed by its own privacy policy. Requires Windows 10 or Windows 11 (64-bit) and the free Microsoft WebView2 Runtime (included with Windows 11 and updated Windows 10).

SyncMind is an independent application and is not affiliated with or endorsed by OpenAI, Anthropic, Google, Microsoft, xAI, DeepSeek, Perplexity, Moonshot, Mistral, DeepAI, or any other AI company named. All product names and trademarks belong to their respective owners.
```

### Product Features (9 Bullets)
- `Separate Logins Per Tab: Run multiple AI services—or multiple accounts of the same AI—side by side without session conflicts.`
- `One-Click Add & Custom Sites: Pick from a built-in directory of AI chat websites or add your own URLs.`
- `Broadcast: Type one prompt and send it to several selected AI tabs at once.`
- `Sync: Copy the latest reply (or just the last code block or file text) from one AI tab directly into another AI's chat box in one click.`
- `Synthesize: Gather replies from several AI tabs and send them to a chosen AI to compare and write a combined answer.`
- `Split View: View two AI conversations side by side on the same screen.`
- `Prompt Library & Sync History: Save reusable prompts and review past syncs locally on your PC.`
- `Markdown Export & Tab Restore: Export conversations as Markdown files and restore closed tabs with Ctrl+Shift+T.`
- `Customizable & Fast: Fast start-up with themes, accent colors, adjustable interface size, per-tab page zoom, compact layout, system tray support, and an optional global shortcut.`

### `runFullTrust` Justification (Submission Options)
```text
SyncMind is a packaged .NET desktop application. runFullTrust is required for all packaged desktop apps that run as full-trust processes.
```

### Tester Notes (Additional Testing Information)
```text
SyncMind is a free Windows desktop app (.NET WPF) that shows third-party AI chat websites in tabs by using the Microsoft WebView2 Runtime. It declares the runFullTrust capability because it is a packaged desktop (Win32/.NET) application, which is the standard requirement for any desktop app in the Store. It does not run background services, does not modify system settings except optional per-user items the user turns on (start with Windows, system tray icon, global keyboard shortcut), and does not collect or transmit any data to the publisher. No login is needed to test it. To test: install, start SyncMind, click the + button, choose any built-in AI site such as Gemini or ChatGPT, and the site loads inside the tab. The user signs in on that site's own login page. An internet connection is required. Sync, Broadcast and Synthesize only move text between tabs after the user clicks. Privacy policy: https://smartupworld.com/syncmind-privacy-policy/ — Support: admin@smartupworld.com
```

---

## 3. Recommended Two-Layer Skill Architecture for Future Windows Apps

To streamline future Windows desktop apps (e.g., SClip, SFences Pro, and new Smartupworld apps) without bloating individual app contexts:

1. **Shared Skill (`smartupworld-windows-apps`):** Stores universal Smartupworld publisher identity, MSIX packaging conventions, WACK checks, and the Partner Center submission playbook above.
2. **Per-App Skills (kept lightweight):** Each app gets a small skill containing only its unique Store ID, Package Identity Name, PFN, Package SID, tech stack, and Store listing copy.

### Reusable `smartupworld-windows-apps` Skill Template
```markdown
---
name: smartupworld-windows-apps
description: Build, package, and submit Windows 10/11 desktop applications (MSIX, .NET/WPF, Python/PyQt6) to Microsoft Partner Center and the Microsoft Store under Smartupworld (https://smartupworld.com). Use whenever the user develops a new Windows desktop app, creates an MSIX package, submits or updates an app in Microsoft Partner Center, resolves Store certification or WACK issues, or publishes Windows releases.
---

# Smartupworld Windows Desktop Apps & Microsoft Store Playbook

## Publisher & Account Defaults
- **Publisher Display Name:** `Smartupworld`
- **Publisher ID (CN):** `CN=A10ED12C-0499-4FBE-8193-87C74DAFC0BB`
- **Package Identity Naming Convention:** `Smartupworld.<AppName>`
- **Support Contact URL:** `https://smartupworld.com/contact/`
- **Support Email:** `admin@smartupworld.com`
- **Copyright Format:** `© 2026 Smartupworld`
- **Local Workspace Folder:** `C:\Users\mahmu\projects\windows-apps\<AppName>`

## Partner Center Checklist & Known UI Gotchas
1. **Pricing and availability:** Explicitly set **Currency (`USD`)** and **Retail price (`Free`)** under *Market groups → Default* to enable **Save draft**.
2. **Properties:** Select **`Yes, my product uses personal information`** to reveal the **Privacy policy URL** field. Use `https://smartupworld.com/contact/` for **Support contact info**.
3. **Age ratings (IARC):** Choose `All Other App Types`. If the app accesses internet/AI content, set **Online Content** to `Yes` and answer `No` to the 4 revealed sections (**Violence**, **Sexuality**, **Language**, **Controlled Substance**) plus all **Miscellaneous** questions. Check the **IARC Terms of Use** box on the preview page before saving.
4. **Packages:** Upload unsigned `.msix`. Ignore the expected `runFullTrust` validation warning, keep `Windows 10/11 Desktop` checked, and save.
5. **Store listings:** Leave **What's new** blank on initial release. Map `720×1080` → **9:16 Poster art**, `2160×2160` → **1:1 Box art**, and `300×300` → **1:1 App tile icon** (leave `150×150`, `71×71`, and Xbox fields blank).
6. **Submission Options vs. Additional Testing Information:** Put the `runFullTrust` justification in **Submission Options** and general tester instructions in **Additional Testing Information**.
```