if object_id(N'dbo.tb_customer', N'U') is null
begin
    create table dbo.tb_customer
    (
        id int identity(1,1) not null constraint PK_tb_customer primary key,
        customerabbr nvarchar(50) not null,
        customername nvarchar(100) not null,
        customergroup nvarchar(50) not null,
        configpath nvarchar(260) null,
        configfilename nvarchar(260) null,
        enabled bit not null constraint DF_tb_customer_enabled default (1),
        remark nvarchar(500) null,
        createtime datetime not null constraint DF_tb_customer_createtime default (getdate()),
        updatetime datetime null,
        constraint UQ_tb_customer_customerabbr unique (customerabbr)
    );
end;
go

if not exists
(
    select 1
    from dbo.tb_customer
    where customerabbr = N'SQ'
)
begin
    insert into dbo.tb_customer
    (
        customerabbr,
        customername,
        customergroup,
        configpath,
        configfilename,
        enabled,
        remark
    )
    values
    (
        N'SQ',
        N'上汽',
        N'DSBQ',
        N'Config/SAIC',
        N'PurchaseOrder.json',
        1,
        N'上汽集团采购订单 PDF 解析配置'
    );
end;
go
