namespace OmniAIHub
{
    public static class AppLinks
    {
        public const string DeveloperPage = "https://smartupworld.com/omni-ai-hub";
        public const string PrivacyPolicy = "https://smartupworld.com/omni-ai-hub/privacy-policy";

        public static void Open(string target)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = target, UseShellExecute = true }); }
            catch { }
        }
    }
}
