<%@ Page Language="c#" CodePage="65001" CodeBehind="WXPartMasterList.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.WXPartMasterList" MasterPageFile="~/DefaultSub.Master" %>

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
                <div class="space1 wx-part-master-spacing"></div>
                <div class="container mt-3 border border-primary wx-part-master-toolbar">
                    <div class="wx-part-master-toolbar-inner">
                        <span class="wx-part-master-toolbar-icon" aria-hidden="true"><i></i><i></i><i></i><i></i></span>
                        <asp:Label ID="Label_JHSPartNo" runat="server" AssociatedControlID="TextBox_JHSPartNo" CssClass="wx-part-master-search-label">车架编号</asp:Label>
                        <asp:TextBox ID="TextBox_JHSPartNo" runat="server" CssClass="form-control wx-part-master-search-input" onkeydown="if(event.key === 'Enter'){document.getElementById('<%= lnkbutton_search.ClientID %>').click(); return false;}"></asp:TextBox>
                        <asp:LinkButton ID="lnkbutton_search" runat="server" OnClick="lnkbutton_search_Click" CssClass="wx-part-master-search-button" ToolTip="查询"><span class="wx-part-master-search-icon" aria-hidden="true"></span>查询</asp:LinkButton>
                        <asp:LinkButton ID="lnkbutton_reset" runat="server" OnClick="lnkbutton_search_Click" OnClientClick="document.getElementById('<%= TextBox_JHSPartNo.ClientID %>').value = '';" CssClass="wx-part-master-reset-button" ToolTip="重置">重置</asp:LinkButton>
                    </div>
                </div>

                <div class="container mt-3 border border-primary">
                    <div class="container mt-3 wx-part-master-grid-wrapper">
                        <asp:DataGrid ID="MainDataGrid" runat="server" PageSize="20" AutoGenerateColumns="False" AllowPaging="True" CssClass="table table-bordered xhs-grid table-sm wx-part-master-grid" OnPageIndexChanged="MainDataGrid_PageIndexChanged">
                            <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" CssClass="xhs-grid-header wx-part-master-grid-header"></HeaderStyle>
                            <ItemStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text xhs-grid-row" />
                            <AlternatingItemStyle CssClass="wrap-text xhs-grid-row xhs-grid-even" />
                            <Columns>
                                <asp:BoundColumn DataField="JHSPartNo" HeaderText="车架编号"></asp:BoundColumn>
                                <asp:TemplateColumn HeaderText="追溯件代码">
                                    <ItemTemplate>
                                        <%# FormatTraceCode(Eval("Remark")) %>
                                    </ItemTemplate>
                                </asp:TemplateColumn>
                                <asp:TemplateColumn HeaderText="衬套种类/ERP/客户品号/组成数量">
                                    <ItemStyle CssClass="wx-bushing-details" HorizontalAlign="Left" VerticalAlign="Top" />
                                    <ItemTemplate>
                                        <%# FormatMultiline(Eval("LabelInfo")) %>
                                    </ItemTemplate>
                                </asp:TemplateColumn>
                                <asp:TemplateColumn HeaderText="衬套厂家">
                                    <ItemStyle CssClass="wx-bushing-supplier" HorizontalAlign="Left" VerticalAlign="Top" />
                                    <ItemTemplate>
                                        <%# FormatBushingSuppliers(Eval("Remark")) %>
                                    </ItemTemplate>
                                </asp:TemplateColumn>
                            </Columns>
                            <PagerStyle Mode="NumericPages" CssClass="table-primary"></PagerStyle>
                        </asp:DataGrid>
                    </div>
                </div>

                <div class="container mt-3 border border-warning">
                    <table width="100%" align="center" class="tbMessage">
                        <tr valign="middle">
                            <td width="10%" height="28">
                                <div align="center"><b><asp:Label ID="Label2" runat="server">提示</asp:Label></b></div>
                            </td>
                            <td class="msg" width="85%">&nbsp;&nbsp;<asp:Label ID="Label_Message" runat="server"></asp:Label></td>
                        </tr>
                    </table>
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="JSHolder" runat="server">
    <style type="text/css">
        .wx-part-master-search-label {
            width: 90px;
            min-width: 90px;
            margin: 0;
            line-height: 36px;
            font-weight: 600;
            color: #172b4d;
        }

        .wx-part-master-toolbar {
            background: #ffffff;
            border-radius: 8px;
            padding: 12px 16px;
            margin-top: 0.5rem !important;
        }

        .wx-part-master-spacing {
            height: 16px;
        }

        .wx-part-master-toolbar-inner {
            display: flex;
            align-items: center;
            gap: 10px;
            min-height: 36px;
        }

        .wx-part-master-toolbar-icon {
            display: grid;
            grid-template-columns: repeat(2, 8px);
            grid-template-rows: repeat(2, 8px);
            gap: 3px;
            width: 26px;
            height: 26px;
            margin-right: 2px;
        }

        .wx-part-master-toolbar-icon i {
            display: block;
            border: 2px solid #0866e8;
            border-radius: 2px;
        }

        .wx-part-master-search-input {
            width: 300px;
            height: 36px;
            flex: 0 0 300px;
            border: 1px solid #0866e8;
            border-radius: 5px;
            padding: 4px 10px;
        }

        .wx-part-master-search-button,
        .wx-part-master-reset-button {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            min-width: 78px;
            height: 36px;
            border-radius: 5px;
            text-decoration: none;
            font-weight: 600;
            line-height: 36px;
            padding: 0 16px;
        }

        .wx-part-master-search-button {
            color: #ffffff !important;
            font-weight: 700;
            background: var(--xhs-grid-blue);
            border: 1px solid var(--xhs-grid-blue);
        }

        .wx-part-master-search-button:hover,
        .wx-part-master-search-button:focus {
            color: #ffffff;
            background: #2F679E;
            text-decoration: none;
        }

        .wx-part-master-search-icon {
            position: relative;
            display: inline-block;
            width: 13px;
            height: 13px;
            margin-right: 8px;
            border: 2px solid #FFFFFF;
            border-radius: 50%;
            flex: 0 0 13px;
        }

        .wx-part-master-search-icon::after {
            content: "";
            position: absolute;
            right: -6px;
            bottom: -4px;
            width: 7px;
            height: 2px;
            background: #FFFFFF;
            transform: rotate(45deg);
            transform-origin: left center;
        }

        .wx-part-master-reset-button {
            color: #29476b;
            background: #e8eef7;
            border: 1px solid #c4d3e8;
        }

        .wx-part-master-reset-button::before {
            content: "↻";
            display: inline-block;
            margin-right: 6px;
            color: #0866e8;
            font-size: 24px;
            line-height: 1;
            font-weight: 400;
        }

        .wx-part-master-reset-button:hover,
        .wx-part-master-reset-button:focus {
            color: #172b4d;
            background: #d9e4f2;
            text-decoration: none;
        }

        .wx-part-master-grid-wrapper {
            overflow-x: hidden;
            box-shadow: none;
        }

        .wx-part-master-grid {
            min-width: 0;
            width: 100%;
            table-layout: fixed;
            border-collapse: separate !important;
            border-spacing: 0;
            box-shadow: none;
        }

        .wx-part-master-grid tr,
        .wx-part-master-grid th,
        .wx-part-master-grid td {
            box-shadow: none !important;
            text-shadow: none !important;
            border: 0 !important;
        }

        .wx-part-master-grid tr > * {
            border-right: 1px solid var(--grid-border) !important;
            border-bottom: 1px solid var(--grid-border) !important;
        }

        .wx-part-master-grid th,
        .wx-part-master-grid td {
            font-size: 14px;
            padding: 6px 8px;
            line-height: 1.45;
            vertical-align: middle;
        }

        #Content .wx-part-master-grid tr.wx-part-master-grid-header > * {
            height: 42px;
            padding: 0 6px;
            text-align: center;
            vertical-align: middle;
            white-space: normal;
            line-height: 20px;
        }

        .wx-part-master-grid-header > :first-child { border-top-left-radius: 8px; }
        .wx-part-master-grid-header > :last-child { border-top-right-radius: 8px; }

        .wx-part-master-grid-header > *::before {
            content: "";
            display: inline-block;
            width: 18px;
            height: 18px;
            margin-right: 7px;
            vertical-align: -4px;
            background: center / contain no-repeat var(--wx-icon);
        }

        .wx-part-master-grid-header > :nth-child(1) {
            --wx-icon: url("data:image/svg+xml,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20viewBox%3D%220%200%2024%2024%22%20fill%3D%22none%22%20stroke%3D%22white%22%20stroke-width%3D%221.7%22%20stroke-linejoin%3D%22round%22%20stroke-linecap%3D%22round%22%3E%3Cpath%20d%3D%22M3%2011l2-6h14l2%206v7H3z%20M3%2011h18M6%2014h2m8%200h2M5%2018v2m14-2v2%22%2F%3E%3C%2Fsvg%3E");
        }
        .wx-part-master-grid-header > :nth-child(2) {
            --wx-icon: url("data:image/svg+xml,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20viewBox%3D%220%200%2024%2024%22%20fill%3D%22none%22%20stroke%3D%22white%22%20stroke-width%3D%221.7%22%20stroke-linejoin%3D%22round%22%20stroke-linecap%3D%22round%22%3E%3Cpath%20d%3D%22M2%207l10-5%2010%205-10%205z%20M2%2012l10%205%2010-5M2%2017l10%205%2010-5%22%2F%3E%3C%2Fsvg%3E");
        }
        .wx-part-master-grid-header > :nth-child(3) {
            --wx-icon: url("data:image/svg+xml,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20viewBox%3D%220%200%2024%2024%22%20fill%3D%22none%22%20stroke%3D%22white%22%20stroke-width%3D%221.7%22%20stroke-linejoin%3D%22round%22%20stroke-linecap%3D%22round%22%3E%3Cpath%20d%3D%22M3%207l9-5%209%205v10l-9%205-9-5z%20M3%207l9%205%209-5M12%2012v10M8%205l9%205%22%2F%3E%3C%2Fsvg%3E");
        }
        .wx-part-master-grid-header > :nth-child(4) {
            --wx-icon: url("data:image/svg+xml,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20viewBox%3D%220%200%2024%2024%22%20fill%3D%22none%22%20stroke%3D%22white%22%20stroke-width%3D%221.7%22%20stroke-linejoin%3D%22round%22%20stroke-linecap%3D%22round%22%3E%3Cpath%20d%3D%22M3%2021V4h4v9l7-5v5l7-5v13z%20M7%2017h1m4%200h1m4%200h1%22%2F%3E%3C%2Fsvg%3E");
        }


        .wx-part-master-grid th:nth-child(1),
        .wx-part-master-grid td:nth-child(1) {
            width: 200px;
            min-width: 200px;
            max-width: 200px;
            word-break: break-all;
        }

        .wx-part-master-grid th:nth-child(2),
        .wx-part-master-grid td:nth-child(2) {
            width: 130px;
            word-break: break-all;
        }

        .wx-part-master-grid th:nth-child(4),
        .wx-part-master-grid td:nth-child(4) {
            width: 160px;
            min-width: 160px;
            max-width: 160px;
        }

        .wx-part-master-grid th:nth-child(3),
        .wx-part-master-grid td:nth-child(3) {
            width: 300px;
            min-width: 300px;
            max-width: 300px;
            white-space: normal;
            word-break: break-all;
        }

        .wx-bushing-details {
            min-width: 300px;
            width: 300px;
            max-width: 300px;
            text-align: center;
            vertical-align: top;
            white-space: normal;
            line-height: 1.7;
        }

        .wx-bushing-supplier {
            min-width: 160px;
            width: 160px;
            max-width: 160px;
            text-align: center;
            vertical-align: top;
            white-space: normal;
            line-height: 1.7;
        }
    </style>
</asp:Content>
