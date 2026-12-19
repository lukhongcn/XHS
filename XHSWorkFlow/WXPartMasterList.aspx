<%@ Page Language="c#" CodePage="65001" CodeBehind="WXPartMasterList.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.WXPartMasterList" MasterPageFile="~/DefaultSub.Master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="contentHolder" runat="server">
    <div id="Wrapper">
        <div id="Header">
            <div class="headbox">
                <div class="linebox">
                    <a href="Default.aspx">标签管理</a>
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
                <div id="Menu">
                    <div class="menubox">
                        <div class="mod2">
                            <ul>
                                <li class="btn8">
                                    <asp:LinkButton ID="lnkbutton_search" runat="server" OnClick="lnkbutton_search_Click" ToolTip="搜索/search">搜索/search</asp:LinkButton>
                                </li>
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
                                <asp:Label ID="Label_JHSPartNo" runat="server" AssociatedControlID="TextBox_JHSPartNo" CssClass="wx-part-master-search-label">车架编号</asp:Label>
                                <asp:TextBox ID="TextBox_JHSPartNo" runat="server" CssClass="form-control custom-heighter-width text-start border-primary"></asp:TextBox>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="container mt-3 border border-primary">
                    <div class="container mt-3 wx-part-master-grid-wrapper">
                        <asp:DataGrid ID="MainDataGrid" runat="server" PageSize="20" AutoGenerateColumns="False" AllowPaging="True" CssClass="table table-striped table-bordered table-hover table-sm wx-part-master-grid" OnPageIndexChanged="MainDataGrid_PageIndexChanged">
                            <HeaderStyle HorizontalAlign="Center" VerticalAlign="Middle" CssClass="table-primary"></HeaderStyle>
                            <ItemStyle HorizontalAlign="Center" VerticalAlign="Middle" Wrap="true" CssClass="wrap-text" />
                            <Columns>
                                <asp:BoundColumn DataField="JHSPartNo" HeaderText="车架编号"></asp:BoundColumn>
                                <asp:TemplateColumn HeaderText="追溯件代码">
                                    <ItemTemplate>
                                        <%# FormatTraceCode(Eval("Remark")) %>
                                    </ItemTemplate>
                                </asp:TemplateColumn>
                                <asp:TemplateColumn HeaderText="追溯件组号">
                                    <ItemTemplate>
                                        <%# FormatTraceGroupNo(Eval("Remark")) %>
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
            min-width: 110px;
            line-height: 30px;
        }

        .wx-part-master-grid-wrapper {
            overflow-x: auto;
        }

        .wx-part-master-grid {
            min-width: 1160px;
        }

        .wx-part-master-grid th,
        .wx-part-master-grid td {
            font-size: 18px;
            padding: 12px 10px;
        }

        .wx-part-master-grid th {
            white-space: nowrap;
        }

        .wx-part-master-grid th:nth-child(1),
        .wx-part-master-grid td:nth-child(1) {
            min-width: 190px;
        }

        .wx-part-master-grid th:nth-child(2),
        .wx-part-master-grid td:nth-child(2),
        .wx-part-master-grid th:nth-child(3),
        .wx-part-master-grid td:nth-child(3) {
            min-width: 150px;
        }

        .wx-part-master-grid th:nth-child(5),
        .wx-part-master-grid td:nth-child(5) {
            min-width: 220px;
        }

        .wx-bushing-details {
            min-width: 360px;
            width: 360px;
            text-align: left;
            vertical-align: top;
            white-space: normal;
            line-height: 1.7;
        }

        .wx-bushing-supplier {
            min-width: 180px;
            width: 180px;
            text-align: left;
            vertical-align: top;
            white-space: normal;
            line-height: 1.7;
        }
    </style>
</asp:Content>
