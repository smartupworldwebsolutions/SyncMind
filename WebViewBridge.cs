using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Wpf;

namespace OmniAIHub
{
    public static class WebViewBridge
    {
        public static async Task<string> ExtractTranscriptAsync(WebView2? view, string providerType, string displayName, bool lastReplyOnly, int maxChars = 14000, string? replySelector = null)
        {
            if (view?.CoreWebView2 == null)
                return "";

            string typeJson = JsonSerializer.Serialize((providerType ?? "custom").ToLowerInvariant());
            string nameJson = JsonSerializer.Serialize(string.IsNullOrWhiteSpace(displayName) ? "AI" : displayName);
            string modeFlag = lastReplyOnly ? "true" : "false";
            string customSelJson = JsonSerializer.Serialize(replySelector ?? "");

            string script = $$"""
(() => {
  try {
    const provider = {{typeJson}};
    const aiName = {{nameJson}};
    const lastOnly = {{modeFlag}};
    const maxChars = {{maxChars}};
    const customSel = {{customSelJson}};

    const clean = (s) => (s || '')
      .replace(/Skip to content/gi, '')
      .replace(/\[Synced from [^\]]+\][^\n]*(\n|$)/gi, '')
      .replace(/\[Synced Chat from [^\]]+\][^\n]*(\n|$)/gi, '')
      .replace(/ChatGPT can make mistakes[\s\S]*$/gi, '')
      .replace(/Gemini is AI and can make mistakes[\s\S]*$/gi, '')
      .replace(/\r/g, '')
      .replace(/^\s*(Gemini said|Claude responded:?|ChatGPT said:?)\s*/i, '')
      .replace(/\n{3,}/g, '\n\n')
      .trim();

    // Text of a reply without buttons/icons/hidden labels (Copy, Export, Edit..., 'Gemini said').
    const plainText = (el) => {
      const c = el.cloneNode(true);
      c.querySelectorAll('button, [role="button"], svg, mat-icon, .cdk-visually-hidden, .sr-only, textarea, input').forEach(n => n.remove());
      return clean(c.innerText || c.textContent);
    };

    const isMeaningful = (txt) => txt && txt.length >= 2 && !/^\[Synced( Chat)? from [^\]]+\]$/i.test(txt);
    const turns = [];

    // User-set reply selector (Settings > AI Tabs): every match is treated as an AI reply.
    if (customSel) {
      try {
        for (const el of Array.from(document.querySelectorAll(customSel)).slice(-10)) {
          const txt = clean(el.innerText);
          if (isMeaningful(txt)) turns.push({ role: aiName, txt, isAi: true });
        }
      } catch (selErr) { }
    }

    if (turns.length > 0) {
      // custom selector already found the replies
    } else if (provider === 'chatgpt') {
      const roleNodes = document.querySelectorAll('[data-message-author-role]');
      for (const el of Array.from(roleNodes).slice(-10)) {
        const r = (el.getAttribute('data-message-author-role') || '').toLowerCase();
        const role = r === 'user' ? 'User (Me)' : aiName;
        const txt = clean(el.innerText);
        if (isMeaningful(txt)) turns.push({ role, txt, isAi: role !== 'User (Me)' });
      }
      if (turns.length === 0) {
        const turnEls = document.querySelectorAll('article, [data-testid^="conversation-turn"]');
        for (const el of Array.from(turnEls).slice(-10)) {
          const clone = el.cloneNode(true);
          clone.querySelectorAll('button, nav, aside, [aria-label="Ad"], [data-ad]').forEach(n => n.remove());
          const txt = clean(clone.innerText);
          if (!isMeaningful(txt)) continue;
          const attr = (el.getAttribute('data-turn') || el.getAttribute('data-testid') || '').toLowerCase();
          const hasMd = !!el.querySelector('.markdown, .prose, pre, ol, ul');
          const isUser = attr.includes('user') || (!attr.includes('assistant') && !hasMd && txt.length < 300);
          turns.push({ role: isUser ? 'User (Me)' : aiName, txt, isAi: !isUser });
        }
      }
    } else if (provider === 'gemini') {
      const nodes = document.querySelectorAll('user-query, .user-query, model-response, .model-response');
      for (const el of Array.from(nodes).slice(-10)) {
        const tag = el.tagName.toLowerCase();
        const cls = (el.className || '').toString().toLowerCase();
        const isUser = tag.includes('user') || cls.includes('user');
        const txt = plainText(el);
        if (isMeaningful(txt)) turns.push({ role: isUser ? 'User (Me)' : aiName, txt, isAi: !isUser });
      }
    } else if (provider === 'claude') {
      const nodes = document.querySelectorAll('[data-testid="user-message"], [data-testid="assistant-message"], .font-claude-response');
      for (const el of Array.from(nodes).slice(-10)) {
        const tid = (el.getAttribute('data-testid') || '').toLowerCase();
        const isUser = tid.includes('user');
        const txt = plainText(el);
        if (isMeaningful(txt)) turns.push({ role: isUser ? 'User (Me)' : aiName, txt, isAi: !isUser });
      }
      if (turns.length === 0) {
        // Fallback when Claude renames its classes: last non-user message blocks in the main thread.
        const blocks = Array.from(document.querySelectorAll('[data-is-streaming], [data-testid*="message"]'))
          .filter(el => !(el.getAttribute('data-testid') || '').toLowerCase().includes('user') && !el.closest('[data-testid*="user"]'));
        for (const el of blocks.slice(-4)) {
          const txt = plainText(el);
          if (isMeaningful(txt)) turns.push({ role: aiName, txt, isAi: true });
        }
      }
    }

    // Universal fallback for DeepSeek, Mistral, Perplexity, Grok, Kimi, Copilot, DeepAI, Custom
    if (turns.length === 0) {
      const mainEl = document.querySelector('main') || document.body;
      const mdBlocks = Array.from(mainEl.querySelectorAll('.markdown, .prose, [class*="markdown"], [class*="message"], [class*="response"]'))
        .filter(el => el.offsetParent !== null && !el.closest('nav, aside, header, footer, form'))
        .map(el => clean(el.innerText))
        .filter(isMeaningful);

      if (mdBlocks.length > 0) {
        for (const b of mdBlocks.slice(-6)) turns.push({ role: aiName, txt: b, isAi: true });
      } else {
        const clone = mainEl.cloneNode(true);
        clone.querySelectorAll('button, textarea, [contenteditable="true"], form, nav, aside, svg, header, footer').forEach(n => n.remove());
        const txt = clean(clone.innerText);
        if (isMeaningful(txt)) turns.push({ role: aiName, txt: txt.slice(-maxChars), isAi: true });
      }
    }

    if (turns.length === 0) return '';

    const formatted = lastOnly
      ? (() => {
          const lastAi = [...turns].reverse().find(t => t.isAi) || turns[turns.length - 1];
          return `[${lastAi.role}]:\n${lastAi.txt}`;
        })()
      : turns.slice(-8).map(t => `[${t.role}]:\n${t.txt}`).join('\n\n');

    return formatted.length > maxChars ? formatted.slice(formatted.length - maxChars) : formatted;
  } catch (e) {
    return '';
  }
})();
""";

            string raw = await view.CoreWebView2.ExecuteScriptAsync(script);
            if (string.IsNullOrWhiteSpace(raw) || raw == "null")
                return "";
            return JsonSerializer.Deserialize<string>(raw) ?? "";
        }

        /// <summary>Raw text of the last code block, or the last file/canvas/artifact panel, with buttons removed. "" if none.</summary>
        public static async Task<string> ExtractLastBlockAsync(WebView2? view, int maxChars = 14000)
        {
            if (view?.CoreWebView2 == null) return "";
            string script = $$"""
(() => {
  try {
    const vis = (el) => el.offsetParent !== null || el.getClientRects().length > 0;
    const textOf = (el) => {
      const c = el.cloneNode(true);
      c.querySelectorAll('button, [role="button"], svg, mat-icon, .cdk-visually-hidden, .sr-only').forEach(n => n.remove());
      return (c.innerText || c.textContent || '').replace(/\r/g, '').replace(/\u00a0/g, ' ').trim();
    };
    // 1) Side panels (Claude artifacts, Gemini canvas/immersive panel): take the last one that has text.
    const panels = Array.from(document.querySelectorAll('[data-testid*="artifact"], [class*="artifact"], immersive-panel, code-immersive-panel, [class*="canvas"]'))
      .filter(vis);
    for (const el of panels.reverse()) {
      const inner = el.querySelector('pre, code, .cm-content, [contenteditable]') || el;
      const t = textOf(inner);
      if (t.length >= 20) return t.slice(0, {{maxChars}});
    }
    // 2) Last code block in the chat.
    const pres = Array.from(document.querySelectorAll('pre, code-block')).filter(vis);
    for (const el of pres.reverse()) {
      const t = textOf(el.matches('code-block') ? (el.querySelector('pre, code') || el) : el);
      if (t.length >= 2) return t.slice(0, {{maxChars}});
    }
    return '';
  } catch (e) { return ''; }
})();
""";
            string raw = await view.CoreWebView2.ExecuteScriptAsync(script);
            if (string.IsNullOrWhiteSpace(raw) || raw == "null") return "";
            return JsonSerializer.Deserialize<string>(raw) ?? "";
        }

        /// <summary>Text the user highlighted on the page, or the page's main text (title + address first). Works on any website tab.</summary>
        public static async Task<string> ExtractPageAsync(WebView2? view, int maxChars = 14000)
        {
            if (view?.CoreWebView2 == null) return "";
            string script = $$"""
(() => {
  try {
    const sel = (window.getSelection ? window.getSelection().toString() : '').trim();
    let body = sel;
    if (!body) {
      const main = document.querySelector('main, article, [role="main"]') || document.body;
      const c = main.cloneNode(true);
      c.querySelectorAll('script, style, nav, aside, header, footer, form, button, svg, iframe, [role="navigation"], [aria-hidden="true"]').forEach(n => n.remove());
      body = (c.innerText || '').replace(/\r/g, '').replace(/\n{3,}/g, '\n\n').trim();
    }
    if (!body) return '';
    const head = (document.title || '') + '\n' + location.href + '\n\n' + (sel ? '[Selected text]\n' : '');
    return (head + body).slice(0, {{maxChars}});
  } catch (e) { return ''; }
})();
""";
            string raw = await view.CoreWebView2.ExecuteScriptAsync(script);
            if (string.IsNullOrWhiteSpace(raw) || raw == "null") return "";
            return JsonSerializer.Deserialize<string>(raw) ?? "";
        }

        /// <summary>True if the visible chat shows pictures or file cards (these are NOT copied by Sync).</summary>
        public static async Task<bool> HasFilesOrImagesAsync(WebView2? view)
        {
            if (view?.CoreWebView2 == null) return false;
            const string script = """
(() => {
  try {
    const main = document.querySelector('main') || document.body;
    const imgs = Array.from(main.querySelectorAll('img')).filter(i => i.offsetParent !== null && i.naturalWidth >= 120 && i.naturalHeight >= 120 && !i.closest('button, nav, header, aside'));
    const files = main.querySelectorAll('a[download], [data-testid*="file"], [data-testid*="attachment"], [class*="attachment"], [class*="file-card"], [class*="uploaded"], a[href$=".zip"], a[href$=".pdf"]');
    return imgs.length > 0 || files.length > 0;
  } catch (e) { return false; }
})();
""";
            string raw = await view.CoreWebView2.ExecuteScriptAsync(script);
            return raw == "true";
        }

        public static async Task<string> InjectAndSendAsync(
            WebView2? view,
            string displayName,
            string prompt,
            string inputSelector,
            string sendButtonSelector,
            bool autoSend)
        {
            if (view?.CoreWebView2 == null)
                return $"{displayName}: not loaded";

            string promptJson = JsonSerializer.Serialize(prompt);
            string inputSelJson = JsonSerializer.Serialize(string.IsNullOrWhiteSpace(inputSelector) ? "div[contenteditable='true'], textarea" : inputSelector);
            string sendSelJson = JsonSerializer.Serialize(string.IsNullOrWhiteSpace(sendButtonSelector) ? "button[aria-label*='Send'], button[type='submit']" : sendButtonSelector);

            string injectScript = $$"""
(() => {
  try {
    const text = {{promptJson}};
    const inputSel = {{inputSelJson}};
    const allInputs = Array.from(document.querySelectorAll(inputSel));
    const input = allInputs.find(el => el.getAttribute('contenteditable') === 'true' && el.offsetParent !== null && el.closest('rich-textarea, .ql-container'))
               || allInputs.find(el => el.getAttribute('contenteditable') === 'true' && el.offsetParent !== null)
               || allInputs.find(el => el.offsetParent !== null)
               || allInputs[0];
    if (!input) return 'INPUT_NOT_FOUND';

    input.scrollIntoView({ block: 'center' });
    input.focus();

    if (input.tagName === 'TEXTAREA' || input.tagName === 'INPUT') {
      const proto = input.tagName === 'TEXTAREA' ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
      const setter = Object.getOwnPropertyDescriptor(proto, 'value')?.set;
      if (setter) setter.call(input, text);
      else input.value = text;
      input.dispatchEvent(new Event('input', { bubbles: true }));
      input.dispatchEvent(new Event('change', { bubbles: true }));
    } else if (location.hostname.includes('gemini.google.com') || input.closest('rich-textarea, .ql-container')) {
      // Gemini (Angular + Quill) ignores direct DOM edits: use real editing commands, then a paste event.
      const readLen = () => (input.innerText || '').replace(/[\u200b\s]/g, '').length;
      const selectAll = () => {
        const sel = window.getSelection(); const range = document.createRange();
        range.selectNodeContents(input); sel.removeAllRanges(); sel.addRange(range);
      };
      selectAll();
      let ok = false;
      try { ok = document.execCommand('insertText', false, text); } catch (e) { ok = false; }
      if (!ok || readLen() === 0) {
        selectAll();
        const dt = new DataTransfer();
        dt.setData('text/plain', text);
        input.dispatchEvent(new ClipboardEvent('paste', { clipboardData: dt, bubbles: true, cancelable: true }));
        input.dispatchEvent(new InputEvent('input', { bubbles: true, cancelable: true, inputType: 'insertFromPaste', data: text }));
      }
      if (readLen() === 0) return 'INJECT_EMPTY_Gemini_editor_did_not_accept_text';
    } else {
      const lines = text.split(/\r?\n/);
      input.replaceChildren();
      for (const line of lines) {
        const p = document.createElement('p');
        if (line.length > 0) p.textContent = line;
        else p.appendChild(document.createElement('br'));
        input.appendChild(p);
      }
      input.dispatchEvent(new InputEvent('input', {
        bubbles: true,
        cancelable: true,
        inputType: 'insertFromPaste',
        data: text
      }));
      input.dispatchEvent(new Event('change', { bubbles: true }));
    }

    const len = (input.innerText || input.value || '').trim().length;
    return 'INJECTED_' + len;
  } catch (err) {
    return 'ERR_INJECT_' + (err && err.message ? err.message : String(err));
  }
})();
""";

            string injectRes = "INPUT_NOT_FOUND";
            for (int attempt = 0; attempt < 6; attempt++)
            {
                string injectRaw = await view.CoreWebView2.ExecuteScriptAsync(injectScript);
                injectRes = DecodeResult(injectRaw);
                if (injectRes.StartsWith("INJECTED_", StringComparison.OrdinalIgnoreCase))
                    break;
                await Task.Delay(450);
            }
            if (!injectRes.StartsWith("INJECTED_", StringComparison.OrdinalIgnoreCase))
                return $"{displayName}: {injectRes}";

            if (!autoSend)
                return $"{displayName}: PASTED ({injectRes.Replace("INJECTED_", "")} chars)";

            await Task.Delay(450);

            string sendTemplate = $$"""
(() => {
  try {
    const inputSel = {{inputSelJson}};
    const sendSel = {{sendSelJson}};
    const allowEnter = __ALLOW_ENTER__;
    const btns = Array.from(document.querySelectorAll(sendSel))
      .filter(b => b.offsetParent !== null && !b.disabled && b.getAttribute('aria-disabled') !== 'true');
    if (btns[0]) {
      btns[0].click();
      return 'SENT_CLICK';
    }
    if (!allowEnter) return 'SEND_BTN_NOT_READY';
    const input = document.querySelector(inputSel);
    if (input) {
      input.focus();
      input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', keyCode: 13, which: 13, bubbles: true }));
      input.dispatchEvent(new KeyboardEvent('keyup', { key: 'Enter', code: 'Enter', keyCode: 13, which: 13, bubbles: true }));
      return 'SENT_ENTER';
    }
    return 'SEND_BTN_NOT_FOUND';
  } catch (err) {
    return 'ERR_SEND_' + (err && err.message ? err.message : String(err));
  }
})();
""";

            string sendRes = "SEND_BTN_NOT_READY";
            for (int attempt = 0; attempt < 8; attempt++)
            {
                bool last = attempt == 7;
                string sendScript = sendTemplate.Replace("__ALLOW_ENTER__", last ? "true" : "false");
                string sendRaw = await view.CoreWebView2.ExecuteScriptAsync(sendScript);
                sendRes = DecodeResult(sendRaw);
                if (sendRes.StartsWith("SENT_", StringComparison.OrdinalIgnoreCase)) break;
                await Task.Delay(400);
            }
            return $"{displayName}: {sendRes} ({injectRes.Replace("INJECTED_", "")} chars)";
        }

        private static string DecodeResult(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw == "null")
                return "NULL_RESULT";
            try
            {
                return JsonSerializer.Deserialize<string>(raw) ?? raw.Trim('"');
            }
            catch
            {
                return raw.Trim('"');
            }
        }
    }
}
