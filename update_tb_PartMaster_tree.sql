/*
   为 tb_PartMaster 增加可自引用的树结构字段。
   ParentPartNo 为空表示根节点，非空时保存父节点的 JHSPartNo。
   JHSPartNo 按业务约定取 CustomerMaterialNo。
*/
IF COL_LENGTH(N'dbo.tb_PartMaster', N'ParentPartNo') IS NULL
BEGIN
    ALTER TABLE dbo.tb_PartMaster ADD ParentPartNo nvarchar(200) NULL;
END;

IF COL_LENGTH(N'dbo.tb_PartMaster', N'ComponentQuantity') IS NULL
BEGIN
    ALTER TABLE dbo.tb_PartMaster ADD ComponentQuantity int NULL;
END;

IF COL_LENGTH(N'dbo.tb_PartMaster', N'ErpPartNo') IS NULL
BEGIN
    ALTER TABLE dbo.tb_PartMaster ADD ErpPartNo nvarchar(100) NULL;
END;

IF COL_LENGTH(N'dbo.tb_PartMaster', N'BatchNo') IS NULL
BEGIN
    ALTER TABLE dbo.tb_PartMaster ADD BatchNo nvarchar(50) NULL;
END;

IF COL_LENGTH(N'dbo.tb_PartMaster', N'standardProcessName') IS NULL
BEGIN
    ALTER TABLE dbo.tb_PartMaster ADD standardProcessName nvarchar(100) NULL;
END;

/* 移除之前为 WX 页面配置的 B09 菜单。 */
IF EXISTS
(
    SELECT 1
      FROM dbo.tb_menu
     WHERE menuid = N'B09'
       AND url = N'WXPartMasterList.aspx'
)
BEGIN
    DELETE FROM dbo.tb_menu
     WHERE menuid = N'B09'
       AND url = N'WXPartMasterList.aspx';
END;

/* 新增压装管理顶级菜单，字段按现有顶级菜单结构设置。 */
IF NOT EXISTS (SELECT 1 FROM dbo.tb_menu WHERE menuid = N'E')
   AND NOT EXISTS (SELECT 1 FROM dbo.tb_menu WHERE Id = 4700)
BEGIN
    INSERT INTO dbo.tb_menu
    (
        menuid, menuname, url, userlevel,
        pquery, padd, pedit, pdel,
        adminmenu, orderlist, menuclass, Id, parentId, icon, alturl
    )
    VALUES
    (
        N'E', N'压装管理', N'-', N'*',
        NULL, NULL, NULL, NULL,
        0, NULL, N'2,', 4700, NULL, NULL, NULL
    );
END;

/* 压装管理下的衬套零件管理菜单。 */
IF NOT EXISTS (SELECT 1 FROM dbo.tb_menu WHERE menuid = N'E01')
   AND NOT EXISTS (SELECT 1 FROM dbo.tb_menu WHERE Id = 47100)
BEGIN
    INSERT INTO dbo.tb_menu
    (
        menuid, menuname, url, userlevel,
        pquery, padd, pedit, pdel,
        adminmenu, orderlist, menuclass, Id, parentId, icon, alturl
    )
    VALUES
    (
        N'E01', N'压装衬套零件管理', N'WXPartMasterList.aspx', N'*',
        NULL, NULL, NULL, NULL,
        0, NULL, N'2,', 47100, 4700, NULL, NULL
    );
END;

/*
   为二维码规则增加字段映射及输出顺序配置。
   KeyCode 保存二维码中的字段编码，例如 10、11、12；
   SortNo 保存输出到电脑表格时的顺序。
   DataType 目前使用 STRING、NUMBER、DECIMAL、DATE、BATCH 等文本类型。
*/
IF OBJECT_ID(N'dbo.tb_LabelCodeRuleField', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tb_LabelCodeRuleField
    (
        Id            int IDENTITY(1,1) NOT NULL,
        RuleId        int NOT NULL,
        FieldName     nvarchar(100) NOT NULL,
        DataType      nvarchar(30) NULL,
        KeyCode       nvarchar(50) NULL,
        [Position]    int NULL,
        StartPosition int NULL,
        [Length]      int NULL,
        BatchRuleId   int NULL,
        Required      bit NOT NULL CONSTRAINT DF_tb_LabelCodeRuleField_Required DEFAULT (0),
        SortNo        int NOT NULL CONSTRAINT DF_tb_LabelCodeRuleField_SortNo DEFAULT (0),
        CONSTRAINT PK_tb_LabelCodeRuleField PRIMARY KEY (Id),
        CONSTRAINT UQ_tb_LabelCodeRuleField_RuleField UNIQUE (RuleId, FieldName)
    );
END;

/*
   WXPDA 衬套二维码规则：
   10=衬套零件号，11=衬套厂商代码，12=衬套批次号，33=追溯码（可选）。
   同时兼容 8 位日期批次和 12 位日期+流水批次。
*/
DECLARE @WxpdaBushingRuleId int;

SELECT @WxpdaBushingRuleId = RuleId
  FROM dbo.tb_LabelCodeRule
 WHERE RuleName = N'WXPDA衬套二维码'
   AND CustomerId = 'FZXHS'
   AND LabelType = 'PackingPartScan'
   AND [Version] = 1;

IF @WxpdaBushingRuleId IS NULL
BEGIN
    INSERT dbo.tb_LabelCodeRule
    (
        RuleName, LabelType, CustomerId, ParseType,
        Separator, KeySeparator, [Version], Enabled, Remark, MatchRegex
    )
    VALUES
    (
        N'WXPDA衬套二维码',
        'PackingPartScan',
        'FZXHS',
        'REGEX',
        N'$',
        N'#',
        1,
        1,
        N'10=衬套零件号；11=衬套厂商代码；12=衬套批次号；33=追溯码（可选）',
        '^10#(?<MaterialNo>[A-Z0-9-]+)\$11#(?<SupplierCode>[A-Za-z0-9-]+)\$12#(?<BatchNo>[0-9]{8,12})(?:\$33#(?<QrCode>[A-Za-z0-9-]+))?\$$'
    );

    SET @WxpdaBushingRuleId = CONVERT(int, SCOPE_IDENTITY());
END;

UPDATE dbo.tb_LabelCodeRule
   SET MatchRegex = '^10#(?<MaterialNo>[A-Z0-9-]+)\$11#(?<SupplierCode>[A-Za-z0-9-]+)\$12#(?<BatchNo>[0-9]{8,12})(?:\$33#(?<QrCode>[A-Za-z0-9-]+))?\$$'
 WHERE RuleId = @WxpdaBushingRuleId;

IF NOT EXISTS
(
    SELECT 1 FROM dbo.tb_LabelCodeRuleField
     WHERE RuleId = @WxpdaBushingRuleId AND FieldName = N'MaterialNo'
)
BEGIN
    INSERT dbo.tb_LabelCodeRuleField
    (RuleId, FieldName, DataType, KeyCode, Required, SortNo)
    VALUES (@WxpdaBushingRuleId, N'MaterialNo', N'STRING', N'10', 1, 10);
END;

IF NOT EXISTS
(
    SELECT 1 FROM dbo.tb_LabelCodeRuleField
     WHERE RuleId = @WxpdaBushingRuleId AND FieldName = N'SupplierCode'
)
BEGIN
    INSERT dbo.tb_LabelCodeRuleField
    (RuleId, FieldName, DataType, KeyCode, Required, SortNo)
    VALUES (@WxpdaBushingRuleId, N'SupplierCode', N'STRING', N'11', 1, 20);
END;

IF NOT EXISTS
(
    SELECT 1 FROM dbo.tb_LabelCodeRuleField
     WHERE RuleId = @WxpdaBushingRuleId AND FieldName = N'BatchNo'
)
BEGIN
    INSERT dbo.tb_LabelCodeRuleField
    (RuleId, FieldName, DataType, KeyCode, Required, SortNo)
    VALUES (@WxpdaBushingRuleId, N'BatchNo', N'BATCH', N'12', 1, 30);
END;

IF NOT EXISTS
(
    SELECT 1 FROM dbo.tb_LabelCodeRuleField
     WHERE RuleId = @WxpdaBushingRuleId AND FieldName = N'QrCode'
)
BEGIN
    INSERT dbo.tb_LabelCodeRuleField
    (RuleId, FieldName, DataType, KeyCode, Required, SortNo)
    VALUES (@WxpdaBushingRuleId, N'QrCode', N'STRING', N'33', 0, 40);
END;
