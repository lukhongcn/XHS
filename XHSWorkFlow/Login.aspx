<%@ Page language="c#" CodePage="65001" Codebehind="Login.aspx.cs" AutoEventWireup="false" Inherits="ModuleWorkFlow.Login" %>
<!DOCTYPE html>
<html lang="zh-CN">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>金鸿顺追溯系统 - 登录</title>
    <link rel="icon" type="image/x-icon" href="images/jinhs.ico" />
    <link rel="stylesheet" href="css/login.css?v=20261215-13" />
</head>
<body class="xhs-login">
    <form id="Form1" method="post" runat="server">
        <main class="login-shell">
            <section class="login-visual" aria-label="金鸿顺生产基地">
                <div class="login-visual-art" aria-hidden="true"></div>
                <div class="login-visual-overlay" aria-hidden="true"></div>
                <div class="visual-content">
                    <div class="brand-lockup">
                        <img src="images/jinhs-blue.png" alt="金鸿顺 JHS" class="brand-logo" />
                        <span class="brand-divider" aria-hidden="true"></span>
                        <div>
                            <div class="brand-slogan">精益制造 · 智造赋能</div>
                            <div class="brand-slogan-en">Lean Manufacturing · Intelligent Manufacturing</div>
                        </div>
                    </div>
                    <div class="visual-heading">
                        <h1>生产基地</h1>
                        <p>Production Base</p>
                    </div>
                    <div class="visual-caption">
                        <span class="caption-line"></span>
                        <span>张家港 · 长沙 · 福州</span>
                    </div>
                </div>
                <div class="visual-tech-lines" aria-hidden="true"></div>
            </section>

            <section class="login-panel" aria-labelledby="login-title">
                <div class="login-card">
                    <div class="login-card-heading">
                        <span class="heading-mark" aria-hidden="true"></span>
                        <p class="eyebrow">JHS DIGITAL MANUFACTURING</p>
                        <h2 id="login-title" class="visually-hidden">追溯系统 Traceability System</h2>
                        <img src="images/login-system-title.png" alt="追溯系统 Traceability System" class="login-title-image" />
                    </div>

                    <div class="login-fields">
                        <label class="field-label" for="TextBox_UserName">用户名</label>
                        <div class="field-wrap">
                            <span class="field-icon user-icon" aria-hidden="true"></span>
                            <asp:TextBox ID="TextBox_UserName" runat="server" CssClass="login-input" placeholder="请输入用户名" autocomplete="username"></asp:TextBox>
                        </div>

                        <label class="field-label" for="HTML_Password">密码</label>
                        <div class="field-wrap">
                            <span class="field-icon password-icon" aria-hidden="true"></span>
                            <input type="password" name="HTML_Password" runat="server" id="HTML_Password" class="login-input password-input" placeholder="请输入密码" autocomplete="current-password" />
                            <button type="button" class="password-toggle" aria-label="显示密码" aria-pressed="false">显示</button>
                        </div>
                    </div>

                    <div class="login-options">
                        <span class="option-note">请输入账号和密码登录系统</span>
                    </div>

                    <asp:Button ID="Button_Login" runat="server" Text="登录" CssClass="login-submit" />
                    <input type="reset" value="" class="login-reset" aria-label="重置输入" />

                    <div class="login-message" role="alert">
                        <asp:Label ID="Label_Message" runat="server"></asp:Label>
                    </div>
                    <asp:Label ID="lab_Version" runat="server" CssClass="login-version"></asp:Label>
                </div>
            </section>
        </main>
    </form>
    <script>
        (function () {
            var password = document.getElementById('HTML_Password');
            var toggle = document.querySelector('.password-toggle');
            if (!password || !toggle) return;
            toggle.addEventListener('click', function () {
                var visible = password.type === 'text';
                password.type = visible ? 'password' : 'text';
                toggle.textContent = visible ? '显示' : '隐藏';
                toggle.setAttribute('aria-label', visible ? '显示密码' : '隐藏密码');
                toggle.setAttribute('aria-pressed', String(!visible));
            });
        }());
    </script>
</body>
</html>
