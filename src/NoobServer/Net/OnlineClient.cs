using System;
using System.Net.Security;
using System.Net.Sockets;

namespace NoobRAT.Net
{
    public class OnlineClient
    {
        public long Id { get; set; }
        public TcpClient Socket { get; set; }
        public SslStream Stream { get; set; }
        public string Host { get; set; }
        public string User { get; set; }
        public string Os { get; set; }
        public int Pid { get; set; }
        public string Ip { get; set; }
        public DateTime OnlineTime { get; set; }
        public string Group { get; set; } = "";
        public string Remark { get; set; } = "";
        public string Sec { get; set; } = "无";
        public string Priv { get; set; } = "普通";
    }
}
