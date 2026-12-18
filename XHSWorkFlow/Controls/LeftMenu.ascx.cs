using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using ModuleWorkFlow.Model;

namespace ModuleWorkFlow.Controls
{
    public partial class LeftMenu : UserControl
    {
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            string user = Convert.ToString(Session["userid"]);
            if (!Convert.ToBoolean(Session["islogin"]) || string.IsNullOrEmpty(user))
            {
                Response.Redirect(ResolveUrl("~/Login.aspx"));
                return;
            }

            UserName.Text = new BLL.User().getUserInfoByusername(user).Name;
            string menu = Request.QueryString["menu"] ?? System.Configuration.ConfigurationManager.AppSettings["menu"];
            bool admin = Convert.ToBoolean(Session["isadmin"]);
            var service = new BLL.PartTmenu();
            var rows = service.GetMenuByPrivate(user, admin, menu).Cast<PartTmenuInfo>().ToList();
            if (!rows.Any(IsLink))
            {
                rows = service.GetMenuByPrivate(Convert.ToInt32(Session["departmentid"]), admin, menu)
                    .Cast<PartTmenuInfo>().ToList();
            }
            MenuItems.Text = BuildMenuHtml(rows);
        }

        private static bool IsLink(PartTmenuInfo item)
        {
            return !string.IsNullOrWhiteSpace(item.Url) && item.Url.Trim() != "-";
        }

        private string BuildMenuHtml(List<PartTmenuInfo> rows)
        {
            var items = rows.GroupBy(x => x.Id).Select(g => g.First()).ToList();
            var ids = new HashSet<int>(items.Select(x => x.Id));
            var children = items.ToLookup(x => x.ParentId);
            var visited = new HashSet<int>();
            var html = new StringBuilder();
            foreach (var root in items.Where(x => !ids.Contains(x.ParentId) || x.ParentId == x.Id))
                AppendItem(html, root, children, visited, 0);
            return html.Length == 0 ? "<p>暂无可用菜单</p>" : html.ToString();
        }

        private void AppendItem(StringBuilder html, PartTmenuInfo item, ILookup<int, PartTmenuInfo> children,
            HashSet<int> visited, int depth)
        {
            if (!visited.Add(item.Id)) return;
            var nested = new StringBuilder();
            foreach (var child in children[item.Id])
                AppendItem(nested, child, children, visited, depth + 1);

            string title = HttpUtility.HtmlEncode(item.Menuname);
            string level = " style=\"--level:" + depth + "\"";
            if (nested.Length > 0)
            {
                html.Append("<details data-id=\"").Append(item.Id).Append("\"><summary").Append(level)
                    .Append(">").Append(title).Append("</summary>");
            }
            if (IsLink(item))
            {
                string path = item.Url.Trim().Replace('\\', '/');
                Uri url;
                if (Uri.TryCreate(Request.Url, path.StartsWith("~/") ? path.Substring(2) : path,
                    out url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps))
                {
                    html.Append("<a target=\"main\" href=\"").Append(HttpUtility.HtmlAttributeEncode(url.AbsoluteUri))
                        .Append("\"").Append(level).Append(">").Append(title).Append("</a>");
                }
            }
            if (nested.Length > 0) html.Append(nested).Append("</details>");
        }
    }
}
