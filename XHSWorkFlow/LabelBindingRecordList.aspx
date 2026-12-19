<%@ Page Language="C#" CodePage="65001" CodeBehind="LabelBindingRecordList.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.LabelBindingRecordList" MasterPageFile="~/DefaultSub.Master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="contentHolder" runat="server">
    <div id="Wrapper">
        <div id="Header">
            <div class="headbox">
                <div class="linebox">
                    <a href="Default.aspx"><%=parentmenuname %></a>
                    <img src="images/arrow.png" />
                    <a href="#"><%=menuname %></a>
                </div>
                <div class="logout">
                    <a href="login.aspx" target="_parent">登出</a>
                </div>
                <div class="clearbox"></div>
            </div>
        </div>

        <div id="Container">
            <div id="Content">
                <div class="space1 record-list-spacing"></div>
                <div class="container mt-3 record-list-toolbar">
                    <div class="record-list-toolbar-inner">
                        <span class="record-list-toolbar-icon" aria-hidden="true"><i></i><i></i><i></i><i></i></span>
                        <span class="record-list-operation-title">操作功能</span>
                        <asp:TextBox ID="TextBox_CustomerProductNo" runat="server" CssClass="form-control record-list-quick-input" placeholder="客户零件编号" onkeydown="if(event.key === 'Enter'){document.getElementById('<%= Button_Search.ClientID %>').click(); return false;}" />
                        <asp:LinkButton ID="Button_Search" runat="server" OnClick="Button_Search_Click" CssClass="record-list-search-button" ToolTip="查询"><span class="record-list-search-icon" aria-hidden="true"></span>查询</asp:LinkButton>
                        <asp:LinkButton ID="Button_Reset" runat="server" OnClick="Button_Search_Click" OnClientClick="document.getElementById('<%= TextBox_CustomerProductNo.ClientID %>').value = '';" CssClass="record-list-reset-button" ToolTip="重置"><span class="record-list-reset-icon" aria-hidden="true">↻</span>重置</asp:LinkButton>
                    </div>
                </div>

                <div class="container mt-3 border border-primary record-list-filter-card">
                    <div class="record-list-filter-grid">
                        <div class="record-list-filter-item">
                            <asp:Label ID="Label_StartTime" runat="server" CssClass="record-list-filter-label" AssociatedControlID="TextBox_StartTime">开始时间</asp:Label>
                            <asp:TextBox ID="TextBox_StartTime" runat="server" TextMode="DateTimeLocal" CssClass="form-control record-list-filter-input" />
                        </div>
                        <div class="record-list-filter-item">
                            <asp:Label ID="Label_EndTime" runat="server" CssClass="record-list-filter-label" AssociatedControlID="TextBox_EndTime">结束时间</asp:Label>
                            <asp:TextBox ID="TextBox_EndTime" runat="server" TextMode="DateTimeLocal" CssClass="form-control record-list-filter-input" />
                        </div>
                    </div>
                </div>

                <div class="container mt-3 border border-primary">
                    <div class="container mt-3 record-list-grid-wrapper">
                        <asp:GridView ID="MainDataGrid" runat="server" PageSize="20" AutoGenerateColumns="False" AllowPaging="True" ShowHeaderWhenEmpty="True" CssClass="table table-bordered xhs-grid record-list-grid" OnPageIndexChanging="MainDataGrid_PageIndexChanging" OnRowDataBound="MainDataGrid_RowDataBound">
                            <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" CssClass="xhs-grid-header record-list-grid-header"></HeaderStyle>
                            <RowStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text xhs-grid-row"></RowStyle>
                            <AlternatingRowStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text xhs-grid-row xhs-grid-even" />
                            <Columns>
                                <asp:BoundField DataField="CustomerPartNo" HeaderText="客户零件编号"></asp:BoundField>
                                <asp:BoundField DataField="FactoryBarcode" HeaderText="本厂条码"></asp:BoundField>
                                <asp:BoundField DataField="JHSPartNo" HeaderText="车架编号"></asp:BoundField>
                                <asp:BoundField DataField="JHSBatchNo" HeaderText="批号"></asp:BoundField>
                                <asp:BoundField DataField="LabelQtyText" HeaderText="包装数量"></asp:BoundField>
                                <asp:BoundField DataField="ScanTimeText" HeaderText="扫描时间"></asp:BoundField>
                                <asp:BoundField DataField="ScanUser" HeaderText="操作者"></asp:BoundField>
                                <asp:BoundField DataField="RuleName" HeaderText="扫码规则" Visible="false"></asp:BoundField>
                                <asp:BoundField DataField="Status" HeaderText="状态" Visible="false"></asp:BoundField>
                            </Columns>
                            <PagerSettings Mode="Numeric" />
                            <PagerStyle CssClass="xhs-grid-header"></PagerStyle>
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
        .record-list-spacing { height: 16px; }
        .record-list-toolbar, .record-list-filter-card, .record-list-grid-wrapper { background: #fff; border-radius: 10px; }
        .record-list-toolbar { padding: 12px 16px; }
        .record-list-toolbar-inner { display: flex; align-items: center; gap: 10px; min-height: 36px; }
        .record-list-toolbar-icon { display: grid; grid-template-columns: repeat(2, 8px); grid-template-rows: repeat(2, 8px); gap: 3px; width: 26px; height: 26px; margin-right: 2px; }
        .record-list-toolbar-icon i { border: 2px solid #0866e8; border-radius: 2px; }
        .record-list-operation-title { min-width: 86px; color: #172b4d; font-size: 18px; font-weight: 700; }
        .record-list-quick-input { width: 300px; height: 36px; flex: 0 0 300px; border: 1px solid #c4d8ef; border-radius: 6px; }
        .record-list-search-button, .record-list-reset-button { display: inline-flex; align-items: center; justify-content: center; height: 36px; min-width: 78px; border-radius: 6px; padding: 0 15px; font-weight: 700; text-decoration: none; }
        .record-list-search-button { color: #fff; background: #3979B8; border: 1px solid #3979B8; }
        .record-list-reset-button { color: #29476b; background: #e8eef7; border: 1px solid #c4d3e8; }
        .record-list-search-icon { width: 13px; height: 13px; margin-right: 8px; border: 2px solid #fff; border-radius: 50%; position: relative; }
        .record-list-search-icon::after { content: ""; position: absolute; right: -6px; bottom: -4px; width: 7px; height: 2px; background: #fff; transform: rotate(45deg); }
        .record-list-reset-icon { margin-right: 6px; color: #0866e8; font-size: 23px; line-height: 1; }
        .record-list-filter-card { padding: 14px 16px; }
        .record-list-filter-grid { display: grid; grid-template-columns: repeat(2, minmax(280px, 1fr)); gap: 12px 80px; }
        .record-list-filter-item { display: flex; align-items: center; gap: 12px; }
        .record-list-filter-label { width: 90px; min-width: 90px; color: #172b4d; font-weight: 700; }
        .record-list-filter-input { height: 36px; border: 1px solid #c4d8ef; border-radius: 6px; }
        .record-list-grid-wrapper { padding: 14px 16px; overflow-x: auto; }
        .record-list-grid { table-layout: fixed; min-width: 1050px; width: 100%; }
        .record-list-grid th, .record-list-grid td { font-size: 14px; line-height: 1.45; padding: 8px 7px; vertical-align: middle; }
        .record-list-grid th:nth-child(2) { width: 180px; }
        .record-list-grid th:nth-child(3) { width: 140px; }
        .record-list-grid th:nth-child(4) { width: 120px; }
        .record-list-grid th:nth-child(5) { width: 110px; }
        .record-list-grid th:nth-child(6) { width: 150px; }
        .record-list-grid th:nth-child(7) { width: 90px; }
        .record-list-grid-header > th::before { content: ""; display: inline-block; width: 18px; height: 18px; margin-right: 7px; vertical-align: -4px; background: center / contain no-repeat var(--record-grid-icon); }
        .record-list-grid-header > th:nth-child(2) { --record-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M3 11l2-6h14l2 6v7H3zM3 11h18M6 14h2m8 0h2M5 18v2m14-2v2'/%3E%3C/svg%3E"); }
        .record-list-grid-header > th:nth-child(3), .record-list-grid-header > th:nth-child(4) { --record-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M12 3l9 5-9 5-9-5 9-5zM3 12l9 5 9-5M3 17l9 5 9-5'/%3E%3C/svg%3E"); }
        .record-list-grid-header > th:nth-child(5) { --record-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M3 7l9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5M12 12v10M8 5l9 5'/%3E%3C/svg%3E"); }
        .record-list-grid-header > th:nth-child(6) { --record-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6zM10 7h4M7 10v4M17 10v4M10 17h4'/%3E%3C/svg%3E"); }
        .record-list-grid-header > th:nth-child(7) { --record-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Ccircle cx='12' cy='7' r='4'/%3E%3Cpath d='M4 21a8 8 0 0 1 16 0'/%3E%3C/svg%3E"); }
        @media (max-width: 900px) { .record-list-filter-grid { grid-template-columns: 1fr; gap: 10px; } .record-list-operation-title { display: none; } }
    </style>
</asp:Content>
