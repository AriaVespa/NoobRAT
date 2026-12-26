using System;

namespace NoobRAT.Net
{
    public class FsEntry
    {
        public string Name { get; set; }
        public bool IsDir { get; set; }
        public long Size { get; set; }
        public DateTime Modified { get; set; }

        public string TypeText => IsDir ? "文件夹" : "文件";

        public string SizeText
        {
            get
            {
                if (IsDir) return "—";
                if (Size >= 1024 * 1024) return (Size / 1024.0 / 1024).ToString("0.0") + " MB";
                if (Size >= 1024) return (Size / 1024.0).ToString("0.0") + " KB";
                return Size + " B";
            }
        }
    }
}
