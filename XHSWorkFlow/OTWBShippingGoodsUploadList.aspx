<%@ Page Language="c#" CodePage="65001" CodeBehind="OTWBShippingGoodsUploadList.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.OTWBShippingGoodsUploadList" MasterPageFile="~/DefaultSub.Master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="contentHolder" runat="server">
    <div id="Wrapper">
        <div id="Header">
            <div class="headbox">
                <div class="linebox">
                    <a href="Default.aspx">生产管理</a>
                    <img src="images/arrow.png" />
                    <a href="#"><%= menuname %></a>
                </div>
                <div class="logout"><a href="login.aspx" target="_parent">登出</a></div>
                <div class="clearbox"></div>
            </div>
        </div>

        <div id="Container">
            <div id="Content">
                <div id="Menu">
                    <div class="menubox">
                        <div class="mod1">
                            <ul>
                                <li class="btn1"><a href="OTWBShippingGoodsUpload.aspx" title="新增/ add">新增/add</a></li>
                            </ul>
                        </div>
                        <div class="mod2">
                            <ul>
                                <li class="btn8"><asp:LinkButton ID="lnkbutton_search" runat="server" OnClick="lnkbutton_search_Click" ToolTip="搜索/search">搜索/search</asp:LinkButton></li>
                            </ul>
                        </div>
                        <div class="clearbox"></div>
                    </div>
                </div>

                <div class="space1"></div>
                <div class="container mt-3 border border-primary">
                    <div class="container mt-3 mb-3">
                        <div class="row mb-3">
                            <div class="col-xl-5 col-lg-6 d-flex otwb-search-item">
                                <asp:Label ID="Label_PurchaseOrderNo" runat="server" CssClass="me-10 otwb-search-label" AssociatedControlID="TextBox_PurchaseOrderNo">采购订单号</asp:Label>
                                <asp:TextBox ID="TextBox_PurchaseOrderNo" runat="server" CssClass="form-control text-start border-primary"></asp:TextBox>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="container mt-3 border border-primary">
                    <div class="container mt-3">
                        <asp:DataGrid ID="MainDataGrid" runat="server" PageSize="20" AutoGenerateColumns="False" AllowPaging="True" CssClass="table table-striped table-bordered table-hover table-sm" OnPageIndexChanged="MainDataGrid_PageIndexChanged">
                            <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" CssClass="table-primary"></HeaderStyle>
                            <ItemStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text" />
                            <Columns>
                                <asp:BoundColumn DataField="PurchaseOrderNo" HeaderText="采购订单号"></asp:BoundColumn>
                                <asp:BoundColumn DataField="OrderType" HeaderText="订单类型"></asp:BoundColumn>
                                <asp:BoundColumn DataField="Version" HeaderText="版本"></asp:BoundColumn>
                                <asp:BoundColumn DataField="ReceiveDock" HeaderText="收货道口"></asp:BoundColumn>
                                <asp:BoundColumn DataField="LineNo" HeaderText="行号"></asp:BoundColumn>
                                <asp:BoundColumn DataField="PartNo" HeaderText="零件编号"></asp:BoundColumn>
                                <asp:BoundColumn DataField="PartDescription" HeaderText="零件描述"></asp:BoundColumn>
                                <asp:BoundColumn DataField="RequiredDate" HeaderText="需求日期"></asp:BoundColumn>
                                <asp:BoundColumn DataField="RequiredQuantity" HeaderText="需求数"></asp:BoundColumn>
                                <asp:BoundColumn DataField="ReceivedQuantity" HeaderText="已收数量"></asp:BoundColumn>
                                <asp:BoundColumn DataField="Unit" HeaderText="单位"></asp:BoundColumn>
                                <asp:BoundColumn DataField="PackageQuantity" HeaderText="包装数量"></asp:BoundColumn>
                                <asp:BoundColumn DataField="PackageCapacity" HeaderText="包装容量"></asp:BoundColumn>
                                <asp:BoundColumn DataField="RequiredBoxQuantity" HeaderText="需求箱数"></asp:BoundColumn>
                            </Columns>
                            <PagerStyle Mode="NumericPages" CssClass="table-primary"></PagerStyle>
                        </asp:DataGrid>
                    </div>
                </div>

                <div class="container mt-3 border border-warning">
                    <table width="100%" class="tbMessage">
                        <tr>
                            <td width="10%"><div align="center"><b>提示</b></div></td>
                            <td class="msg" width="85%"><asp:Label ID="Label_Message" runat="server"></asp:Label></td>
                        </tr>
                    </table>
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="JSHolder" runat="server">
    <style type="text/css">
        .otwb-search-item {
            align-items: center;
        }

        .otwb-search-label {
            flex: 0 0 84px;
            white-space: nowrap;
        }
    </style>
</asp:Content>
