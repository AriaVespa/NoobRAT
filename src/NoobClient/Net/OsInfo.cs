using Microsoft.Win32;

namespace NoobRAT.Net
{
    internal static class OsInfo
    {
        /// <summary>返回 Windows 10 / Windows 11。</summary>
        public static string Detect()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key == null) return "Windows 10";
                    var raw = key.GetValue("CurrentBuildNumber") as string;
                    if (!int.TryParse(raw, out int build)) return "Windows 10";
                    return build >= 22000 ? "Windows 11" : "Windows 10";
                }
            }
            catch
            {
                return "Windows 10";
            }
        }
    }
}
