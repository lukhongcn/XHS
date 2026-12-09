
# PDAWorkFlow 实现说明

## 1. 功能目的

`PDAWorkFlow.aspx` 是一个由 JSON Profile 驱动的 Web Forms PDA 页面，用于完成以下流程：

```text
扫描 QRCode
    ↓
按 partno_id 查询 tb_partprocess
    ↓
筛选 ProcessId = QMZCPD、StatusId = Ready
    ↓
显示待判工序
    ↓
弹出“通过 / 重新检查 / 报废”
    ↓
更新工序资料
    ↓
重新读取并刷新页面
```

页面样式参考 `LabelBindingPDA.aspx`，但不复用标签绑定业务流程。

当前约定：扫描内容直接作为 `partno_id` 使用。如果实际 QRCode 是组合格式，需要后续增加 QRCode 解析算子。

## 2. 页面文件

页面文件：

```text
XHSWorkFlow/PDAWorkFlow.aspx
XHSWorkFlow/PDAWorkFlow.aspx.cs
XHSWorkFlow/PDAWorkFlow.aspx.designer.cs
```

页面继承：

```text
DefaultPDASub.Master
```

页面负责：

- 读取 URL 中的 `profile`；
- 加载 JSON Profile；
- 检查 PDA 登录状态和菜单权限；
- 接收扫码内容；
- 调用 `XHS.BLL.XHSPartPartProcess` 查询工序；
- 使用 GridView 显示结果；
- 根据 JSON 动态显示动作按钮；
- 校验动作并调用现有更新方法；
- 更新成功后重新查询资料。

## 3. 运行时服务类

JSON 运行时类已经放在服务层：

```text
XHS.Service/PDAWorkFlowJsonRuntime.cs
```

命名空间：

```csharp
XHS.service
```

主要入口：

```csharp
PdaWorkFlowDefinition definition =
    new PdaWorkFlowJsonRuntime().Load(profileId);

PdaActionDefinition action =
    runtime.ValidateAction(definition, actionCode);
```

运行时负责：

- 加载 Profile Catalog；
- 加载 Profile JSON；
- 加载算子 Registry；
- 校验 Profile、菜单 ID、权限和动作；
- 校验算子是否在服务器白名单；
- 防止 JSON 路径跳出 `Json/Pda` 目录；
- 不根据 JSON 反射执行任意类和方法。

## 4. JSON 文件位置

```text
XHSWorkFlow/Json/Pda/
├── Catalog/PdaProfileCatalog.json
├── Profiles/PartProcessDecisionPDA.json
└── Registry/PdaOperatorRegistry.json
```

### 4.1 Profile Catalog

文件：

```text
Json/Pda/Catalog/PdaProfileCatalog.json
```

当前配置：

```json
{
  "profiles": [
    {
      "profileId": "PART_PROCESS_DECISION",
      "menuId": "D01",
      "file": "Profiles/PartProcessDecisionPDA.json"
    }
  ]
}
```

`menuId` 用于权限检查，不从页面提交参数中读取，也不能由用户通过 URL 覆盖。

### 4.2 Profile

文件：

```text
Json/Pda/Profiles/PartProcessDecisionPDA.json
```

当前动作配置：

| 动作 | 目标状态 | 其它处理 |
|---|---|---|
| `PASS` | `Implementation` | 表示完成 |
| `RECHECK` | `Ready` | 保持重新检查状态 |
| `SCRAP` | `Rejected` | 设置 `isUnnormal = 1`，报废原因写入 `processComment` |

目标状态来自服务端 Profile 文件，页面不能自行提交目标状态。

### 4.3 Operator Registry

文件：

```text
Json/Pda/Registry/PdaOperatorRegistry.json
```

查询算子：

```text
partprocess.ready.read
    -> XHS.BLL.XHSPartPartProcess.GetBarcodePartProcess

partprocess.snapshot.read
    -> XHS.BLL.XHSPartPartProcess.GetBarcodePartProcess
```

动作算子统一登记到现有方法：

```text
partprocess.pass.execute
partprocess.recheck.execute
partprocess.scrap.execute
    -> ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit
```

页面实际执行动作时，会先重新读取完整的 `PartPartProcessInfo`，只取当前工序放入 `source`，再调用：

```csharp
ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit(source)
```

这样可以避免使用不完整对象覆盖数据库中的其它字段。

## 5. 工序查询

查询入口：

```csharp
new XHS.BLL.XHSPartPartProcess()
    .GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
        partNoId,
        "QMZCPD",
        "Ready");
```

查询条件：

```sql
where partno_id = @PartNoId
  and processid = @ProcessId
  and statusid = @StatusId
```

查询使用参数化 SQL。找到一条记录时才弹出动作框；找到零条或多条时，不执行更新。

相关文件：

```text
BLL/XHSPartPartProcess.cs
XHS.IDAL/IXHSPartPartProcess.cs
XHS.MSSQL/XHSPartPartProcess.cs
Model/XHSPartPartProcessInfo.cs
```

`XHSPartPartProcessInfo` 增加了 `ProcessNo` 属性，用于与旧的 `PartPartProcessInfo` 更新对象匹配。

## 6. 动作更新流程

动作执行前再次查询：

```text
partno_id + QMZCPD + Ready
```

然后从现有业务方法取得完整工序对象：

```csharp
new ModuleWorkFlow.BLL.PartPartProcess()
    .getListPartProcessInfo(moduleId, partNoId);
```

按以下条件匹配当前工序：

```text
PartNo_Id
ProcessNo
ProcessId = QMZCPD
StatusId = Ready
```

匹配成功后只将当前工序放入 `source`，调用：

```csharp
ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit(source)
```

如果动作执行前工序状态已经改变，页面不会继续更新，并提示用户重新扫描。

注意：现有 `UpdatePartProcessFromModifyEdit(source)` 不负责清除 `FactStartDate` 和 `FactEndDate`。因此当前“重新检查”只把状态保持为 `Ready`，不会伪造重新检查次数或时间。

## 7. 权限和菜单

当前 Profile 使用：

```text
menuId: D01
查询权限: PQUERY
写入权限: PEDIT
```

菜单记录的 URL 应配置为：

```text
PDAWorkFlow.aspx?profile=PART_PROCESS_DECISION
```

直接访问 URL：

```text
http://localhost/XHS/PDAWorkFlow.aspx?profile=PART_PROCESS_DECISION
```

前提是：

- `tb_menu` 存在 `D01` 菜单；
- 当前用户拥有 `D01` 的 `PQUERY`；
- 执行动作的用户拥有 `D01` 的 `PEDIT`；
- JSON 文件已经部署到网站目录。

## 8. 防御处理

以下情况不会执行写入：

- URL 缺少 `profile`；
- Profile 不存在；
- JSON 文件缺失或格式错误；
- JSON 路径越界；
- 菜单 ID 缺失；
- 用户没有查询权限；
- 用户没有写入权限；
- QRCode 为空；
- 找不到 `QMZCPD + Ready` 工序；
- 同一个 QRCode 匹配多条工序；
- 动作没有注册；
- 报废没有填写原因；
- 动作前工序状态已变化；
- 更新方法返回影响行数为零。

页面不会默认选择第一条记录，也不会默认执行“通过”。

## 9. 部署和测试

修改 Web Forms 页面、后台代码、服务层或 JSON 后，需要同步到：

```text
deploy/XHSWorkFlow/
```

至少包括：

```text
PDAWorkFlow.aspx
Json/Pda/Catalog/PdaProfileCatalog.json
Json/Pda/Profiles/PartProcessDecisionPDA.json
Json/Pda/Registry/PdaOperatorRegistry.json
bin/XHS.Service.dll
bin/XHSWorkFlow.dll
```

如果程序集发生变化，必须先完成项目构建，再同步程序集。

当前完整 WebForms 项目仍有既有编译错误：

```text
PLCResultList.aspx.cs 缺少 PLCResultInfo
XHS.BLL 中缺少 PLCResult
```

在这些错误修复前，不能认为 PDA 页面已经部署到测试站点，也不应执行 Playwright 页面测试。
