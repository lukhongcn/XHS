/* 由 压装衬套统计.xlsx 生成。JHSPartNo = CustomerMaterialNo。
   根节点 ParentPartNo 为空，组成件使用 ParentPartNo 指向父节点。
   脚本可重复执行，不会重复插入相同的父子关系。 */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301010' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301010',N'F26-3301010',NULL,N'后副两驱',NULL,N'前衬套 130243/F26-3301020BA/2个
左后衬套 130244/F26-3301020BB/1个
右后衬套 130246/F26-3301020BC/1个',NULL,NULL,N'0',N'追溯件代码=A4;追溯件组号=009;衬套厂家=中策/亚新科/通用
中策
中策',N'A+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BA' AND ParentPartNo=N'F26-3301010')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BA',N'F26-3301020BA',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'F26-3301010',N'2',N'130243');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BB' AND ParentPartNo=N'F26-3301010')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BB',N'F26-3301020BB',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'F26-3301010',N'1',N'130244');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BC' AND ParentPartNo=N'F26-3301010')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BC',N'F26-3301020BC',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'F26-3301010',N'1',N'130246');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301010JS' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301010JS',N'F26-3301010JS',NULL,N'后副四驱',NULL,N'前衬套 130243/F26-3301020BA/2个
左后衬套 130244/F26-3301020BB/1个
右后衬套 130246/F26-3301020BC/1个
RDU衬套 130245/154000406AA/2个',NULL,NULL,N'1',N'追溯件代码=A4;追溯件组号=010;衬套厂家=中策/亚新科/通用
中策
中策
海达',N'B+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BA' AND ParentPartNo=N'F26-3301010JS')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BA',N'F26-3301020BA',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'F26-3301010JS',N'2',N'130243');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BB' AND ParentPartNo=N'F26-3301010JS')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BB',N'F26-3301020BB',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'F26-3301010JS',N'1',N'130244');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BC' AND ParentPartNo=N'F26-3301010JS')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BC',N'F26-3301020BC',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'F26-3301010JS',N'1',N'130246');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'154000406AA' AND ParentPartNo=N'F26-3301010JS')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'154000406AA',N'154000406AA',NULL,N'RDU衬套',NULL,NULL,NULL,NULL,N'4',NULL,NULL,N'F26-3301010JS',N'2',N'130245');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-2810010' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-2810010',N'F26-2810010',NULL,N'前副两驱',NULL,N'无',NULL,NULL,N'2',N'追溯件代码=A3;追溯件组号=016',N'C+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-2810010AB' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-2810010AB',N'F26-2810010AB',NULL,N'前副四驱',NULL,N'无',NULL,NULL,N'3',N'追溯件代码=A3;追溯件组号=017',N'D+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205000545AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205000545AA',N'205000545AA',NULL,N'国际版后副两驱',NULL,N'前衬套 130243/F26-3301020BA/2个
左后衬套 130244/F26-3301020BB/1个
右后衬套 130246/F26-3301020BC/1个',NULL,NULL,N'4',N'追溯件代码=A4;追溯件组号=018;衬套厂家=亚新科/中策/通用
亚新科
亚新科',N'A+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BA' AND ParentPartNo=N'205000545AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BA',N'F26-3301020BA',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'205000545AA',N'2',N'130243');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BB' AND ParentPartNo=N'205000545AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BB',N'F26-3301020BB',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'205000545AA',N'1',N'130244');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BC' AND ParentPartNo=N'205000545AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BC',N'F26-3301020BC',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'205000545AA',N'1',N'130246');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205000544AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205000544AA',N'205000544AA',NULL,N'国际版后副四驱',NULL,N'前衬套 130243/F26-3301020BA/2个
左后衬套 130244/F26-3301020BB/1个
右后衬套 130246/F26-3301020BC/1个
RDU衬套 130245/154000406AA/2个',NULL,NULL,N'5',N'追溯件代码=A4;追溯件组号=019;衬套厂家=亚新科/中策/通用
亚新科
亚新科
海达',N'B+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BA' AND ParentPartNo=N'205000544AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BA',N'F26-3301020BA',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'205000544AA',N'2',N'130243');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BB' AND ParentPartNo=N'205000544AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BB',N'F26-3301020BB',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'205000544AA',N'1',N'130244');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'F26-3301020BC' AND ParentPartNo=N'205000544AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'F26-3301020BC',N'F26-3301020BC',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'205000544AA',N'1',N'130246');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'154000406AA' AND ParentPartNo=N'205000544AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'154000406AA',N'154000406AA',NULL,N'RDU衬套',NULL,NULL,NULL,NULL,N'4',NULL,NULL,N'205000544AA',N'2',N'130245');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205000542AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205000542AA',N'205000542AA',NULL,N'国际版前副两驱',NULL,N'无',NULL,NULL,N'6',N'追溯件代码=A3;追溯件组号=024',N'C+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205000541AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205000541AA',N'205000541AA',NULL,N'国际版前副四驱',NULL,N'无',NULL,NULL,N'7',N'追溯件代码=A3;追溯件组号=025',N'D+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA',N'205002424AA',NULL,N'国际后副两驱（FL3)',NULL,N'前衬套 130638/205002424AA-4/2个
左后衬套 130639/205002424AA-2/1个
右后衬套 130640/ 205002424AA-3/1个',NULL,NULL,N'8',N'追溯件代码=A4;追溯件组号=033;衬套厂家=安徽拓盛',N'A+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-4' AND ParentPartNo=N'205002424AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-4',N'205002424AA-4',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'205002424AA',N'2',N'130638');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-2' AND ParentPartNo=N'205002424AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-2',N'205002424AA-2',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'205002424AA',N'1',N'130639');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-3' AND ParentPartNo=N'205002424AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-3',N'205002424AA-3',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'205002424AA',N'1',N'130640');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002425AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002425AA',N'205002425AA',NULL,N'国际后副四驱（FL3）',NULL,N'前衬套 130638/205002424AA-3/2个
左后衬套 130639/205002424AA-2/1个
右后衬套 130640/205002424AA-1/1个
RDU衬套 130245/154000406AA/2个',NULL,NULL,N'9',N'追溯件代码=A4;追溯件组号=034;衬套厂家=安徽拓盛
安徽拓盛
安徽拓盛
海达',N'B+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-3' AND ParentPartNo=N'205002425AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-3',N'205002424AA-3',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'205002425AA',N'2',N'130638');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-2' AND ParentPartNo=N'205002425AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-2',N'205002424AA-2',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'205002425AA',N'1',N'130639');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-1' AND ParentPartNo=N'205002425AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-1',N'205002424AA-1',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'205002425AA',N'1',N'130640');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'154000406AA' AND ParentPartNo=N'205002425AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'154000406AA',N'154000406AA',NULL,N'RDU衬套',NULL,NULL,NULL,NULL,N'4',NULL,NULL,N'205002425AA',N'2',N'130245');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002437AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002437AA',N'205002437AA',NULL,N'后副车架总成（电四驱）',NULL,N'暂无',NULL,NULL,N'10',N'备注=未生产;追溯件代码=A4;追溯件组号=035',N'B+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002477AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002477AA',N'205002477AA',NULL,N'后副两驱（FL3)',NULL,N'前衬套 130638/205002424AA-4/2个
左后衬套 130639/205002424AA-2/1个
右后衬套 130640/ 205002424AA-3/1个',NULL,NULL,N'11',N'追溯件代码=A4;追溯件组号=036;衬套厂家=安徽拓盛',N'A+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-4' AND ParentPartNo=N'205002477AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-4',N'205002424AA-4',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'205002477AA',N'2',N'130638');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-2' AND ParentPartNo=N'205002477AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-2',N'205002424AA-2',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'205002477AA',N'1',N'130639');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-3' AND ParentPartNo=N'205002477AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-3',N'205002424AA-3',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'205002477AA',N'1',N'130640');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002478AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002478AA',N'205002478AA',NULL,N'后副四驱（FL3）',NULL,N'前衬套 130638/205002424AA-3/2个
左后衬套 130639/205002424AA-2/1个
右后衬套 130640/205002424AA-1/1个
RDU衬套 130245/154000406AA/2个',NULL,NULL,N'12',N'追溯件代码=A4;追溯件组号=037;衬套厂家=安徽拓盛
安徽拓盛
安徽拓盛
海达',N'B+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-3' AND ParentPartNo=N'205002478AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-3',N'205002424AA-3',NULL,N'前衬套',NULL,NULL,NULL,NULL,N'1',NULL,NULL,N'205002478AA',N'2',N'130638');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-2' AND ParentPartNo=N'205002478AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-2',N'205002424AA-2',NULL,N'左后衬套',NULL,NULL,NULL,NULL,N'2',NULL,NULL,N'205002478AA',N'1',N'130639');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002424AA-1' AND ParentPartNo=N'205002478AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002424AA-1',N'205002424AA-1',NULL,N'右后衬套',NULL,NULL,NULL,NULL,N'3',NULL,NULL,N'205002478AA',N'1',N'130640');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'154000406AA' AND ParentPartNo=N'205002478AA')
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'154000406AA',N'154000406AA',NULL,N'RDU衬套',NULL,NULL,NULL,NULL,N'4',NULL,NULL,N'205002478AA',N'2',N'130245');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002171AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002171AA',N'205002171AA',NULL,N'国际右舵前副四驱',NULL,N'无',NULL,NULL,N'13',N'备注=高法规;追溯件代码=A3;追溯件组号=046',N'D+三位流水号',NULL,NULL,NULL);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.tb_PartMaster WHERE JHSPartNo=N'205002616AA' AND ParentPartNo IS NULL)
BEGIN
    INSERT INTO dbo.tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,ParentPartNo,ComponentQuantity,ErpPartNo) VALUES (N'205002616AA',N'205002616AA',NULL,N'前副两驱（FL2）',NULL,N'无',NULL,NULL,N'14',N'追溯件代码=A3;追溯件组号=050',N'C+三位流水号',NULL,NULL,NULL);
END;

/* 昨日新增的 43 条零件父子关系统一设置客户简称。按父子关系精确匹配，避免影响其他同号零件。 */
;WITH AddedParts (JHSPartNo, ParentPartNo) AS
(
    SELECT JHSPartNo, ParentPartNo
      FROM (VALUES
        (N'F26-3301010', CAST(NULL AS nvarchar(200))),
        (N'F26-3301020BA', N'F26-3301010'),
        (N'F26-3301020BB', N'F26-3301010'),
        (N'F26-3301020BC', N'F26-3301010'),
        (N'F26-3301010JS', CAST(NULL AS nvarchar(200))),
        (N'F26-3301020BA', N'F26-3301010JS'),
        (N'F26-3301020BB', N'F26-3301010JS'),
        (N'F26-3301020BC', N'F26-3301010JS'),
        (N'154000406AA', N'F26-3301010JS'),
        (N'F26-2810010', CAST(NULL AS nvarchar(200))),
        (N'F26-2810010AB', CAST(NULL AS nvarchar(200))),
        (N'205000545AA', CAST(NULL AS nvarchar(200))),
        (N'F26-3301020BA', N'205000545AA'),
        (N'F26-3301020BB', N'205000545AA'),
        (N'F26-3301020BC', N'205000545AA'),
        (N'205000544AA', CAST(NULL AS nvarchar(200))),
        (N'F26-3301020BA', N'205000544AA'),
        (N'F26-3301020BB', N'205000544AA'),
        (N'F26-3301020BC', N'205000544AA'),
        (N'154000406AA', N'205000544AA'),
        (N'205000542AA', CAST(NULL AS nvarchar(200))),
        (N'205000541AA', CAST(NULL AS nvarchar(200))),
        (N'205002424AA', CAST(NULL AS nvarchar(200))),
        (N'205002424AA-4', N'205002424AA'),
        (N'205002424AA-2', N'205002424AA'),
        (N'205002424AA-3', N'205002424AA'),
        (N'205002425AA', CAST(NULL AS nvarchar(200))),
        (N'205002424AA-3', N'205002425AA'),
        (N'205002424AA-2', N'205002425AA'),
        (N'205002424AA-1', N'205002425AA'),
        (N'154000406AA', N'205002425AA'),
        (N'205002437AA', CAST(NULL AS nvarchar(200))),
        (N'205002477AA', CAST(NULL AS nvarchar(200))),
        (N'205002424AA-4', N'205002477AA'),
        (N'205002424AA-2', N'205002477AA'),
        (N'205002424AA-3', N'205002477AA'),
        (N'205002478AA', CAST(NULL AS nvarchar(200))),
        (N'205002424AA-3', N'205002478AA'),
        (N'205002424AA-2', N'205002478AA'),
        (N'205002424AA-1', N'205002478AA'),
        (N'154000406AA', N'205002478AA'),
        (N'205002171AA', CAST(NULL AS nvarchar(200))),
        (N'205002616AA', CAST(NULL AS nvarchar(200)))
      ) AS v(JHSPartNo, ParentPartNo)
)
UPDATE pm
   SET CustomerAbbr = N'WX'
  FROM dbo.tb_PartMaster pm
  INNER JOIN AddedParts ap
          ON ap.JHSPartNo = pm.JHSPartNo
         AND (ap.ParentPartNo = pm.ParentPartNo
              OR (ap.ParentPartNo IS NULL AND pm.ParentPartNo IS NULL));

COMMIT TRANSACTION;
-- 根节点: 15，组成节点: 28
