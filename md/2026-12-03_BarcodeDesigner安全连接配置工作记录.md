# 2026-12-03 BarcodeDesigner 安全连接配置工作记录

## 一、目标

为 BarcodeDesigner 增加 Windows App 专用的数据库连接字符串读取和配置加密能力。

要求：

- 不改变旧项目在未配置开关时的行为；
- 明文和加密连接字符串都统一使用名称 `MsSQLConnString`；
- 只加密 `connectionStrings` 节，不加密整个 `appSettings`；
- 不把数据库连接密码写入新的业务代码或日志。

## 二、已完成修改

### 1. 新增连接字符串工具

新增文件：

- `Utility/BarcodeDesignerConnectionStringUtil.cs`

主要方法：

```csharp
GetConnectionString()
ProtectConnectionStrings(string executablePath)
SetAndProtectConnectionString(string executablePath, string connectionString)
```

读取逻辑：

1. `UseSecurityConnectionString=true`：读取加密的
   `connectionStrings/MsSQLConnString`；
2. 未配置或为 `false`：继续读取旧的
   `appSettings/MsSQLConnString`；
3. 已启用安全模式但缺少加密连接字符串：直接抛出配置错误，不回退到旧密码。

`SetAndProtectConnectionString` 使用 `DataProtectionConfigurationProvider` 保护目标 exe.config 的 `connectionStrings` 节，并自动将安全开关设置为 `true`。

### 2. 修改共享连接入口

已修改：

- `Utility/util.cs`
- `business/util.cs`

只调整了 `ReadConnectionStr()` 和 `WriteConnectionStr()`，让 BarcodeDesigner 使用新的连接选择逻辑。未修改业务 SQL 和其它业务方法。

### 3. 修改项目配置

已修改：

- `Utility/Utility.csproj`
- `BarcodeDesigner_Codex_Project/App.config`

当前配置为兼容模式：

```xml
<add key="UseSecurityConnectionString" value="false" />
```

并预留：

```xml
<connectionStrings>
  <add name="MsSQLConnString"
       connectionString="__SET_AND_PROTECT_ON_TARGET__"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

当前仍使用旧的 `appSettings/MsSQLConnString`，尚未在开发配置中启用加密连接。

## 三、编译验证

已通过：

- `Utility` 项目
- `business` 项目
- `XHS.BLL` 项目
- `BarcodeDesigner_Codex_Project`

BarcodeDesigner 输出文件：

```text
BarcodeDesigner_Codex_Project/bin/Debug/欣旺达标签打印.exe
```

编译结果为 0 个错误；现有项目中仍有若干历史警告。

构建过程中已更新：

```text
XHSWorkFlow/bin/Utility.dll
```

## 四、明天继续的步骤

### 1. 创建或接入配置初始化入口

在安装程序或独立配置工具中调用：

```csharp
BarcodeDesignerConnectionStringUtil.SetAndProtectConnectionString(
    exePath,
    connectionString);
```

其中 `exePath` 应指向实际安装目录中的：

```text
欣旺达标签打印.exe
```

方法会修改对应的：

```text
欣旺达标签打印.exe.config
```

然后自动：

- 写入 `connectionStrings/MsSQLConnString`；
- 加密 `connectionStrings` 节；
- 将 `UseSecurityConnectionString` 设置为 `true`。

### 2. 使用最小权限账号

不要继续使用 `sa`。应先创建 BarcodeDesigner 专用 SQL 登录账号，只授予：

- 用户登录查询权限；
- 零件主数据查询权限；
- 打印记录查询和新增权限；
- 零件工序新增及必要查询权限。

### 3. 现场验证

启用加密后验证：

- 用户登录；
- 客户和零件下拉列表；
- 序列号读取；
- 条码生成；
- 工序生成；
- ZPL 生成和打印；
- `tb_PrintRecord` 打印记录保存。

## 五、注意事项

- `UseSecurityConnectionString` 缺失时按 `false` 处理，旧 Web 项目不会因缺少该配置而中断。
- `UseSecurityConnectionString=true` 后，程序只读取加密的 `connectionStrings/MsSQLConnString`。
- DPAPI 加密结果通常绑定目标 Windows 机器，不能简单把一台机器的加密配置复制到另一台机器。
- 当前源码中的旧 `appSettings/MsSQLConnString` 仍然保留，安全模式正式启用并验证后，应清理明文密码并更换原 `sa` 密码。
- 这次没有修改 `XHSWorkFlow` 页面、Web.config 或其它业务页面。

## 六、2026-12-04 继续工作：接入安装配置初始化

已调整：

- `Installer/install.ps1`
  - 安装/升级时将连接字符串写入 `connectionStrings/MsSQLConnString`。
  - 使用目标 Windows 机器的 `DataProtectionConfigurationProvider` 加密 `connectionStrings` 节。
  - 设置 `UseSecurityConnectionString=true`。
  - 安全模式启用后删除旧的 `appSettings/MsSQLConnString` 明文项。
  - 升级时不再把模板中的 `UseSecurityConnectionString=false` 覆盖回目标配置。
  - 兼容旧版本曾经加密 `appSettings` 的安装目录，迁移后不再重新加密整个 `appSettings` 节。
- `Installer/README.md`
  - 更新安装后的配置检查项和 DPAPI 说明，明确只加密 `connectionStrings` 节。

验证：

- 使用临时配置文件执行安装配置迁移测试：通过。
- 使用旧版已加密 `appSettings` 的临时配置执行升级迁移测试：通过。
- 验证结果：`connectionStrings` 已保护、安全开关为 `true`、旧明文连接项已移除。
- `BarcodeDesigner_Codex_Project` Debug 构建：0 个警告，0 个错误。

当前下一步仍是现场验证和数据库最小权限账号迁移；这需要确定专用 SQL 登录名、密码以及实际需要的表/存储过程权限，暂未直接修改数据库。

## 七、2026-12-04 改为 JSON 首次运行自动加密

根据后续讨论，桌面程序不再依赖运行时修改 `欣旺达标签打印.exe.config`。

已调整：

- 新增 `BarcodeDesigner_Codex_Project/Config/BarcodeDesignerConnection.json`。
  - 初始模板为 `Encrypted=false`，连接字符串为空。
  - 首次运行时，如果 JSON 为空，则从旧配置迁移连接字符串；如果 JSON 已填写明文，则直接加密。
  - 加密后使用 `DataContractJsonSerializer` 写回 JSON，连接字符串使用本机 DPAPI 保护。
- `Utility/BarcodeDesignerConnectionStringUtil.cs`
  - 优先读取 JSON。
  - 已加密 JSON 直接解密。
  - JSON 不存在时兼容旧的 `App.config`/`Web.config` 读取方式。
  - 不再自动修改 `App.config`。
- `Utility/Utility.csproj`
  - 增加 JSON 序列化和 DPAPI 所需的框架引用。
- `BarcodeDesigner_Codex_Project/BarcodeDesigner.csproj`
  - 将新的 JSON 配置复制到输出目录。
- `Installer/install.ps1`、`Installer/README.md`
  - 安装程序不再写入或加密 exe.config，改为保留 JSON 配置。

保持不变：

- `BLL/DeliveryUploadRecord.cs`
- `BLL/PackingOperationService.cs`
- `BLL/PackingRecord.cs`

这三个类继续按 Web 项目的既有方式读取 `web.config`。

验证：

- `Utility` 项目构建通过：0 错误，4 个既有警告。
- JSON 首次加密和二次解密临时测试通过。

## 八、2026-12-04 接入 BarcodeDesigner 登录

已新增并调整：

- `BarcodeDesigner_Codex_Project/BarcodeDesignerLoginService.cs`
  - 登录直接读取 `Config/BarcodeDesignerConnection.json` 解密后的连接字符串。
  - 直接查询 `tb_user`、`tb_private`、`tb_privatedepartment`，不再通过旧版 `ModuleWorkFlow.BLL.User/Private` 读取桌面程序的 `App.config`。
  - 保留管理员、离职账号和菜单权限判断。
- `BarcodeDesigner_Codex_Project/LoginForm.cs`
  - 改为调用新的登录服务。
  - 客户选择、客户 JSON 路径和登录信息保存逻辑保持不变。
- `BarcodeDesigner_Codex_Project/Config/BarcodeDesignerConnection.json`
  - 放置桌面程序专用数据库连接配置。
  - 首次运行时自动加密并回写；后续运行直接解密使用。
- `BarcodeDesigner_Codex_Project/BarcodeDesigner.csproj`
  - 将新增登录服务和连接配置加入项目及输出目录。

保持不变：

- `Config/XWD` 和 `Config/SAIC` 下两个客户各自的业务 JSON 未被本次连接配置改动。
- Web 项目中原来读取 `web.config` 的三个 BLL 类未修改。
- `App.config` 仍保留为旧配置兼容回退来源，但 BarcodeDesigner 登录优先使用新的 JSON 配置。

验证：

- `Utility` 构建通过：0 个警告，0 个错误。
- `BarcodeDesigner_Codex_Project` 构建通过：0 个警告，0 个错误。
- 当前工作机无法连通现场数据库，因此未在本机完成真实账号登录验证；需在能访问数据库服务器的机器上输入 `XWDDY` 验证。
