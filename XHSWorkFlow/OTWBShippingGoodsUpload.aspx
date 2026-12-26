<%@ Page Language="c#" CodeBehind="OTWBShippingGoodsUpload.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.OTWBShippingGoodsUpload" MasterPageFile="~/DefaultSub.Master" %>

<asp:Content ID="Content1" ContentPlaceHolderID="contentHolder" runat="server">
    <div id="Wrapper">
        <div id="Header">
            <div class="headbox">
                <div class="linebox">
                    <a href="Default.aspx">生产管理</a>
                    <img src="images/arrow.png" />
                    <a href="#">OTWB出货标签导入</a>
                </div>
                <div class="logout"><a href="login.aspx" target="_parent">登出</a></div>
                <div class="clearbox"></div>
            </div>
        </div>

        <div id="Container">
            <div id="Content">
                <div class="container mt-3 border border-primary">
                    <div class="container mt-3 mb-3">
                        <asp:FileUpload ID="FileUploadOTWB" runat="server" Style="display: none;" />
                        <div id="dropArea" class="otwb-upload-drop border border-primary text-center">
                            <div class="otwb-upload-title">拖拉 OTWB 供应商 PDF 到这里</div>
                            <div class="otwb-upload-subtitle">或点击选择 PDF 文件</div>
                            <asp:Label ID="Label_FileName" runat="server" CssClass="otwb-upload-file"></asp:Label>
                        </div>
                        <div class="mt-3">
                            <asp:Button ID="btn_select" runat="server" Text="选择文件" CssClass="btn btn-outline-primary me-10" OnClientClick="openOTWBFile(); return false;" />
                            <asp:Button ID="btn_upload" runat="server" Text="解析并保存采购订单" CssClass="btn btn-primary" OnClick="btn_upload_Click" />
                        </div>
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
    <style>
        .otwb-upload-drop { min-height: 180px; padding: 42px 20px; background-color: #f8fbff; cursor: pointer; }
        .otwb-upload-drop.dragover { background-color: #eaf3ff; border-style: dashed !important; }
        .otwb-upload-title { font-size: 18px; font-weight: 600; color: #0d6efd; }
        .otwb-upload-subtitle { margin-top: 8px; color: #666; }
        .otwb-upload-file { display: block; margin-top: 14px; color: #333; }
    </style>
    <script type="text/javascript">
        function openOTWBFile() { document.getElementById('<%=FileUploadOTWB.ClientID%>').click(); }
        (function () {
            var dropArea = document.getElementById('dropArea');
            var fileInput = document.getElementById('<%=FileUploadOTWB.ClientID%>');
            var fileName = document.getElementById('<%=Label_FileName.ClientID%>');
            function setFile(files) {
                if (!files || files.length === 0) return;
                var dataTransfer = new DataTransfer();
                dataTransfer.items.add(files[0]);
                fileInput.files = dataTransfer.files;
                fileName.innerText = files[0].name;
            }
            dropArea.addEventListener('click', openOTWBFile);
            fileInput.addEventListener('change', function () { setFile(fileInput.files); });
            dropArea.addEventListener('dragover', function (event) { event.preventDefault(); dropArea.classList.add('dragover'); });
            dropArea.addEventListener('dragleave', function () { dropArea.classList.remove('dragover'); });
            dropArea.addEventListener('drop', function (event) { event.preventDefault(); dropArea.classList.remove('dragover'); setFile(event.dataTransfer.files); });
        })();
    </script>
</asp:Content>
