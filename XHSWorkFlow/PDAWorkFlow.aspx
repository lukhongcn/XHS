<%@ Page Language="C#" CodePage="65001" CodeBehind="PDAWorkFlow.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.PDAWorkFlow" MasterPageFile="~/DefaultPDASub.Master" %>
<asp:Content ID="PdaContent" ContentPlaceHolderID="contentHolder" runat="server">
    <asp:ScriptManager ID="PdaScriptManager" runat="server" />
    <asp:UpdatePanel ID="upPdaContent" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <style type="text/css">
                .pda-section{margin:8px;padding:10px;border-radius:6px;background:#fff;border:1px solid #d8dee5}.pda-section h2{margin:0 0 8px;font-size:18px}
                .pda-dock{position:sticky;top:0;z-index:10;margin:8px;padding:10px;background:#f4f6f8}.pda-state{display:block;padding:13px 10px;border-radius:6px;color:#fff;text-align:center;font-size:21px;font-weight:800;background:#1769aa}
                .pda-scan{width:100%;min-height:58px;padding:8px;font-size:20px;border:3px solid #1769aa;border-radius:5px;background:#fffbd9}.pda-scan:focus{outline:3px solid #ffb000;outline-offset:1px}
                .pda-message{display:block;margin:8px;padding:10px;border-radius:4px;font-weight:700}.pda-ok{color:#126b2e;background:#e5f6ea}.pda-error{color:#a51d18;background:#fde9e7}
                .pda-summary{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:6px}.pda-summary div{padding:7px;border:1px solid #c9d2dc;border-radius:4px;background:#f5f7f9;word-break:break-all}.pda-summary label{display:block;margin-bottom:3px;font-weight:700;color:#45515d}.pda-summary span{display:block;min-height:22px}
                .pda-grid{width:100%;table-layout:fixed;border-collapse:collapse;font-size:13px}.pda-grid th{background:#e8edf2;white-space:nowrap}.pda-grid th,.pda-grid td{padding:7px 4px;border:1px solid #cbd5df;vertical-align:top;word-break:break-all}.pda-grid-input{width:100%;box-sizing:border-box;min-height:36px;padding:4px;font-size:14px}
                .pda-actions{display:flex;gap:8px}.pda-button{flex:1;min-height:50px;margin-top:10px;border:0;border-radius:5px;font-size:18px;font-weight:700;background:#1769aa;color:#fff}.pda-button-unbind{background:#a51d18}.pda-button:disabled{background:#9ca3af;color:#e5e7eb;cursor:not-allowed}
                @media(max-width:600px){.pda-summary{grid-template-columns:repeat(2,minmax(0,1fr))}.pda-actions{display:block}}
            </style>
            <div class="pda-dock">
                <asp:Label ID="labScanState" runat="server" CssClass="pda-state" Text="等待扫描标签二维码"></asp:Label>
                <asp:TextBox ID="txtQRCode" runat="server" CssClass="pda-scan" AutoPostBack="true" OnTextChanged="txtQRCode_TextChanged"></asp:TextBox>
            </div>
            <asp:Label ID="labMessage" runat="server" CssClass="pda-message" Visible="false" />
            <div class="pda-section">
                <h2>当前包装信息</h2>
                <div class="pda-summary">
                    <div><label>品号</label><span><asp:Literal ID="litPartNo" runat="server" /></span></div>
                    <div><label>批号</label><span><asp:Literal ID="litBatchNo" runat="server" /></span></div>
                    <div><label>包装数量</label><span><asp:Literal ID="litPackageQty" runat="server" /></span></div>
                    <div><label>已扫描数量</label><span><asp:Literal ID="litScannedQty" runat="server" /></span></div>
                </div>
            </div>
            <div class="pda-section">
                <h2>零件二维码明细</h2>
                <asp:GridView ID="gvPartProcesses" runat="server" CssClass="pda-grid" AutoGenerateColumns="false" EmptyDataText="暂无零件二维码。" ShowHeaderWhenEmpty="true">
                    <Columns>
                        <asp:BoundField DataField="RowNumber" HeaderText="序号" HeaderStyle-Width="8%" />
                        <asp:BoundField DataField="PartNo_Id" HeaderText="QRCode" HeaderStyle-Width="35%" />
                        <asp:TemplateField HeaderText="替换QRCode" HeaderStyle-Width="38%">
                            <ItemTemplate><asp:TextBox ID="txtReplaceQRCode" runat="server" Text='<%# Eval("ReplaceQRCode") %>' CssClass="pda-grid-input" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="ProcessNo" HeaderText="ProcessNo" Visible="false" />
                    </Columns>
                </asp:GridView>
                <div class="pda-actions">
                    <asp:Button ID="btnUnbind" runat="server" Text="解除绑定" CssClass="pda-button pda-button-unbind" Visible="false" CausesValidation="false" OnClick="btnUnbind_Click" />
                    <asp:Button ID="btnSave" runat="server" Text="装箱" CssClass="pda-button" Visible="false" CausesValidation="false" OnClick="btnSave_Click" />
                </div>
            </div>
            <asp:HiddenField ID="hidPartScanCount" runat="server" />
            <asp:HiddenField ID="hidPackageQty" runat="server" />
        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="txtQRCode" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="btnUnbind" EventName="Click" />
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
            function wire(){var e=scan();if(!e||e.getAttribute('data-pda-wired')==='1')return;e.setAttribute('data-pda-wired','1');e.setAttribute('autocomplete','off');e.setAttribute('autocorrect','off');e.setAttribute('autocapitalize','off');e.setAttribute('spellcheck','false');e.onkeydown=function(ev){ev=ev||window.event;if((ev.which||ev.keyCode)===13){ev.preventDefault();if(busy)return false;busy=true;__doPostBack('<%=txtQRCode.UniqueID%>','');return false}}}
            function wireReplacementInputs(){var inputs=document.querySelectorAll('.pda-grid-input');for(var i=0;i<inputs.length;i++){var e=inputs[i];if(e.getAttribute('data-pda-replacement-wired')==='1')continue;e.setAttribute('data-pda-replacement-wired','1');e.onkeydown=function(ev){ev=ev||window.event;if((ev.which||ev.keyCode)!==13)return true;ev.preventDefault();if(ev.stopPropagation)ev.stopPropagation();return false}}}
            function ready(){wire();wireReplacementInputs();window.setTimeout(focusScan,50)}
            if(window.Sys&&Sys.WebForms){var p=Sys.WebForms.PageRequestManager.getInstance();p.add_beginRequest(function(){busy=true});p.add_endRequest(function(){busy=false;ready()})}
            if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',ready);else ready();
        })();
    </script>
</asp:Content>
