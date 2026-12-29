USE XHS;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @StartOrder SMALLINT;

    SELECT @StartOrder = ISNULL(MAX(ListOrder), 0)
    FROM dbo.tb_process WITH (UPDLOCK, HOLDLOCK);

    IF EXISTS
    (
        SELECT 1
        FROM dbo.tb_process
        WHERE ProcessId IN (N'QMJC', N'ZX')
    )
    BEGIN
        THROW 50001, N'QMJC 或 ZX 已存在，请先检查。', 1;
    END;

    INSERT INTO dbo.tb_process
    (
        ProcessId,
        ProcessName,
        ListOrder,
        NeedSchedule,
        CustomerProcessId,
        CustomerProcessName,
        CustomerListOrder,
        HoursPerDay,
        MachineList,
        multiprocess,
        scanshow,
        pricetype,
        isNeedQC,
        comment,
        price,
        processgroupid,
        stat,
        startdirectly,
        addClick,
        designgroup,
        isEndProductEnd,
        IsDesign,
        jobgroup,
        jobgroupname,
        finishdirectly,
        EndDirectly,
        nocombine,
        needCostCaculate,
        costColumnName,
        costColumnOrder,
        dealPartScan
    )
    VALUES
    (
        N'QMJC', N'气密检查', @StartOrder + 10, NULL,
        N'QMJC', N'气密检查', @StartOrder + 10, 8,
        NULL, 0, NULL, N'', NULL, NULL, NULL, NULL,
        0, 1, 1, N'design', 0, NULL, N'QA', N'QA',
        0, 1, 0, 1, NULL, NULL, NULL
    ),
    (
        N'ZX', N'装箱', @StartOrder + 20, NULL,
        N'ZX', N'装箱', @StartOrder + 20, 8,
        NULL, 0, NULL, N'', NULL, NULL, NULL, NULL,
        0, 1, 1, N'design', 1, NULL, N'A9', N'A9',
        1, 1, 0, 1, NULL, NULL, NULL
    );

    UPDATE dbo.tb_process
    SET pricetype = 'QMJCPD'
    WHERE ProcessId = 'QMJCPD';

    UPDATE dbo.tb_process
    SET pricetype = 'PLC'
    WHERE ProcessId = 'QMJC';

    DELETE FROM dbo.tb_process
    WHERE ProcessId = N'QMZJ'
       OR CustomerProcessId = N'QMZJ';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    ProcessId,
    ProcessName,
    ListOrder,
    PriceType,
    CustomerProcessId,
    CustomerProcessName
FROM dbo.tb_process
WHERE ProcessId IN (N'QMJC', N'ZX')
ORDER BY ListOrder;
GO

USE XHS;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.tb_StandProcess', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.tb_StandProcess
        (
            Id                   INT IDENTITY(1,1) NOT NULL,
            listOrder            INT NULL,
            processId            NVARCHAR(100) NULL,
            processNeedMinutes   INT NULL,
            standardProcessType  INT NOT NULL,
            standardProcessName  NVARCHAR(100) NULL,
            processno            NVARCHAR(400) NULL,
            StatusId             NVARCHAR(100) NOT NULL CONSTRAINT DF_tb_StandProcess_StatusId DEFAULT (N'Pending'),
            partno               NVARCHAR(100) NULL,
            partCount            INT NULL,
            scheduleDay          INT NOT NULL CONSTRAINT DF_tb_StandProcess_scheduleDay DEFAULT (-1),
            customerProcessId    NVARCHAR(100) NULL,
            supplyId             INT NULL,
            ProcessComment       NVARCHAR(MAX) NULL,
            QCPercent            DECIMAL(5,2) NULL,
            assemblyFixture      NVARCHAR(400) NULL,
            assemblyComment      NVARCHAR(400) NULL,
            CONSTRAINT PK_tb_StandProcess PRIMARY KEY (Id)
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.tb_StandProcess
        WHERE standardProcessName = N'小米'
          AND processId IN (N'QMJC', N'ZX')
    )
    BEGIN
        INSERT INTO dbo.tb_StandProcess
        (
            listOrder,
            processId,
            processNeedMinutes,
            standardProcessType,
            standardProcessName,
            processno,
            StatusId,
            partno,
            partCount,
            scheduleDay,
            customerProcessId,
            supplyId,
            ProcessComment,
            QCPercent,
            assemblyFixture,
            assemblyComment
        )
        VALUES
        (
            1, N'QMJC', 0, 4, N'小米', CONVERT(NVARCHAR(400), NEWID()),
            N'Ready', NULL, 0, -1, N'QMJC', NULL, NULL, NULL, NULL, NULL
        ),
        (
            2, N'ZX', 0, 4, N'小米', CONVERT(NVARCHAR(400), NEWID()),
            N'Pending', NULL, 0, -1, N'ZX', NULL, NULL, NULL, NULL, NULL
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    Id,
    listOrder,
    processId,
    processNeedMinutes,
    standardProcessType,
    standardProcessName,
    StatusId,
    customerProcessId
FROM dbo.tb_StandProcess
WHERE standardProcessName = N'小米'
ORDER BY listOrder;
GO

USE XHS;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.tb_StandProcess
        WHERE standardProcessName = N'AirtightParts'
    )
    BEGIN
        INSERT INTO dbo.tb_StandProcess
        (
            listOrder,
            processId,
            processNeedMinutes,
            standardProcessType,
            standardProcessName,
            processno,
            StatusId,
            partno,
            partCount,
            scheduleDay,
            customerProcessId
        )
        VALUES
        (
            1, N'QMJC', 0, 4, N'AirtightParts', CONVERT(NVARCHAR(400), NEWID()),
            N'Ready', NULL, 0, -1, N'QMJC'
        ),
        (
            2, N'ZX', 0, 4, N'AirtightParts', CONVERT(NVARCHAR(400), NEWID()),
            N'Pending', NULL, 0, -1, N'ZX'
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.tb_StandProcess
        WHERE standardProcessName = N'Packing'
    )
    BEGIN
        INSERT INTO dbo.tb_StandProcess
        (
            listOrder,
            processId,
            processNeedMinutes,
            standardProcessType,
            standardProcessName,
            processno,
            StatusId,
            partno,
            partCount,
            scheduleDay,
            customerProcessId
        )
        VALUES
        (
            1, N'ZX', 0, 4, N'Packing', CONVERT(NVARCHAR(400), NEWID()),
            N'Ready', NULL, 0, -1, N'ZX'
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    standardProcessName,
    listOrder,
    processId,
    StatusId
FROM dbo.tb_StandProcess
WHERE standardProcessName IN (N'AirtightParts', N'Packing')
ORDER BY standardProcessName, listOrder;
GO

DELETE FROM dbo.tb_StandProcess
WHERE standardProcessName = N'小米';
GO

IF COL_LENGTH(N'dbo.tb_PartMaster', N'standardProcessName') IS NULL
BEGIN
    ALTER TABLE dbo.tb_PartMaster
    ADD standardProcessName NVARCHAR(100) NULL;
END;
GO

UPDATE dbo.tb_PartMaster
SET standardProcessName = N'AirtightParts'
WHERE CustomerAbbr = N'XWD';
GO

IF COL_LENGTH(N'dbo.tb_PartMaster', N'BatchNo') IS NULL
BEGIN
    ALTER TABLE dbo.tb_PartMaster
    ADD BatchNo NVARCHAR(50) NULL;
END;
GO

UPDATE dbo.tb_PartMaster
SET BatchNo = 1
WHERE CustomerAbbr = N'XWD';
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.tb_PartMaster
        WHERE CustomerAbbr = N'SQSD'
          AND CustomerMaterialNo = N'50040500966'
    )
    BEGIN
        UPDATE dbo.tb_PartMaster
        SET JHSPartNo = N'50040500966',
            MaterialName = N'IP5PM上盖',
            standardProcessName = N'AirtightParts',
            Remark = N'101',
            BatchNo = N''
        WHERE CustomerAbbr = N'SQSD'
          AND CustomerMaterialNo = N'50040500966';
    END
    ELSE
    BEGIN
        INSERT INTO dbo.tb_PartMaster
        (
            JHSPartNo,
            CustomerMaterialNo,
            CustomerAbbr,
            MaterialName,
            standardProcessName,
            Remark,
            BatchNo
        )
        VALUES
        (
            N'50040500966',
            N'50040500966',
            N'SQSD',
            N'IP5PM上盖',
            N'AirtightParts',
            N'101',
            N''
        );
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.tb_PartMaster
        WHERE CustomerAbbr = N'SQSD'
          AND CustomerMaterialNo = N'50160500633'
    )
    BEGIN
        UPDATE dbo.tb_PartMaster
        SET JHSPartNo = N'50160500633',
            MaterialName = N'IP5PM底护板',
            standardProcessName = N'Packing',
            Remark = N'100',
            BatchNo = N''
        WHERE CustomerAbbr = N'SQSD'
          AND CustomerMaterialNo = N'50160500633';
    END
    ELSE
    BEGIN
        INSERT INTO dbo.tb_PartMaster
        (
            JHSPartNo,
            CustomerMaterialNo,
            CustomerAbbr,
            MaterialName,
            standardProcessName,
            Remark,
            BatchNo
        )
        VALUES
        (
            N'50160500633',
            N'50160500633',
            N'SQSD',
            N'IP5PM底护板',
            N'Packing',
            N'100',
            N''
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    JHSPartNo,
    CustomerMaterialNo,
    CustomerAbbr,
    MaterialName,
    standardProcessName,
    Remark,
    BatchNo
FROM dbo.tb_PartMaster
WHERE CustomerAbbr = N'SQSD'
  AND CustomerMaterialNo IN (N'50040500966', N'50160500633');
GO

USE XHS;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.tb_standprocesstype', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.tb_standprocesstype
        (
            Id            INT IDENTITY(1,1) NOT NULL,
            typeName      NVARCHAR(50) NULL,
            isProductType SMALLINT NOT NULL
                CONSTRAINT DF_tb_standprocesstype_isProductType DEFAULT (0),
            parentId      INT NOT NULL
                CONSTRAINT DF_tb_standprocesstype_parentId DEFAULT (0),

            CONSTRAINT PK_tb_standprocesstype PRIMARY KEY (Id)
        );
    END;

    SET IDENTITY_INSERT dbo.tb_standprocesstype ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.tb_standprocesstype t
        WHERE t.Id = 4
    )
    BEGIN
        INSERT INTO dbo.tb_standprocesstype (Id)
        VALUES (4);
    END;

    SET IDENTITY_INSERT dbo.tb_standprocesstype OFF;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.tb_StandProcess sp
        LEFT JOIN dbo.tb_standprocesstype st
            ON st.Id = sp.standardProcessType
        WHERE st.Id IS NULL
    )
    BEGIN
        THROW 50003, N'tb_StandProcess 中存在找不到对应类型的 standardProcessType，无法建立外键。', 1;
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.foreign_keys
        WHERE name = N'FK_tb_StandProcess_standardProcessType'
          AND parent_object_id = OBJECT_ID(N'dbo.tb_StandProcess')
    )
    BEGIN
        ALTER TABLE dbo.tb_StandProcess
        ADD CONSTRAINT FK_tb_StandProcess_standardProcessType
        FOREIGN KEY (standardProcessType)
        REFERENCES dbo.tb_standprocesstype (Id);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    Id,
    typeName,
    isProductType,
    parentId
FROM dbo.tb_standprocesstype
ORDER BY Id;
GO

SELECT
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fk.parent_object_id) AS ParentTable,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ParentColumn,
    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS ReferencedColumn
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc
    ON fk.object_id = fkc.constraint_object_id
WHERE fk.name = N'FK_tb_StandProcess_standardProcessType';
GO

USE XHS;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.tb_partprocess', N'U') IS NULL
        THROW 50011, N'dbo.tb_partprocess 不存在，请先创建该表。', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    OBJECT_ID(N'dbo.tb_partprocess') AS TableId,
    COUNT(*) AS ColumnCount
FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.tb_partprocess');
GO

USE XHS;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.tb_menu
        WHERE menuid = N'B09'
    )
    BEGIN
        INSERT INTO dbo.tb_menu
        (
            menuid,
            menuname,
            url,
            userlevel,
            pquery,
            padd,
            pedit,
            pdel,
            adminmenu,
            orderlist,
            menuclass,
            Id,
            parentId,
            icon,
            alturl
        )
        SELECT
            N'B09',
            N'欣旺达零件管控',
            N'PartProcessList.aspx?CustomerAbbr=XWD',
            menulevel.userlevel,
            menulevel.pquery,
            menulevel.padd,
            menulevel.pedit,
            menulevel.pdel,
            menulevel.adminmenu,
            menulevel.orderlist,
            menulevel.menuclass,
            (SELECT ISNULL(MAX(Id), 0) + 1 FROM dbo.tb_menu),
            menulevel.parentId,
            menulevel.icon,
            menulevel.alturl
        FROM dbo.tb_menu menulevel
        WHERE menulevel.menuid = N'B08';
    END
    ELSE
    BEGIN
        UPDATE dbo.tb_menu
        SET menuname = N'欣旺达零件管控',
            url = N'PartProcessList.aspx?CustomerAbbr=XWD'
        WHERE menuid = N'B09';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    menuid,
    menuname,
    url,
    parentId,
    menuclass,
    Id
FROM dbo.tb_menu
WHERE menuid = N'B09';
GO

USE XHS;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.tb_menu
        WHERE menuid = N'B10'
    )
    BEGIN
        INSERT INTO dbo.tb_menu
        (
            menuid,
            menuname,
            url,
            userlevel,
            pquery,
            padd,
            pedit,
            pdel,
            adminmenu,
            orderlist,
            menuclass,
            Id,
            parentId,
            icon,
            alturl
        )
        SELECT
            N'B10',
            N'上汽时代零件管控',
            N'PartProcessList.aspx?CustomerAbbr=SQSD',
            menulevel.userlevel,
            menulevel.pquery,
            menulevel.padd,
            menulevel.pedit,
            menulevel.pdel,
            menulevel.adminmenu,
            menulevel.orderlist,
            menulevel.menuclass,
            (SELECT ISNULL(MAX(Id), 0) + 1 FROM dbo.tb_menu),
            menulevel.parentId,
            menulevel.icon,
            menulevel.alturl
        FROM dbo.tb_menu menulevel
        WHERE menulevel.menuid = N'B08';
    END
    ELSE
    BEGIN
        UPDATE dbo.tb_menu
        SET menuname = N'上汽时代零件管控',
            url = N'PartProcessList.aspx?CustomerAbbr=SQSD'
        WHERE menuid = N'B10';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    menuid,
    menuname,
    url,
    parentId,
    menuclass,
    Id
FROM dbo.tb_menu
WHERE menuid = N'B10';
GO

USE XHS;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.tb_status', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.tb_status
        (
            StatusId          NVARCHAR(100) NOT NULL,
            StatusDescription NVARCHAR(200) NULL,
            StatusColor       NVARCHAR(50) NULL,
            isSearch          SMALLINT NULL,
            fontColor         NVARCHAR(50) NULL,
            menuid            NVARCHAR(100) NULL,
            CONSTRAINT PK_tb_status PRIMARY KEY (StatusId)
        );
    END;

    INSERT INTO dbo.tb_status (StatusId)
    SELECT statusData.StatusId
    FROM (VALUES (N'Ready'), (N'Pending')) AS statusData(StatusId)
    WHERE NOT EXISTS
      (
          SELECT 1
          FROM dbo.tb_status targetStatus
          WHERE targetStatus.StatusId = statusData.StatusId
      );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT StatusId, StatusDescription, StatusColor, isSearch, fontColor, menuid
FROM dbo.tb_status
WHERE StatusId IN (N'Ready', N'Pending')
ORDER BY StatusId;
GO

USE XHS;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @PackingPdaFlowId INT;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.tb_ScanFlow
        WHERE FlowCode = 'PACKING_PDA_PART_QTY'
    )
    BEGIN
        THROW 51001, N'扫描流程 PACKING_PDA_PART_QTY 已存在，请先检查。', 1;
    END;

    INSERT INTO dbo.tb_ScanFlow
    (
        FlowCode,
        FlowName,
        CustomerId,
        Enabled
    )
    VALUES
    (
        'PACKING_PDA_PART_QTY',
        N'装箱 PDA：标签二维码与零件二维码',
        NULL,
        1
    );

    SET @PackingPdaFlowId = CONVERT(INT, SCOPE_IDENTITY());

    INSERT INTO dbo.tb_ScanFlowStep
    (
        FlowId,
        StepNo,
        StepCode,
        StepName,
        ScanType,
        RuleName,
        CustomerId,
        LabelType,
        AllowRepeat,
        EndControlId,
        EndCompareControlId
    )
    VALUES
    (
        @PackingPdaFlowId,
        1,
        'PACKAGE_HEADER',
        N'扫描标签二维码',
        'PACKING_HEADER',
        N'PARTNO_YYMMDD_QTY',
        NULL,
        'PACKING_HEADER',
        0,
        NULL,
        NULL
    ),
    (
        @PackingPdaFlowId,
        2,
        'PARTNO_ID',
        N'扫描零件二维码',
        'PARTNO_ID',
        N'PARTNO_ID',
        NULL,
        'PARTNO_ID',
        1,
        'hidPartScanCount',
        'hidPackageQty'
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    f.FlowId,
    f.FlowCode,
    f.FlowName,
    f.Enabled,
    s.StepNo,
    s.StepCode,
    s.StepName,
    s.ScanType,
    s.RuleName,
    s.AllowRepeat,
    s.EndControlId,
    s.EndCompareControlId
FROM dbo.tb_ScanFlow f
INNER JOIN dbo.tb_ScanFlowStep s
    ON s.FlowId = f.FlowId
WHERE f.FlowCode = 'PACKING_PDA_PART_QTY'
ORDER BY s.StepNo;
GO

USE XHS;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @PdaRuleName NVARCHAR(150) = N'PDAWorkFlow包装标签-4种品号';
    DECLARE @PdaMatchRegex VARCHAR(500) =
        '^(?<MaterialNo>50040500966|50160500633|5013006605701|5013006602921)(?<BatchNo>[0-9]{6})(?<Qty>[0-9]+)$';

    IF EXISTS
    (
        SELECT 1
        FROM dbo.tb_LabelCodeRule
        WHERE RuleName = @PdaRuleName
          AND [Version] = 1
    )
    BEGIN
        UPDATE dbo.tb_LabelCodeRule
        SET LabelType = 'GSFactory',
            CustomerId = 'FZXHS',
            ParseType = 'REGEX',
            Separator = NULL,
            KeySeparator = NULL,
            Enabled = 1,
            Remark = N'PDAWorkFlow标签：品号+YYMMDD+数量',
            MatchRegex = @PdaMatchRegex
        WHERE RuleName = @PdaRuleName
          AND [Version] = 1;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.tb_LabelCodeRule
        (
            RuleName,
            LabelType,
            CustomerId,
            ParseType,
            Separator,
            KeySeparator,
            [Version],
            Enabled,
            Remark,
            MatchRegex
        )
        VALUES
        (
            @PdaRuleName,
            'GSFactory',
            'FZXHS',
            'REGEX',
            NULL,
            NULL,
            1,
            1,
            N'PDAWorkFlow标签：品号+YYMMDD+数量',
            @PdaMatchRegex
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

SELECT
    RuleId,
    RuleName,
    LabelType,
    CustomerId,
    ParseType,
    [Version],
    Enabled,
    MatchRegex
FROM dbo.tb_LabelCodeRule
WHERE RuleName = N'PDAWorkFlow包装标签-4种品号'
  AND [Version] = 1;
GO
