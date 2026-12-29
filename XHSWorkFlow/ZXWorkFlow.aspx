<%@ Page Language="C#" CodePage="65001" CodeBehind="ZXWorkFlow.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.ZXWorkFlow" MasterPageFile="~/DefaultPDASub.Master" %>
<asp:Content ID="PdaContent" ContentPlaceHolderID="contentHolder" runat="server">
    <asp:ScriptManager ID="PdaScriptManager" runat="server" />
    <asp:UpdatePanel ID="upPdaContent" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <style type="text/css">
                .workflow-section{margin:8px;padding:10px;border-radius:6px;background:#fff;border:1px solid #d8dee5}.workflow-section h2{margin:0 0 8px;font-size:18px}
                .workflow-scan-dock{position:sticky;top:0;z-index:10;margin:8px;padding:10px;background:#f4f6f8}.workflow-state{display:block;padding:13px 10px;border-radius:6px;color:#fff;text-align:center;font-size:22px;font-weight:800;background:#1769aa}
                .workflow-scan{width:100%;min-height:58px;padding:8px;font-size:20px;border:3px solid #1769aa;border-radius:5px;background:#fffbd9}.workflow-scan:focus{outline:3px solid #ffb000;outline-offset:1px}
                .workflow-status{display:block;margin:8px;padding:10px;border-radius:4px;font-weight:700}.workflow-ok{color:#126b2e;background:#e5f6ea}.workflow-error{color:#a51d18;background:#fde9e7}
                .workflow-grid{width:100%;table-layout:fixed;border-collapse:collapse;font-size:13px}.workflow-grid th{background:#e8edf2;white-space:nowrap}.workflow-grid th,.workflow-grid td{padding:7px 4px;border:1px solid #cbd5df;vertical-align:top;word-break:break-all}.workflow-grid-input{width:100%;box-sizing:border-box;min-height:36px;padding:4px;font-size:14px}
                .workflow-action{width:100%;min-height:52px;margin-top:10px;border:0;border-radius:5px;font-size:18px;font-weight:700;background:#1769aa;color:#fff}.workflow-empty{padding:14px;text-align:center;color:#6b7280}
            </style>
            <div class="workflow-scan-dock">
                <asp:Label ID="labScanState" runat="server" CssClass="workflow-state" Text="等待扫描 QRCode"></asp:Label>
                <asp:TextBox ID="txtQRCode" runat="server" CssClass="workflow-scan" AutoPostBack="true" OnTextChanged="txtQRCode_TextChanged"></asp:TextBox>
            </div>
            <asp:Label ID="labMessage" runat="server" CssClass="workflow-status" Visible="false" />
            <div class="workflow-section">
                <h2>ZX 待处理工序</h2>
                <asp:GridView ID="gvPartProcesses" runat="server" CssClass="workflow-grid" AutoGenerateColumns="false" EmptyDataText="暂无待处理工序。" ShowHeaderWhenEmpty="true">
                    <Columns>
                        <asp:BoundField DataField="RowNumber" HeaderText="序号" HeaderStyle-Width="8%" />
                        <asp:BoundField DataField="Customer" HeaderText="客户" HeaderStyle-Width="16%" />
                        <asp:BoundField DataField="PartNo_Id" HeaderText="零件编号" HeaderStyle-Width="30%" />
                        <asp:TemplateField HeaderText="替换QRCode" HeaderStyle-Width="46%">
                            <ItemTemplate>
                                <asp:TextBox ID="txtReplaceQRCode" runat="server" Text='<%# Eval("ReplaceQRCode") %>' CssClass="workflow-grid-input" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
                <asp:Button ID="btnSave" runat="server" Text="保存二维码修改" CssClass="workflow-action" Visible="false" CausesValidation="false" OnClick="btnSave_Click" />
            </div>
        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="txtQRCode" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="btnSave" EventName="Click" />
        </Triggers>
    </asp:UpdatePanel>
</asp:Content>
<asp:Content ID="PdaScripts" ContentPlaceHolderID="JSHolder" runat="server">
    <script type="text/javascript">
        (function(){
            var busy=false;
            function scan(){return document.getElementById('<%=txtQRCode.ClientID%>')}
            function focusScan(){var e=scan();if(e){e.focus();try{e.select()}catch(x){}}}
            function wire(){var e=scan();if(!e||e.getAttribute('data-workflow-wired')==='1')return;e.setAttribute('data-workflow-wired','1');e.setAttribute('autocomplete','off');e.setAttribute('autocorrect','off');e.setAttribute('autocapitalize','off');e.setAttribute('spellcheck','false');e.onkeydown=function(ev){ev=ev||window.event;if((ev.which||ev.keyCode)===13){ev.preventDefault();if(busy)return false;busy=true;__doPostBack('<%=txtQRCode.UniqueID%>','');return false}}}
            function ready(){wire();window.setTimeout(focusScan,40)}
            if(window.Sys&&Sys.WebForms){var p=Sys.WebForms.PageRequestManager.getInstance();p.add_beginRequest(function(){busy=true});p.add_endRequest(function(){busy=false;ready()})}
            if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',ready);else ready();
        })();
    </script>
</asp:Content>
