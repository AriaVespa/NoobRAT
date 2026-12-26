namespace NoobRAT.Net
{
    public class ProcEntry
    {
        public int Pid { get; set; }
        public string Name { get; set; }
        public string Title { get; set; }
        public bool IsWindow { get; set; }

        public string KindText => IsWindow ? "窗口进程" : "后台进程";
    }
}
