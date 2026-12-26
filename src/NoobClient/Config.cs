namespace NoobRAT
{
    /// <summary>
    /// 编译台会在编译前替换 __SERVER_IP__ 与端口占位值。
    /// </summary>
    internal static class Config
    {
        public const string ServerIp = "__SERVER_IP__";
        public const int ServerPort = 888;
    }
}
