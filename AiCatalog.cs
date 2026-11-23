using System.Collections.Generic;

namespace OmniAIHub
{
    /// <summary>One AI website the user can add with a single click.</summary>
    public record CatalogAi(string Name, string Url, string Category, string Note = "");

    public static class AiCatalog
    {
        public const string Chat = "Chat assistants", Research = "Research & study", Code = "Coding & apps", Image = "Images & design", Media = "Video, music & voice", More = "Other tools";

        public static readonly string[] Categories = { Chat, Research, Code, Image, Media, More };

        public static readonly List<CatalogAi> All = new()
        {
            // Chat assistants (Sync and Broadcast work best here)
            new("ChatGPT", "https://chatgpt.com", Chat),
            new("Claude", "https://claude.ai", Chat),
            new("Gemini", "https://gemini.google.com/app", Chat),
            new("Microsoft Copilot", "https://copilot.microsoft.com", Chat),
            new("Grok", "https://grok.com/chat", Chat),
            new("Meta AI", "https://www.meta.ai", Chat),
            new("DeepSeek", "https://chat.deepseek.com", Chat),
            new("Qwen", "https://chat.qwen.ai", Chat),
            new("Kimi", "https://www.kimi.com", Chat),
            new("Mistral Le Chat", "https://chat.mistral.ai", Chat),
            new("Perplexity", "https://www.perplexity.ai", Chat),
            new("Z.ai (GLM)", "https://chat.z.ai", Chat),
            new("MiniMax", "https://chat.minimax.io", Chat),
            new("Doubao", "https://www.doubao.com/chat", Chat),
            new("ERNIE (Baidu)", "https://yiyan.baidu.com", Chat),
            new("Poe", "https://poe.com", Chat),
            new("You.com", "https://you.com", Chat),
            new("Pi", "https://pi.ai", Chat),
            new("HuggingChat", "https://huggingface.co/chat", Chat),
            new("DuckDuckGo AI Chat", "https://duck.ai", Chat),
            new("Venice", "https://venice.ai", Chat),
            new("Lumo (Proton)", "https://lumo.proton.me", Chat),
            new("Cohere Coral", "https://coral.cohere.com", Chat),
            new("Character.AI", "https://character.ai", Chat),
            new("DeepAI", "https://deepai.org/chat", Chat),

            // Research & study
            new("NotebookLM", "https://notebooklm.google.com", Research),
            new("Google AI Studio", "https://aistudio.google.com", Research),
            new("Genspark", "https://www.genspark.ai", Research),
            new("Manus", "https://manus.im", Research),
            new("Felo", "https://felo.ai", Research),
            new("Consensus", "https://consensus.app", Research),
            new("Elicit", "https://elicit.com", Research),
            new("Phind", "https://www.phind.com", Research),
            new("Gamma (slides)", "https://gamma.app", Research),
            new("DeepL Translator", "https://www.deepl.com/translator", Research),

            // Coding & apps
            new("GitHub Copilot Chat", "https://github.com/copilot", Code),
            new("v0", "https://v0.dev", Code),
            new("Bolt", "https://bolt.new", Code),
            new("Lovable", "https://lovable.dev", Code),
            new("Replit", "https://replit.com", Code),
            new("Blackbox AI", "https://www.blackbox.ai", Code),

            // Images & design
            new("Midjourney", "https://www.midjourney.com", Image),
            new("Leonardo", "https://app.leonardo.ai", Image),
            new("Ideogram", "https://ideogram.ai", Image),
            new("Adobe Firefly", "https://firefly.adobe.com", Image),
            new("Microsoft Designer", "https://designer.microsoft.com", Image),
            new("Bing Image Creator", "https://www.bing.com/images/create", Image),
            new("Krea", "https://www.krea.ai", Image),
            new("Playground", "https://playground.com", Image),
            new("Canva", "https://www.canva.com", Image),

            // Video, music & voice
            new("Sora", "https://sora.com", Media),
            new("Runway", "https://app.runwayml.com", Media),
            new("Kling", "https://klingai.com", Media),
            new("Pika", "https://pika.art", Media),
            new("Luma Dream Machine", "https://lumalabs.ai/dream-machine", Media),
            new("HeyGen", "https://app.heygen.com", Media),
            new("Suno", "https://suno.com", Media),
            new("Udio", "https://www.udio.com", Media),
            new("ElevenLabs", "https://elevenlabs.io", Media),
        };
    }
}
