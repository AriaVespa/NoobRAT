using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace NoobRAT.Net
{
    /// <summary>
    /// 分组与备注的本地持久化：AES 加密后写入注册表 HKCU\Software\NoobRAT。
    /// </summary>
    internal static class ClientStore
    {
        private const string Secret = "NoobRAT123456NB666";
        private const string RegPath = "Software\\NoobRAT";
        private const string ValueName = "Data";

        public static string Group { get; private set; } = "";
        public static string Remark { get; private set; } = "";

        public static void Load()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RegPath, false))
                {
                    if (key == null) return;
                    var raw = key.GetValue(ValueName) as string;
                    if (string.IsNullOrEmpty(raw)) return;
                    var plain = Decrypt(Convert.FromBase64String(raw));
                    foreach (var line in plain.Split('\n'))
                    {
                        int i = line.IndexOf('=');
                        if (i < 0) continue;
                        var k = line.Substring(0, i).Trim();
                        var v = line.Substring(i + 1).Trim();
                        if (k == "Group") Group = v;
                        else if (k == "Remark") Remark = v;
                    }
                }
            }
            catch { }
        }

        public static void SetGroup(string group)
        {
            Group = group ?? "";
            Save();
        }

        public static void SetRemark(string remark)
        {
            Remark = remark ?? "";
            Save();
        }

        /// <summary>卸载时清理本地注册表存储。</summary>
        public static void Cleanup()
        {
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(RegPath, false);
            }
            catch { }
        }

        private static void Save()
        {
            try
            {
                var plain = "Group=" + Group + "\nRemark=" + Remark;
                var enc = Encrypt(Encoding.UTF8.GetBytes(plain));
                using (var key = Registry.CurrentUser.CreateSubKey(RegPath, true))
                    key.SetValue(ValueName, Convert.ToBase64String(enc));
            }
            catch { }
        }

        private static byte[] Key() => SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(Secret));
        private static byte[] IV() => MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(Secret));

        private static byte[] Encrypt(byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Key();
                aes.IV = IV();
                aes.Padding = PaddingMode.PKCS7;
                using (var ms = new MemoryStream())
                {
                    var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write);
                    cs.Write(data, 0, data.Length);
                    cs.FlushFinalBlock();
                    return ms.ToArray();
                }
            }
        }

        private static string Decrypt(byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Key();
                aes.IV = IV();
                aes.Padding = PaddingMode.PKCS7;
                using (var outMs = new MemoryStream())
                {
                    using (var inMs = new MemoryStream(data))
                    using (var cs = new CryptoStream(inMs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                        cs.CopyTo(outMs);
                    return Encoding.UTF8.GetString(outMs.ToArray());
                }
            }
        }
    }
}
