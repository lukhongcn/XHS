if object_id(N'dbo.tb_customerconfig', N'U') is null
begin
    create table dbo.tb_customerconfig
    (
        id int identity(1,1) not null primary key,
        customerabbr nvarchar(50) not null,
        sourceformat varchar(20) not null,
        templatecode varchar(100) not null,
        configpath nvarchar(500) null,
        configfilename nvarchar(200) not null,
        parsername nvarchar(100) null,
        enabled bit not null constraint DF_tb_customerconfig_enabled default(1),
        priority int not null constraint DF_tb_customerconfig_priority default(100),
        remark nvarchar(500) null,
        createtime datetime not null constraint DF_tb_customerconfig_createtime default(getdate()),
        constraint UQ_tb_customerconfig unique(customerabbr, sourceformat, templatecode)
    );
end
go

if not exists(select 1 from dbo.tb_customerconfig where customerabbr=N'SQ' and sourceformat='PDF' and templatecode='SAIC-PDF')
begin
    insert into dbo.tb_customerconfig(customerabbr, sourceformat, templatecode, configpath, configfilename, parsername, remark)
    values(N'SQ', 'PDF', 'SAIC-PDF', N'Config/SAIC', N'PurchaseOrder.json', N'SAIC', N'上汽采购订单PDF布局');
end
go

if not exists(select 1 from dbo.tb_customerconfig where customerabbr=N'SQ' and sourceformat='XLS' and templatecode='SAIC-XLS')
begin
    insert into dbo.tb_customerconfig(customerabbr, sourceformat, templatecode, configpath, configfilename, parsername, remark)
    values(N'SQ', 'XLS', 'SAIC-XLS', N'Config/SAIC', N'PurchaseOrderXls.json', N'SAIC-XLS', N'上汽采购订单XLS布局');
end
go
