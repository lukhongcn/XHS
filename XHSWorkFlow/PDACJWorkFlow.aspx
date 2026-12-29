<%@ Page Language="C#" CodePage="65001" CodeBehind="PDACJWorkFlow.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.PDACJWorkFlow" MasterPageFile="~/DefaultPDASub.Master" %>
<asp:Content ID="PdaContent" ContentPlaceHolderID="contentHolder" runat="server">
    <asp:ScriptManager ID="PdaScriptManager" runat="server" />
    <asp:UpdatePanel ID="upPdaContent" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <style type="text/css">
                .workflow-section{margin:8px;padding:10px;border-radius:6px;background:#fff;border:1px solid #d8dee5}.workflow-section h2{margin:0 0 8px;font-size:18px}
                .workflow-scan-dock{position:sticky;top:0;z-index:10;margin:8px;padding:10px;background:#f4f6f8}.workflow-state{display:block;padding:13px 10px;border-radius:6px;color:#fff;text-align:center;font-size:22px;font-weight:800;background:#1769aa}
                .workflow-scan{width:100%;min-height:58px;padding:8px;font-size:20px;border:3px solid #1769aa;border-radius:5px;background:#fffbd9}.workflow-scan:focus{outline:3px solid #ffb000;outline-offset:1px}
                .workflow-status{display:block;margin:8px;padding:10px;border-radius:4px;font-weight:700}.workflow-ok{color:#126b2e;background:#e5f6ea}.workflow-error{color:#a51d18;background:#fde9e7}
                .workflow-fields{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px}.workflow-field{padding:7px;border:1px solid #c9d2dc;border-radius:4px;background:#f5f7f9;word-break:break-all}.workflow-field label{display:block;margin-bottom:3px;font-weight:700;color:#45515d}.workflow-field span{display:block;min-height:22px}.workflow-modal-fields{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px;margin-bottom:10px}.workflow-modal-fields>div{padding:7px;border:1px solid #c9d2dc;border-radius:4px;background:#f5f7f9;word-break:break-all}.workflow-modal-fields label{display:block;margin-bottom:3px;font-weight:700;color:#45515d}.workflow-modal-fields span{display:block;min-height:22px}
                .workflow-grid{width:100%;table-layout:fixed;border-collapse:collapse;font-size:13px}.workflow-grid th{background:#e8edf2;white-space:nowrap}.workflow-grid th,.workflow-grid td{padding:7px 4px;border:1px solid #cbd5df;vertical-align:top;word-break:break-all}.workflow-grid-input{width:100%;box-sizing:border-box;min-height:34px;padding:4px;font-size:14px}.workflow-grid-input option[value='RECHECK']{background:#4CAF50;color:#fff}.workflow-grid-input option[value='SCRAP']{background:#F44336;color:#fff}.workflow-grid-input option[value='PACK']{background:#2196F3;color:#fff}
                .workflow-actions-grid{display:block!important;width:100%!important;margin:0!important;padding:0!important;table-layout:fixed;font-size:0}.workflow-actions-grid tbody{display:block!important;width:100%!important;margin:0!important;padding:0!important;white-space:nowrap}.workflow-actions-grid tr{display:inline-block!important;width:calc(33.333% - 6px)!important;margin:0 8px 0 0!important;padding:0!important;vertical-align:top}.workflow-actions-grid tr:last-child{margin-right:0!important}.workflow-actions-grid td{display:block!important;width:100%!important;margin:0!important;padding:0!important;border:0}.workflow-actions-grid .workflow-action{min-height:48px;margin-top:0;padding:6px 2px;font-size:16px;white-space:nowrap}
                .workflow-modal-mask{position:fixed;inset:0;z-index:1000;display:flex;align-items:center;justify-content:center;padding:12px;background:rgba(0,0,0,.62)}.workflow-modal{width:min(100%,640px);max-width:640px;padding:18px;border-radius:8px;background:#fff;box-shadow:0 8px 24px rgba(0,0,0,.35)}.workflow-modal h3{margin:0 0 12px;color:#17324d;font-size:24px}.workflow-modal label{display:block;margin:10px 0 4px;font-weight:700}.workflow-reason{width:100%;min-height:70px;padding:8px;border:1px solid #c9d2dc;border-radius:4px}.workflow-action-select{width:100%;min-height:46px;padding:6px;border:1px solid #9aa4af;border-radius:4px;background:#fff;font-size:18px}.workflow-action{width:100%;min-height:52px;margin-top:8px;border:0;border-radius:5px;font-size:18px;font-weight:700;background:#1769aa;color:#fff}.workflow-cancel{background:#6b7280}.workflow-empty{padding:14px;text-align:center;color:#6b7280}
                @media(max-width:360px){.workflow-fields{grid-template-columns:1fr}}
            </style>
            <div class="workflow-scan-dock">
                <asp:Label ID="labScanState" runat="server" CssClass="workflow-state" Text="等待扫描 QRCode"></asp:Label>
                <asp:TextBox ID="txtQRCode" runat="server" CssClass="workflow-scan" AutoPostBack="true" OnTextChanged="txtQRCode_TextChanged"></asp:TextBox>
            </div>
            <asp:Label ID="labMessage" runat="server" CssClass="workflow-status" />
            <div class="workflow-section">
                <h2>待判工序</h2>
                <asp:GridView ID="gvPartProcesses" runat="server" CssClass="workflow-grid" AutoGenerateColumns="false" EmptyDataText="暂无待判工序。" ShowHeaderWhenEmpty="true" OnRowDataBound="gvPartProcesses_RowDataBound">
                    <Columns>
                        <asp:BoundField DataField="RowNumber" HeaderText="序号" HeaderStyle-Width="8%" />
                        <asp:BoundField DataField="Customer" HeaderText="客户" HeaderStyle-Width="16%" />
                        <asp:BoundField DataField="PartNo_Id" HeaderText="零件编号" HeaderStyle-Width="28%" />
                        <asp:TemplateField HeaderText="替换QRCode" HeaderStyle-Width="30%">
                            <ItemTemplate>
                                <asp:TextBox ID="txtReplaceQRCode" runat="server"
                                    Text='<%# Eval("ReplaceQRCode") %>' CssClass="workflow-grid-input" />
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="ProcessNo" HeaderText="ProcessNo" Visible="false" />
                        <asp:BoundField DataField="PLCProcessNo" HeaderText="PLC ProcessNo" Visible="false" />
                        <asp:TemplateField HeaderText="操作" HeaderStyle-Width="18%">
                            <ItemTemplate>
                                <asp:DropDownList ID="ddlAction" runat="server" CssClass="workflow-grid-input"
                                    SelectedValue='<%# Eval("ActionCode") %>'>
                                    <asp:ListItem Text="重检" Value="RECHECK" />
                                    <asp:ListItem Text="报废" Value="SCRAP" />
                                    <asp:ListItem Text="装箱" Value="PACK" />
                                </asp:DropDownList>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
                <asp:Button ID="btnSave" runat="server" Text="保存" CssClass="workflow-action"
                    Visible="false" CausesValidation="false" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="取消" CssClass="workflow-action workflow-cancel"
                    Visible="false" CausesValidation="false" OnClick="btnCancel_Click" />
            </div>
            <asp:Panel ID="pnlActionModal" runat="server" CssClass="workflow-modal-mask" Visible="false" role="dialog" aria-modal="true">
                <div class="workflow-modal">
                    <asp:Label ID="labModalMessage" runat="server" CssClass="workflow-status workflow-error" Text="请选择处理动作" />
                    <asp:Button ID="btnModalRecheck" runat="server" Text="重检" CommandName="RECHECK"
                        CssClass="workflow-action" style="background-color:#4CAF50;color:#FFFFFF;"
                        CausesValidation="false" OnClick="ModalAction_Click" />
                    <asp:Button ID="btnModalScrap" runat="server" Text="报废" CommandName="SCRAP"
                        CssClass="workflow-action" style="background-color:#F44336;color:#FFFFFF;"
                        CausesValidation="false" OnClick="ModalAction_Click" />
                    <asp:Button ID="btnModalPack" runat="server" Text="装箱" CommandName="PACK"
                        CssClass="workflow-action" style="background-color:#2196F3;color:#FFFFFF;"
                        CausesValidation="false" OnClick="ModalAction_Click" />
                </div>
            </asp:Panel>
            <asp:HiddenField ID="hidPartNoId" runat="server" />
            <asp:HiddenField ID="hidPartProcessId" runat="server" />
            <asp:HiddenField ID="hidScannedCode" runat="server" />
        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="txtQRCode" EventName="TextChanged" />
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
            window.colorWorkflowAction=function(select){
                if(!select)return;
                var colors={RECHECK:'#4CAF50',SCRAP:'#F44336',PACK:'#2196F3'};
                var code=select.value||'';
                select.style.backgroundColor=colors[code]||'#fff';
                select.style.color=code?'#fff':'#111';
            };
            window.chooseWorkflowAction=function(code){
                var selects=document.querySelectorAll('select[id$="ddlAction"]');
                var select=selects.length?selects[selects.length-1]:null;
                if(select){select.value=code;window.colorWorkflowAction(select);}
                var modal=document.getElementById('<%=pnlActionModal.ClientID%>');
                if(modal)modal.style.display='none';
                var state=document.getElementById('<%=labScanState.ClientID%>');
                if(state)state.innerHTML='已选择'+(code==='RECHECK'?'重检':code==='SCRAP'?'报废':'装箱')+'，请点击保存';
            };
            function wireActionSelect(){
                var selects=document.querySelectorAll('select[id$="ddlAction"]');
                for(var i=0;i<selects.length;i++){
                    window.colorWorkflowAction(selects[i]);
                    selects[i].onchange=function(){window.colorWorkflowAction(this)};
                }
            }
            var originalReady=ready;
            ready=function(){originalReady();wireActionSelect()};
            if(window.Sys&&Sys.WebForms){var p=Sys.WebForms.PageRequestManager.getInstance();p.add_beginRequest(function(){busy=true});p.add_endRequest(function(){busy=false;ready()})}
            if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',ready);else ready();
        })();
    </script>
</asp:Content>
