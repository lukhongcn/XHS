<%@ Page Language="C#" CodePage="65001" CodeBehind="LabelBindingScanRecordList.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.LabelBindingScanRecordList" MasterPageFile="~/DefaultSub.Master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="contentHolder" runat="server">
    <div id="Wrapper">
        <div id="Header">
            <div class="headbox">
                <div class="linebox">
                    <a href="Default.aspx">生产管理</a>
                    <img src="images/arrow.png" />
                    <a href="#"><%=menuname %></a>
                </div>
                <div class="logout"><a href="login.aspx" target="_parent">登出</a></div>
                <div class="clearbox"></div>
            </div>
        </div>

        <div id="Container">
            <div id="Content">
                <div id="Menu">
                    <div class="menubox">
                        <div class="mod2">
                            <ul>
                                <li class="btn8"><asp:LinkButton ID="Button_Search" runat="server" OnClick="Button_Search_Click">搜索</asp:LinkButton></li>
                            </ul>
                        </div>
                        <div class="clearbox"></div>
                    </div>
                </div>

                <div class="space1"></div>
                <div class="container mt-3 border border-primary">
                    <div class="container mt-3 mb-3">
                        <div class="row mb-3">
                            <div class="col-lg-6 d-flex">
                                <asp:Label ID="Label_BindingTaskId" runat="server" CssClass="me-10 record-search-label" AssociatedControlID="TextBox_BindingTaskId">绑定任务号</asp:Label>
                                <asp:TextBox ID="TextBox_BindingTaskId" runat="server" CssClass="form-control custom-heighter-width text-start border-primary" />
                            </div>
                            <div class="col-lg-6 d-flex">
                                <asp:Label ID="Label_StepCode" runat="server" CssClass="me-10 record-search-label" AssociatedControlID="TextBox_StepCode">步骤代码</asp:Label>
                                <asp:TextBox ID="TextBox_StepCode" runat="server" CssClass="form-control custom-heighter-width text-start border-primary" />
                            </div>
                        </div>
                        <div class="row mb-3">
                            <div class="col-lg-12 d-flex">
                                <asp:Label ID="Label_ScanContent" runat="server" CssClass="me-10 record-search-label" AssociatedControlID="TextBox_ScanContent">扫码内容</asp:Label>
                                <asp:TextBox ID="TextBox_ScanContent" runat="server" CssClass="form-control custom-heighter-width text-start border-primary" />
                            </div>
                        </div>
                        <div class="row mb-3">
                            <div class="col-lg-6 d-flex">
                                <asp:Label ID="Label_StartTime" runat="server" CssClass="me-10 record-search-label" AssociatedControlID="TextBox_StartTime">开始时间</asp:Label>
                                <asp:TextBox ID="TextBox_StartTime" runat="server" TextMode="DateTimeLocal" CssClass="form-control custom-heighter-width text-start border-primary" />
                            </div>
                            <div class="col-lg-6 d-flex">
                                <asp:Label ID="Label_EndTime" runat="server" CssClass="me-10 record-search-label" AssociatedControlID="TextBox_EndTime">结束时间</asp:Label>
                                <asp:TextBox ID="TextBox_EndTime" runat="server" TextMode="DateTimeLocal" CssClass="form-control custom-heighter-width text-start border-primary" />
                            </div>
                        </div>
                    </div>
                </div>

                <div class="container mt-3 border border-primary">
                    <div class="container mt-3">
                        <asp:GridView ID="MainDataGrid" runat="server" PageSize="30" AutoGenerateColumns="False" AllowPaging="True" ShowHeaderWhenEmpty="True" CssClass="table table-striped table-bordered table-hover table-sm" OnPageIndexChanging="MainDataGrid_PageIndexChanging" OnRowDataBound="MainDataGrid_RowDataBound">
                            <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" CssClass="table-primary" />
                            <RowStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text" />
                            <Columns>
                                <asp:BoundField DataField="RecordId" HeaderText="记录ID" />
                                <asp:BoundField DataField="BindingTaskId" HeaderText="绑定任务号" />
                                <asp:BoundField DataField="StepCode" HeaderText="步骤代码" />
                                <asp:BoundField DataField="StepName" HeaderText="步骤名称" />
                                <asp:BoundField DataField="SeqNo" HeaderText="顺序号" />
                                <asp:BoundField DataField="ScanContent" HeaderText="扫码内容" />
                                <asp:BoundField DataField="RuleName" HeaderText="扫码规则" />
                                <asp:BoundField DataField="BarcodeType" HeaderText="条码类型" />
                                <asp:BoundField DataField="Status" HeaderText="状态" />
                                <asp:BoundField DataField="ScanUser" HeaderText="操作者" />
                                <asp:BoundField DataField="DeviceInfo" HeaderText="设备" />
                                <asp:BoundField DataField="ScanTimeText" HeaderText="扫码时间" />
                            </Columns>
                            <PagerSettings Mode="Numeric" />
                            <PagerStyle CssClass="table-primary" />
                        </asp:GridView>
                    </div>
                </div>

                <div class="container mt-3 border border-warning">
                    <table width="100%" align="center" class="tbMessage">
                        <tr><td class="msg">&nbsp;&nbsp;<asp:Label ID="Label_Message" runat="server" /></td></tr>
                    </table>
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="JSHolder" runat="server">
    <style type="text/css">
        .record-search-label { min-width: 85px; line-height: 30px; }
        .wrap-text { word-break: break-all; }
    </style>
</asp:Content>
