<%@ Control Language="C#" AutoEventWireup="false" CodeBehind="LeftMenu.ascx.cs" Inherits="ModuleWorkFlow.Controls.LeftMenu" %>
<nav class="sidebar" id="sidebar" aria-label="业务菜单">
    <div class="brand"><img src="images/jinhs-white.png" alt="" /><span>金鸿顺追溯系统</span></div>
    <div class="menu-scroll"><asp:Literal ID="MenuItems" runat="server" /></div>
    <asp:Literal ID="UserName" Mode="Encode" Visible="false" runat="server" />
</nav>
