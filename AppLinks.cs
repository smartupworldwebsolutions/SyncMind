namespace SyncMind
{
    /// <summary>Developer details shown in the About window. Change them here only.</summary>
    public static class AppLinks
    {
        public const string DeveloperName = "Smartupworld";
        public const string Website = "https://smartupworld.com";
        public const string DeveloperPage = "https://smartupworld.com/syncmind";
        public const string PrivacyPolicy = "https://smartupworld.com/syncmind-privacy-policy/";
        public const string Email = "admin@smartupworld.com";

        public static void Open(string target)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = target, UseShellExecute = true }); }
            catch { }
        }
    }
}
