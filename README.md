# NoobRAT

基于 .NET Framework 4.8 / Visual Studio 2022 的远程管理三件套：**服务端（NoobServer）+ 编译台（NoobBuilder）+ 客户端（NoobClient）**。服务端监听并控制客户端，编译台负责打包指定架构与选项的客户端，客户端上线后按 1 秒心跳维持连接。

> 仅用于本机测试与授权环境的运维练习。请勿在未获授权的设备上部署或使用。

---

## 1. 环境要求

- Windows 10 / 11（x64）
- Visual Studio 2022（.NET Framework 4.8 开发包）
- 解决方案：`NoobRAT.sln`，配置 `Release|x64`

## 2. 目录结构

```
NoobRAT/
├── NoobRAT.sln                  # VS2022 解决方案
├── README.md
├── done/                        # 编译台产物输出目录
│   ├── NoobBuilder.exe          # 编译台
└── src/
    ├── NoobServer/              # 服务端 WPF 工程
    │   ├── Net/                 # 服务端核心：监听、报文、客户端对象
    │   ├── MainWindow.xaml(.cs) # 主界面 / 分组 / 列表 / 右键菜单
    │   ├── ScreenWindow.*        # 远程屏幕 / 后台桌面窗口
    │   ├── FileManagerWindow.*   # 文件管理
    │   ├── ProcessManagerWindow.*# 进程管理
    │   ├── RegistryWindow.*      # 注册表管理
    │   ├── TaskManagerWindow.*   # 计划任务
    │   ├── SettingsWindow.*      # 设置面板
    │   └── cert/server.pfx       # 服务端 mTLS 证书（嵌入资源）
    ├── NoobBuilder/             # 编译台 WinForms 工程
    │   └── Program.cs            # UI、客户端打包、证书更换
    └── NoobClient/              # 客户端 WinExe 工程
        ├── Program.cs            # 入口：反沙箱 → 单实例互斥锁 → 运行
        ├── Config.cs             # 服务端 IP / 端口占位（编译前替换）
        ├── Net/
        │   ├── ClientCore.cs    # 连接、心跳、指令分发、各功能实现
        │   ├── ClientStore.cs    # 分组/备注注册表加密存储
        │   ├── AntiSandbox.cs    # 反沙箱评分（条件编译 ANTISANDBOX）
        │   ├── OsInfo.cs         # 系统版本识别
        │   └── Message.cs        # 报文收发
        └── cert/client.pfx       # 客户端 mTLS 证书（嵌入资源）
```

## 3. 快速编译

### 方式一：VS2022 打开解决方案

打开 `NoobRAT.sln`，配置选 `Release|x64`，生成解决方案即可产出：

- 服务端：`src\NoobServer\bin\x64\Release\NoobServer.exe`
- 编译台：`done\NoobBuilder.exe`
- 客户端：`src\NoobClient\bin\x64\Release\NoobClient.exe`

### 方式二：编译台打包客户端

运行 `done\NoobBuilder.exe`：

1. 选择目标：**编译服务端** 或 **编译客户端**；
2. 客户端选择架构：**x64 / x86**；
3. 填写服务端 IP、端口、成品名；
4. 勾选选项后点「开始编译」，成品自动移动到 `done\` 目录。

## 4. 编译台选项

| 选项 | 说明 |
|---|---|
| 编译服务端 | 输出 `NoobServer`（不区分架构） |
| 编译客户端 | 按指定架构输出客户端，文件名后追加 `_x64` / `_x86` |
| 调试模式 | 勾选编入 `DEBUG`，客户端显示 cmd 控制台；不勾选静默运行 |
| 反沙箱检测 | 勾选编入 `ANTISANDBOX`，启动时执行环境评分；不勾选整段代码被剔除 |
| 公网 IP | 后台请求公网接口，自动回填本机出口公网 IP |
| 局域网 IP | 自动取首个非回环 IPv4 回填 |
| 本地回连 | 直接填入 `127.0.0.1` |
| 一键更换证书 | 重新生成一对 10 年有效期 mTLS 证书并同步两端指纹，需重新编译服务端与客户端 |

## 5. 服务端功能

- **监听管理**：默认端口 `888`，可在设置中修改；默认启动监听，可随时停止/重启监听，日志可清空。
- **客户端列表**：ID、主机名、用户、权限、系统、安全软件、IP、备注、上线时间；选中项蓝色描边，无渐变填充。
- **分组与备注**：左侧分组列表（「全部」展示所有客户端，不可删除），支持创建/删除分组、设置分组、设置备注；分组持久化到 `ServerConfig.ini`。
- **右键功能**：
  - 查看屏幕、查看桌面（后台壁纸 + 图标层，不含前台窗口）
  - 文件管理（浏览/上传/下载/运行/删除/重命名/选磁盘）
  - 进程管理（窗口进程 / 后台进程、停止进程）
  - 注册表管理（浏览/添加/删除/修改）
  - 计划任务查看
  - 设置分组、设置备注
  - 添加 Defender 排除项（非管理员权限先弹窗提示可能失败）
  - 通讯管理：下线客户端（退出进程保留 exe）、重启客户端、删除客户端（退出进程并删除 exe）
  - 电源管理：关机、重启、注销、锁屏
- **设置持久化**：`done\ServerConfig.ini`，字段 `Port=`、`Theme=`、`Groups=`；缺文件时默认端口 888、亮色主题。

## 6. 客户端行为

- **上线**：TLS 握手成功后发送 `HELLO` 报文，携带主机名、用户名、系统、PID、分组、备注、安全软件、当前权限。
- **心跳**：连接保持期间每 1 秒发送一次 `PING`；断线后等待 10 秒自动重连。
- **单实例**：通过命名互斥锁保证同一权限级别只运行一个实例；新实例检测到已有实例直接退出，保留旧实例。
- **本地存储**：分组与备注经 AES（PKCS7）加密后写入 `HKCU\Software\NoobRAT`（值名 `Data`）；删除客户端时清理该注册表项。
- **权限识别**：通过当前进程令牌判断管理员 / 普通用户，上线时上报。
- **反沙箱评分**（仅 `ANTISANDBOX` 编译）：命中进程、BIOS 指纹、注册表强键、CPU、内存、磁盘等项累加分数，总分 ≥ 10 判定虚拟/分析环境，等待 3 秒后退出。

## 7. 通信协议

### 7.1 报文帧格式

```
[int32 总长度][int32 头长度][UTF-8 报文头][int32 负载长度][负载]
```

### 7.2 HELLO 字段（以 `|` 分隔）

```
HELLO|主机名|用户名|系统|PID|分组|备注|安全软件|权限
```

### 7.3 服务端 → 客户端指令

| 指令 | 作用 |
|---|---|
| `EXIT` | 退出进程，保留 exe |
| `RESTART` | 退出后重新运行自身 |
| `RECONNECT` | 断开当前连接，等待重连 |
| `DELETE` | 退出进程并删除自身 exe、清理注册表 |
| `SHUTDOWN` / `REBOOT` / `LOGOFF` / `LOCK` | 关机 / 重启 / 注销 / 锁屏 |
| `SETGROUP|<组名>` | 更新分组并加密写回注册表 |
| `SETREMARK|<备注>` | 更新备注并加密写回注册表 |
| `PROCS` | 回传进程列表（窗口 / 后台） |
| `KILL|<PID>` | 结束指定进程 |
| `REGKEYS|<hive>\|<path>` | 回传注册表子键 |
| `REGVALS|<hive>\|<path>` | 回传注册表值 |
| `REGADD|...` / `REGNEWKEY|...` / `REGDELKEY|...` / `REGDELVAL|...` | 注册表添加 / 新建键 / 删除键 / 删除值 |
| `TASKS` | 回传计划任务列表 |
| `AUTOREG|...` | 写入 RUN 注册表自启动 |
| `AUTOTASK|...` | 创建计划任务自启动 |
| `DRIVES` | 回传可用磁盘列表 |
| `SCREENS` | 回传显示器列表 |
| `SCREEN[|<序号>]` | 请求屏幕画面（指定显示器） |
| `DESKTOP|<序号>` | 请求后台桌面画面 |
| `LIST|<路径>` | 浏览目录 |
| `DOWNLOAD|<路径>` | 下载文件 |
| `UPLOAD|<远程路径>` | 上传文件 |
| `RUN|<路径>` | 运行指定文件 |
| `DEL|<路径>` | 删除文件 / 文件夹 |
| `RENAME|<旧路径>\|<新路径>` | 重命名 |
| `DEFEXCL` | 将自身 exe 加入 Defender 排除路径，结果回传 `DEFEXCL_OK` / `DEFEXCL_ERR` |

## 8. 证书与加密

- 通信采用 **mTLS 双向认证**：服务端与客户端握手时互相校验证书，两端各固定对方证书指纹。
- 证书以嵌入资源方式打包进程序集：`server.pfx` / `client.pfx`，口令一致；更换证书后需重新编译两端。
- 客户端本地分组/备注使用 AES-CBC/PKCS7 加密，密钥与 IV 由固定口令派生（SHA256 密钥 / MD5 IV）。

## 9. 产物与调试约定

- 客户端源码 `Config.cs` 中 `ServerIp = "__SERVER_IP__"` 为占位值，编译台打包前替换；不要手动提交真实 IP。
- 调试模式显示控制台；发布使用静默模式（`CREATE_NO_WINDOW` / 隐藏窗口）。
- 服务端异常会在程序目录写入 `crash.log`。
- 测试结束后注意清理：`HKCU\Software\NoobRAT` 注册表项、临时 bat/脚本与 `done\` 下的临时客户端成品。
