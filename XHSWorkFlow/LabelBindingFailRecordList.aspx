<%@ Page Language="C#" CodePage="65001" CodeBehind="LabelBindingFailRecordList.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.LabelBindingFailRecordList" MasterPageFile="~/DefaultSub.Master" %>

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
                <div class="space1 label-failure-spacing"></div>
                <div class="container mt-3 label-failure-toolbar">
                    <div class="label-failure-toolbar-inner">
                        <span class="label-failure-toolbar-icon" aria-hidden="true"><i></i><i></i><i></i><i></i></span>
                        <span class="label-failure-operation-title">操作功能</span>
                        <asp:TextBox ID="TextBox_ScanRawCode" runat="server" CssClass="form-control label-failure-quick-input" onkeydown="if(event.key === 'Enter'){document.getElementById('<%= Button_Search.ClientID %>').click(); return false;}" />
                        <asp:LinkButton ID="Button_Search" runat="server" OnClick="Button_Search_Click" CssClass="label-failure-search-button" ToolTip="查询"><span class="label-failure-search-icon" aria-hidden="true"></span>查询</asp:LinkButton>
                        <asp:LinkButton ID="Button_Reset" runat="server" OnClick="Button_Search_Click" OnClientClick="document.getElementById('<%= TextBox_ScanRawCode.ClientID %>').value = '';" CssClass="label-failure-reset-button" ToolTip="重置"><span class="label-failure-reset-icon" aria-hidden="true">↻</span>重置</asp:LinkButton>
                    </div>
                </div>

                <div class="container mt-3 border border-primary label-failure-filter-card">
                    <div class="label-failure-filter-grid">
                        <div class="label-failure-filter-item">
                            <asp:Label ID="Label_StartTime" runat="server" CssClass="label-failure-filter-label" AssociatedControlID="TextBox_StartTime">开始时间</asp:Label>
                            <asp:TextBox ID="TextBox_StartTime" runat="server" TextMode="DateTimeLocal" CssClass="form-control label-failure-filter-input" />
                        </div>
                        <div class="label-failure-filter-item">
                            <asp:Label ID="Label_EndTime" runat="server" CssClass="label-failure-filter-label" AssociatedControlID="TextBox_EndTime">结束时间</asp:Label>
                            <asp:TextBox ID="TextBox_EndTime" runat="server" TextMode="DateTimeLocal" CssClass="form-control label-failure-filter-input" />
                        </div>
                    </div>
                </div>

                <div class="container mt-3 border border-primary">
                    <div class="container mt-3 label-failure-grid-wrapper">
                        <asp:GridView ID="MainDataGrid" runat="server" PageSize="20" AutoGenerateColumns="False" AllowPaging="True" ShowHeaderWhenEmpty="True" CssClass="table table-bordered xhs-grid label-failure-grid" OnPageIndexChanging="MainDataGrid_PageIndexChanging" OnRowDataBound="MainDataGrid_RowDataBound">
                            <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" CssClass="xhs-grid-header label-failure-grid-header"></HeaderStyle>
                            <RowStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text xhs-grid-row"></RowStyle>
                            <AlternatingRowStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text xhs-grid-row xhs-grid-even" />
                            <Columns>
                                <asp:BoundField DataField="PartNo" HeaderText="车架编号" />
                                <asp:BoundField DataField="PartName" HeaderText="车架名称" />
                                <asp:BoundField DataField="BushingCode" HeaderText="衬套编码" />
                                <asp:BoundField DataField="BushingName" HeaderText="衬套名称" />
                                <asp:BoundField DataField="ScanContent" HeaderText="二维码" />
                                <asp:BoundField DataField="ScanTimeText" HeaderText="扫码时间" />
                                <asp:BoundField DataField="OperatorName" HeaderText="操作者" />
                                <asp:BoundField DataField="FailureReason" HeaderText="失败原因" />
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
        .label-failure-spacing { height: 16px; }
        .label-failure-toolbar,
        .label-failure-filter-card,
        .label-failure-grid-wrapper { background: #fff; border-radius: 10px; }
        .label-failure-toolbar { padding: 12px 16px; }
        .label-failure-toolbar-inner { display: flex; align-items: center; gap: 10px; min-height: 36px; }
        .label-failure-toolbar-icon { display: grid; grid-template-columns: repeat(2, 8px); grid-template-rows: repeat(2, 8px); gap: 3px; width: 26px; height: 26px; margin-right: 2px; }
        .label-failure-toolbar-icon i { border: 2px solid #0866e8; border-radius: 2px; }
        .label-failure-operation-title { min-width: 86px; color: #172b4d; font-size: 18px; font-weight: 700; }
        .label-failure-quick-input { width: 300px; height: 36px; flex: 0 0 300px; border: 1px solid #c4d8ef; border-radius: 6px; }
        .label-failure-search-button, .label-failure-reset-button { display: inline-flex; align-items: center; justify-content: center; height: 36px; min-width: 78px; border-radius: 6px; padding: 0 15px; font-weight: 700; text-decoration: none; }
        .label-failure-search-button { color: #fff; background: #3979B8; border: 1px solid #3979B8; }
        .label-failure-reset-button { color: #29476b; background: #e8eef7; border: 1px solid #c4d3e8; }
        .label-failure-search-icon { width: 13px; height: 13px; margin-right: 8px; border: 2px solid #fff; border-radius: 50%; position: relative; }
        .label-failure-search-icon::after { content: ""; position: absolute; right: -6px; bottom: -4px; width: 7px; height: 2px; background: #fff; transform: rotate(45deg); }
        .label-failure-reset-icon { margin-right: 6px; color: #0866e8; font-size: 23px; line-height: 1; }
        .label-failure-filter-card { padding: 14px 16px; }
        .label-failure-filter-grid { display: grid; grid-template-columns: repeat(2, minmax(280px, 1fr)); gap: 12px 80px; }
        .label-failure-filter-item { display: flex; align-items: center; gap: 12px; }
        .label-failure-filter-label { width: 90px; min-width: 90px; color: #172b4d; font-weight: 700; }
        .label-failure-filter-input { height: 36px; border: 1px solid #c4d8ef; border-radius: 6px; }
        .label-failure-grid-wrapper { padding: 14px 16px; overflow-x: auto; }
        .label-failure-grid { table-layout: fixed; min-width: 1050px; width: 100%; }
        .label-failure-grid .wrap-text { word-break: break-word; white-space: normal; }
        .label-failure-grid th, .label-failure-grid td { font-size: 14px; line-height: 1.45; padding: 8px 7px; vertical-align: middle; }
        .label-failure-grid-header > *::before { content: ""; display: inline-block; width: 18px; height: 18px; margin-right: 7px; vertical-align: -4px; background: center / contain no-repeat var(--failure-grid-icon); }
        .label-failure-grid-header > :nth-child(1) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M3 11l2-6h14l2 6v7H3zM3 11h18M6 14h2m8 0h2M5 18v2m14-2v2'/%3E%3C/svg%3E"); }
        .label-failure-grid-header > :nth-child(2) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M12 3l9 5-9 5-9-5 9-5zM3 12l9 5 9-5M3 17l9 5 9-5'/%3E%3C/svg%3E"); }
        .label-failure-grid-header > :nth-child(3) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M12 3l9 5-9 5-9-5 9-5zM3 12l9 5 9-5M3 17l9 5 9-5'/%3E%3C/svg%3E"); }
        .label-failure-grid-header > :nth-child(4) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M3 7l9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5M12 12v10M8 5l9 5'/%3E%3C/svg%3E"); }
        .label-failure-grid-header > :nth-child(5) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6zM10 7h4M7 10v4M17 10v4M10 17h4'/%3E%3C/svg%3E"); }
        .label-failure-grid-header > :nth-child(6) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Crect x='3' y='4' width='18' height='17' rx='2'/%3E%3Cpath d='M8 2v4m8-4v4M3 9h18'/%3E%3C/svg%3E"); }
        .label-failure-grid-header > :nth-child(7) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Ccircle cx='12' cy='7' r='4'/%3E%3Cpath d='M4 21a8 8 0 0 1 16 0'/%3E%3C/svg%3E"); }
        .label-failure-grid-header > :nth-child(8) { --failure-grid-icon: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='white' stroke-width='1.7' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M12 3l9 4v5c0 5-3.5 7.8-9 9-5.5-1.2-9-4-9-9V7zM12 8v5m0 3h.01'/%3E%3C/svg%3E"); }
        .label-failure-grid th:nth-child(1) { width: 150px; }
        .label-failure-grid th:nth-child(2) { width: 110px; }
        .label-failure-grid th:nth-child(3) { width: 150px; }
        .label-failure-grid th:nth-child(4) { width: 120px; }
        .label-failure-grid th:nth-child(5) { width: 300px; }
        .label-failure-grid th:nth-child(6) { width: 150px; }
        .label-failure-grid th:nth-child(7) { width: 90px; }
        .label-failure-grid th:nth-child(8) { width: 260px; }
        @media (max-width: 900px) { .label-failure-filter-grid { grid-template-columns: 1fr; gap: 10px; } .label-failure-operation-title { display: none; } }
    </style>
</asp:Content>
