using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using XHS.Model;
using XHS.service.PurchaseOrder;

namespace ModuleWorkFlow
{
    /// <summary>
    /// OTWB 供应商 PDF 上传页面。当前阶段只保存采购订单，不保存 tb_ShippingGoods。
    /// </summary>
    public partial class OTWBShippingGoodsUpload : Page
    {
        protected string menuname = "OTWB出货标签导入";
        private const string MenuId = "B01";

        private void Page_Load(object sender, EventArgs e)
        {
            if (!ModuleWorkFlow.BLL.Private.checkPrivate(this, MenuId, "PADD")) return;
            if (Session["userid"] == null)
            {
                Response.Redirect("login.aspx");
                return;
            }

            if (Master is DefaultSub master) master.Menuname = menuname;
        }

        protected void btn_upload_Click(object sender, EventArgs e)
        {
            if (!FileUploadOTWB.HasFile)
            {
                ShowMessage("请选择 OTWB PDF 文件。");
                return;
            }

            if (!string.Equals(Path.GetExtension(FileUploadOTWB.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            {
                ShowMessage("只允许上传 PDF 文件。");
                return;
            }

            string uploadPath = GetUploadPath();
            Directory.CreateDirectory(uploadPath);
            string fileName = string.Format("{0}_{1}", DateTime.Now.ToString("yyyyMMddHHmmssfff"), Path.GetFileName(FileUploadOTWB.FileName));
            string fullName = Path.Combine(uploadPath, fileName);
            FileUploadOTWB.SaveAs(fullName);
            Label_FileName.Text = HttpUtility.HtmlEncode(FileUploadOTWB.FileName);

            try
            {
                PurchaseOrderLayoutConfig purchaseOrderConfig = LoadPurchaseOrderConfig();
                OTWBShippingParseResult parseResult = new OTWBShippingLabelPdfParser().Parse(fullName, purchaseOrderConfig);
                if (!parseResult.Success)
                {
                    ShowMessage(string.Join("<br />", parseResult.Warnings.ToArray()));
                    return;
                }

                string purchaseOrderNo = parseResult.PurchaseOrder.PurchaseOrderNo.Trim();
                XHS.BLL.PurchaseOrder purchaseOrderService = new XHS.BLL.PurchaseOrder();
                if (purchaseOrderService.Exists(parseResult.PurchaseOrder.CustomerAbbr, purchaseOrderNo, parseResult.PurchaseOrder.Version, string.Empty))
                {
                    ShowMessage(string.Format("采购订单“{0}”已经存在，未重复保存。", purchaseOrderNo));
                    return;
                }

                purchaseOrderService.SavePurchaseOrder(parseResult.PurchaseOrder);
                ShowMessage(string.Format("解析并保存成功：{0} 页，{1} 条采购订单明细。未写入出货货品表。", parseResult.PageCount, parseResult.Labels.Count));
            }
            catch (Exception ex)
            {
                ShowMessage("OTWB PDF 处理失败：" + ex.Message);
            }
        }

        private string GetUploadPath()
        {
            string configuredPath = ConfigurationManager.AppSettings["OTWBShippingPdfUploadPath"];
            if (string.IsNullOrWhiteSpace(configuredPath)) throw new ApplicationException("未配置 OTWBShippingPdfUploadPath。 ");
            return configuredPath.StartsWith("~", StringComparison.Ordinal) ? Server.MapPath(configuredPath) : configuredPath;
        }

        private PurchaseOrderLayoutConfig LoadPurchaseOrderConfig()
        {
            string configPath = Server.MapPath("~/Config/OTWB/PurchaseOrder.json");
            return File.Exists(configPath) ? new PurchaseOrderConfigLoader().Load(configPath) : null;
        }

        private void ShowMessage(string message)
        {
            Label_Message.Text = message;
            string alertMessage = HttpUtility.HtmlDecode(message).Replace("<br />", "\n").Replace("<br/>", "\n").Replace("<br>", "\n");
            ClientScript.RegisterStartupScript(GetType(), "OTWBShippingGoodsUploadMessage", "showMessageModal('" + HttpUtility.JavaScriptStringEncode(alertMessage) + "');", true);
        }

        protected override void OnInit(EventArgs e)
        {
            InitializeComponent();
            base.OnInit(e);
        }

        private void InitializeComponent()
        {
            Load += new EventHandler(Page_Load);
        }
    }
}
