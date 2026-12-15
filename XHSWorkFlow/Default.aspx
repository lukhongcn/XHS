<%@ Page Language="C#" CodePage="65001" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="ModuleWorkFlow.Default" %>
<%@ Register Src="~/Controls/LeftMenu.ascx" TagPrefix="uc" TagName="LeftMenu" %>
<!DOCTYPE html>
<html lang="zh-CN">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <meta http-equiv="X-UA-Compatible" content="IE=edge" />
    <title>金鸿顺追溯系统</title>
    <link rel="icon" type="image/x-icon" href="images/jinhs.ico" />
    <link rel="stylesheet" href="css/xhs-menu.css?v=20261215-toggle-position-02" />
</head>
<body>
    <div class="layout">
        <header class="topbar" aria-label="终端信息">
                <div class="topbar-brand"><img src="images/jinhs-white.png" alt="金鸿顺" /><span>生产管理</span></div>
                <div class="topbar-info">
                    <span class="topbar-item device-info" title="客户端 IP 地址">
                        <svg class="topbar-icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><rect x="3" y="4" width="18" height="12" rx="1" /><path d="M12 16v4M8 20h8" /></svg>
                        <span>设备：<span id="device-ip"><%= Server.HtmlEncode(Request.UserHostAddress) %></span></span>
                    </span>
                    <span class="topbar-item">
                        <svg class="topbar-icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><rect x="4" y="5" width="16" height="16" rx="1" /><path d="M8 3v4M16 3v4M4 10h16M8 15l3 3 5-5" /></svg>
                        <time id="current-date" aria-label="当前日期"></time>
                    </span>
                    <details class="user-menu" id="user-menu">
                        <summary aria-label="登录者菜单">
                            <svg class="topbar-icon user-icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><circle cx="12" cy="7" r="4" /><path d="M3 22v-2a9 9 0 0 1 18 0v2Z" /></svg>
                            <span><%= Server.HtmlEncode(Convert.ToString(Session["userid"])) %></span>
                        </summary>
                        <div class="user-dropdown"><a href="Login.aspx" target="_top">登出</a></div>
                    </details>
                </div>
        </header>
        <div class="app-body">
            <uc:LeftMenu runat="server" ID="Navigation" />
            <button type="button" id="toggle" aria-controls="sidebar" aria-expanded="true" title="收起菜单">‹</button>
            <div class="workspace">
                <iframe id="main" name="main" title="业务页面"></iframe>
            </div>
        </div>
    </div>
    <script src="js/xhs-menu.js?v=20261212-light-breadcrumb"></script>
</body>
</html>
