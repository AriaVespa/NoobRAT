using System;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace NoobRAT.Net
{
    /// <summary>
    /// 报文格式：[int32 总长][int32 头长度][UTF8 头][int32 负载长度][负载]
    /// 头格式：命令|参数1|参数2 ...
    /// </summary>
    public static class Message
    {
        public static void Send(TcpClient client, string header, byte[] payload) =>
            Send(client.GetStream(), header, payload);

        public static void Receive(TcpClient client, out string header, out byte[] payload) =>
            Receive(client.GetStream(), out header, out payload);

        public static void Send(Stream stream, string header, byte[] payload)
        {
            if (payload == null) payload = new byte[0];
            byte[] hdr = Encoding.UTF8.GetBytes(header);

            using (var ms = new MemoryStream())
            {
                var bw = new BinaryWriter(ms);
                bw.Write(hdr.Length);
                bw.Write(hdr);
                bw.Write(payload.Length);
                bw.Write(payload);
                bw.Flush();
                byte[] raw = ms.ToArray();

                stream.Write(BitConverter.GetBytes(raw.Length), 0, 4);
                stream.Write(raw, 0, raw.Length);
                stream.Flush();
            }
        }

        public static void Receive(Stream stream, out string header, out byte[] payload)
        {
            byte[] lenBuf = ReadExact(stream, 4);
            int total = BitConverter.ToInt32(lenBuf, 0);
            byte[] body = ReadExact(stream, total);

            using (var ms = new MemoryStream(body))
            {
                var br = new BinaryReader(ms);
                int hdrLen = br.ReadInt32();
                header = Encoding.UTF8.GetString(br.ReadBytes(hdrLen));
                int payLen = br.ReadInt32();
                payload = br.ReadBytes(payLen);
            }
        }

        private static byte[] ReadExact(Stream s, int n)
        {
            var buf = new byte[n];
            int off = 0;
            while (off < n)
            {
                int r = s.Read(buf, off, n - off);
                if (r <= 0) throw new IOException("连接已关闭");
                off += r;
            }
            return buf;
        }
    }
}
