if object_id(N'dbo.tb_purchaseorder', N'U') is null
begin
    create table dbo.tb_purchaseorder
    (
        id int identity(1,1) not null constraint PK_tb_purchaseorder primary key,
        purchaseorderno nvarchar(50) not null,
        deliveryorderno nvarchar(100) null,
        ordertype nvarchar(50) null,
        orderversion nvarchar(50) not null constraint DF_tb_purchaseorder_orderversion default (N''),
        issuedate datetime null,
        agreementno nvarchar(50) null,
        customerabbr nvarchar(50) not null,
        customername nvarchar(100) null,
        suppliername nvarchar(200) null,
        suppliercode nvarchar(100) null,
        supplieraddress nvarchar(500) null,
        suppliertelephone nvarchar(100) null,
        shipfromcode nvarchar(100) null,
        shiptocode nvarchar(100) null,
        dockno nvarchar(100) null,
        dockname nvarchar(200) null,
        dockaddress nvarchar(500) null,
        dockcontact nvarchar(100) null,
        deliverydate datetime null,
        sourcefilename nvarchar(260) null,
        sourcefilepath nvarchar(500) null,
        filehash nvarchar(64) null,
        rawjsonpath nvarchar(500) null,
        parsername nvarchar(100) null,
        parserversion nvarchar(50) null,
        parsewarnings nvarchar(max) null,
        approvalstatus nvarchar(30) not null constraint DF_tb_purchaseorder_approvalstatus default (N'Draft'),
        confirmedby nvarchar(100) null,
        confirmedtime datetime null,
        createtime datetime not null constraint DF_tb_purchaseorder_createtime default (getdate()),
        updatetime datetime null,
        constraint UQ_tb_purchaseorder_business unique (customerabbr, purchaseorderno, orderversion)
    );
end;
go

if object_id(N'dbo.tb_purchaseorder', N'U') is not null
begin
    if col_length(N'dbo.tb_purchaseorder', N'deliveryorderno') is null alter table dbo.tb_purchaseorder add deliveryorderno nvarchar(100) null;
    if col_length(N'dbo.tb_purchaseorder', N'shipfromcode') is null alter table dbo.tb_purchaseorder add shipfromcode nvarchar(100) null;
    if col_length(N'dbo.tb_purchaseorder', N'shiptocode') is null alter table dbo.tb_purchaseorder add shiptocode nvarchar(100) null;
end;
go

if not exists
(
    select 1
    from sys.indexes
    where name = N'UX_tb_purchaseorder_filehash'
      and object_id = object_id(N'dbo.tb_purchaseorder')
)
begin
    create unique index UX_tb_purchaseorder_filehash
        on dbo.tb_purchaseorder(filehash)
        where filehash is not null;
end;
go

if object_id(N'dbo.tb_purchaseorderdetail', N'U') is not null
begin
    if col_length(N'dbo.tb_purchaseorderdetail', N'supplierboxcardno') is null alter table dbo.tb_purchaseorderdetail add supplierboxcardno nvarchar(100) null;
    if col_length(N'dbo.tb_purchaseorderdetail', N'shipmentpackagequantity') is null alter table dbo.tb_purchaseorderdetail add shipmentpackagequantity decimal(18, 3) null;
    if col_length(N'dbo.tb_purchaseorderdetail', N'packagecapacity') is null alter table dbo.tb_purchaseorderdetail add packagecapacity decimal(18, 3) null;
    if col_length(N'dbo.tb_purchaseorderdetail', N'requiredboxquantity') is null alter table dbo.tb_purchaseorderdetail add requiredboxquantity decimal(18, 3) null;
    if col_length(N'dbo.tb_purchaseorderdetail', N'batchno') is null alter table dbo.tb_purchaseorderdetail add batchno nvarchar(100) null;
    if col_length(N'dbo.tb_purchaseorderdetail', N'recommendedlocation') is null alter table dbo.tb_purchaseorderdetail add recommendedlocation nvarchar(200) null;
end;
go

if object_id(N'dbo.tb_purchaseorderdetail', N'U') is null
begin
    create table dbo.tb_purchaseorderdetail
    (
        id int identity(1,1) not null constraint PK_tb_purchaseorderdetail primary key,
        purchaseorderid int not null,
        [lineno] nvarchar(30) null,
        partno nvarchar(100) null,
        partdescription nvarchar(500) null,
        requireddate datetime null,
        deliveryquantity decimal(18, 3) null,
        receivedquantity decimal(18, 3) null,
        unit nvarchar(30) null,
        packagequantity decimal(18, 3) null,
        containerquantity decimal(18, 3) null,
        containerno nvarchar(100) null,
        supplierboxcardno nvarchar(100) null,
        shipmentpackagequantity decimal(18, 3) null,
        packagecapacity decimal(18, 3) null,
        requiredboxquantity decimal(18, 3) null,
        batchno nvarchar(100) null,
        recommendedlocation nvarchar(200) null,
        remark nvarchar(1000) null,
        rawtext nvarchar(max) null,
        matchstatus nvarchar(30) null,
        matchmessage nvarchar(500) null,
        createtime datetime not null constraint DF_tb_purchaseorderdetail_createtime default (getdate()),
        constraint FK_tb_purchaseorderdetail_purchaseorder foreign key (purchaseorderid)
            references dbo.tb_purchaseorder(id)
    );
end;
go

if not exists
(
    select 1
    from sys.indexes
    where name = N'IX_tb_purchaseorderdetail_purchaseorderid'
      and object_id = object_id(N'dbo.tb_purchaseorderdetail')
)
begin
    create index IX_tb_purchaseorderdetail_purchaseorderid
        on dbo.tb_purchaseorderdetail(purchaseorderid, [lineno]);
end;
go
