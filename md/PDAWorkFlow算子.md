# PDAWorkFlow 算子说明

## 1. 目标

新增一个通用 Web Forms PDA 页面：

```text
PDAWorkFlow.aspx
    ↓
扫描 QRCode
    ↓
解析 QRCode 业务键
    ↓
查询 tb_partprocess
    ↓
筛选 ProcessId = QMZCPD、StatusId = Ready 的工序
    ↓
弹出动作选择框
    ↓
通过 / 重新检查 / 报废
    ↓
重新读取 tb_partprocess 并刷新页面
```

本页面不复用 `LabelBindingPDA.aspx` 的业务流程，只复用 PDA 页面风格、登录方式和扫码输入交互方式。

## 2. 页面和 JSON 文件

页面只有一个：

```text
XHSWorkFlow/PDAWorkFlow.aspx
```

JSON 文件统一放在：

```text
XHSWorkFlow/Json/Pda/
├── Catalog/PdaProfileCatalog.json
├── Profiles/PartProcessDecisionPDA.json
├── Registry/PdaOperatorRegistry.json
└── Schema/PdaProfile.schema.json
```

部署测试时只同步本次涉及的 JSON 和页面文件到：

```text
deploy/XHSWorkFlow/Json/Pda/
deploy/XHSWorkFlow/PDAWorkFlow.aspx
```

页面通过 URL 的 `profile` 参数选择 JSON：

```text
PDAWorkFlow.aspx?profile=PART_PROCESS_DECISION
```

没有 `profile`、Profile 不存在、JSON 缺失或 JSON 无法解析时，页面必须停止业务处理并显示配置错误，不得默认加载第一个 JSON。

## 3. Profile 与菜单

`Catalog/PdaProfileCatalog.json` 负责将 Profile、菜单 ID 和 JSON 文件绑定：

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

菜单记录保存在 `tb_menu`，`url` 使用：

```text
PDAWorkFlow.aspx?profile=PART_PROCESS_DECISION
```

页面加载顺序：

```text
Request.QueryString["profile"]
    ↓
PdaProfileCatalog.Resolve(profile)
    ↓
取得 menuId = D01
    ↓
Private.checkPrivate(this, "D01", "PQUERY")
    ↓
读取对应 Profile JSON
```

`menuId` 是权限标识，不作为用户提交的可信业务参数。页面每次执行写入动作时，还要重新检查该菜单的 `PEDIT` 权限。

## 4. 算子总表

| 算子 ID | 类型 | 输入 | 输出 | 说明 |
|---|---|---|---|---|
| `label.qrcode.resolve` | 读取 | 原始 QRCode | `ModuleId`、`PartNo_Id`、可选 `ProcessOrder` | 由现有二维码规则解析；具体 QRCode 格式未确认前，不在页面硬编码 |
| `partprocess.ready.read` | 读取 | `ModuleId`、`PartNo_Id` | `tb_partprocess` 工序资料 | 固定筛选 `ProcessId = QMZCPD`、`StatusId = Ready` |
| `partprocess.action-options.resolve` | Binding | 当前工序资料、用户权限 | 可用动作列表 | 决定页面弹框显示哪些动作 |
| `partprocess.pass.execute` | 写入 | 工序业务键、操作人、输入 | 更新结果 | “通过”的目标状态和字段待确认 |
| `partprocess.recheck.execute` | 写入 | 工序业务键、操作人、输入 | 更新结果 | “重新检查”的目标状态和字段待确认 |
| `partprocess.scrap.execute` | 写入 | 工序业务键、操作人、报废原因 | 更新结果 | 可能涉及 `isUnnormal`、报废原因、状态及关联资料，不能只更新一个状态字段 |
| `partprocess.action.audit.write` | 写入 | 动作前后快照、操作人、动作 | 审计结果 | 记录 Profile、MenuId、动作、原状态、新状态和原因 |
| `partprocess.snapshot.read` | 读取 | 工序业务键 | 最新工序状态 | 动作成功后重新读取，不能直接使用内存中的旧对象刷新页面 |

### 4.1 已有类绑定

`partprocess.ready.read` 不需要重新写 SQL 算子，直接调用现有类：

```text
PdaOperatorRegistry
    -> XHS.BLL.XHSPartPartProcess.GetBarcodePartProcess(
           partNoId,
           "QMZCPD",
           "Ready")
    -> XHS.MSSQL.XHSPartPartProcess.GetBarcodePartProcess
    -> _getBarcodePartProcessInfo
```

对应文件：

```text
BLL/XHSPartPartProcess.cs
XHS.IDAL/IXHSPartPartProcess.cs
XHS.MSSQL/XHSPartPartProcess.cs
Model/XHSPartPartProcessInfo.cs
```

该查询已经按 `partno_id + processid + statusid` 参数化查询，并且返回空值时表示没有可处理记录。需要显示完整工序资料时，再调用 `GetPartProcessesByPartNoIdAndProcessIdAndStatusId`。

### 4.2 算子注册建议

`PdaOperatorRegistry` 只允许注册白名单算子，不允许根据 JSON 直接反射执行任意方法：

```text
partprocess.ready.read
    -> XHSPartPartProcess.GetBarcodePartProcess

partprocess.snapshot.read
    -> XHSPartPartProcess.GetBarcodePartProcess

partprocess.pass.execute
    -> ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit

partprocess.recheck.execute
    -> ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit

partprocess.scrap.execute
    -> ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit
```

三个写入算子可以共用一个业务入口，但动作代码必须由服务器端白名单校验，不能相信页面传回的目标状态。

### 4.3 当前运行时类

当前已加入 Web Forms 项目：

```text
XHS.Service/PDAWorkFlowJsonRuntime.cs
```

主要入口：

```csharp
PdaWorkFlowDefinition definition =
    new PdaWorkFlowJsonRuntime().Load(profileId);

PdaActionDefinition action =
    runtime.ValidateAction(definition, actionCode);
```

运行时会完成以下校验：

- `profileId` 必须存在于 Catalog；
- Catalog 的 Profile 文件路径必须位于 `Json/Pda` 目录内；
- Profile 的 `profileId`、菜单 ID、权限和动作定义必须完整；
- 动作的 `operatorId` 必须在 Registry 注册；
- 算子 ID 必须在服务器端白名单内；
- 不根据 JSON 反射执行任意类或任意方法。

三个写入算子统一登记到现有的 `ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit(List<PartPartProcessInfo> source)`。页面执行写入前会重新查询当前 `QMZCPD + Ready` 记录，再使用完整的旧工序对象作为 `source`，避免把缺省字段覆盖到数据库。

## 5. `tb_partprocess` 查询规则

业务条件固定为：

```text
ProcessId = QMZCPD
StatusId  = Ready
```

查询条件必须使用参数化 SQL：

```sql
select
    moduleid,
    partno,
    partno_id,
    processid,
    processno,
    processorder,
    statusid,
    factstartdate,
    factenddate,
    isUnnormal,
    unNormalReasonsId,
    processComment,
    processMachineid
from tb_partprocess
where moduleid = @ModuleId
  and partno_id = @PartNo_Id
  and processid = @ProcessId
  and statusid = @StatusId
order by processorder
```

MSSQL 层遵循项目规范：公开查询方法只组装 SQL 和 `SqlParameter[]`，由私有 `_get...` 方法执行查询并将 `DataRow` 转换为 Model。

如果同一个 QRCode 匹配到 0 条记录，页面提示“未找到可处理的 QMZCPD 待判工序”。

如果匹配到多条记录，页面不自动选择，必须显示待处理列表或提示联系管理员确认，避免误更新。

## 6. 页面 UI JSON

`Profiles/PartProcessDecisionPDA.json` 示例结构：

```json
{
  "profileId": "PART_PROCESS_DECISION",
  "pageTitle": "工序质量判定 PDA",
  "permission": {
    "read": "PQUERY",
    "write": "PEDIT"
  },
  "ui": {
    "scanInput": {
      "id": "txtQRCode",
      "title": "扫描 QRCode",
      "command": "SCAN"
    },
    "processGrid": {
      "source": "view.readyPartProcesses",
      "columns": [
        { "field": "PartNo_Id", "title": "零件号" },
        { "field": "ProcessId", "title": "工序" },
        { "field": "ProcessOrder", "title": "工序顺序" },
        { "field": "StatusId", "title": "状态" }
      ]
    },
    "actionDialog": {
      "title": "请选择处理动作",
      "actions": [
        {
          "code": "PASS",
          "text": "通过",
          "operatorId": "partprocess.pass.execute"
        },
        {
          "code": "RECHECK",
          "text": "重新检查",
          "operatorId": "partprocess.recheck.execute"
        },
        {
          "code": "SCRAP",
          "text": "报废",
          "operatorId": "partprocess.scrap.execute",
          "requires": ["scrapReason"]
        }
      ]
    }
  }
}
```

页面固定使用 `DefaultPDASub.Master` 的 PDA 登录和扫码风格，但扫描框、提示文字、表格列和动作名称由 JSON 生成。

## 7. 动作处理规则

用户选择动作后，服务器端必须接收：

```text
ProfileId
MenuId
ActionCode
ModuleId
PartNo_Id
ProcessNo 或 ProcessOrder
操作人
动作输入
```

服务器端不能相信页面传回的 `StatusId`。执行动作前必须重新查询：

```text
ModuleId + PartNo_Id + ProcessId + ProcessOrder
```

并确认当前资料仍然满足：

```text
ProcessId = QMZCPD
StatusId  = Ready
```

如果状态已被其他用户修改，动作失败并提示用户重新扫描。

## 8. 三个动作的当前映射

当前 Profile 已按现有状态定义配置动作目标，后续如果业务确认不同，只修改 Profile 并同步调整更新字段：

### 8.1 通过

当前目标 `StatusId` 为 `Implementation`（完成）。页面只更新当前工序，不自动修改下一道工序，也不自动写报工记录。

### 8.2 重新检查

当前目标 `StatusId` 保持为 `Ready`。现有 `UpdatePartProcessFromModifyEdit(source)` 不负责清除 `FactStartDate`、`FactEndDate`，因此本次重新检查只重新确认状态，不伪造重新检查次数。

### 8.3 报废

当前目标 `StatusId` 为 `Rejected`，并设置 `isUnnormal = 1`；报废原因写入 `processComment`。本次不创建新的报废零件号，也不自动同步数量、QRCode 或后续工序。

报废不能只写成：

```sql
update tb_partprocess set statusid = 'Scrap'
```

必须由独立事务算子执行，并保存动作审计。

## 9. 防御性处理

以下情况全部失败关闭：

- URL 没有 `profile`；
- Profile 不存在；
- JSON 文件不存在或格式错误；
- Profile 的 `menuId` 不存在；
- 用户没有 `PQUERY`；
- 用户没有 `PEDIT`；
- QRCode 解析不到业务键；
- 找不到 `QMZCPD + Ready` 工序；
- 匹配到多条待处理工序；
- 执行动作前数据库状态已改变；
- 动作算子未在 Registry 注册。

任何失败都不能自动选择第一条记录、默认选择“通过”或继续执行写入。

## 10. 测试流程

```text
登录
  ↓
点击工序质量判定 PDA 菜单
  ↓
扫描 QRCode
  ↓
查询 QMZCPD + Ready
  ↓
显示工序资料
  ↓
弹出“通过 / 重新检查 / 报废”
  ↓
选择动作
  ↓
重新读取 tb_partprocess
  ↓
显示更新后的状态
```

当前已完成读取、动作校验和现有 `UpdatePartProcessFromModifyEdit(source)` 写入流程；正式上线前仍需用测试资料确认三个目标状态及旧更新方法不会影响其它业务字段。
