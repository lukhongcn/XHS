using System;
using System.Collections.Generic;
using System.Web.UI;
using System.Web.UI.WebControls;
using BLL;
using ModuleWorkFlow.BLL;
using XHS.Model;

namespace ModuleWorkFlow
{
    public partial class OTWBShippingGoodsUploadList : Page
    {
        private const string MenuId = "B01";
        private const string CustomerAbbr = "QR";
        protected string menuname = "OTWB出货标签导入";
        private readonly XHS.BLL.PurchaseOrder purchaseOrderService = new XHS.BLL.PurchaseOrder();

        private void Page_Load(object sender, EventArgs e)
        {
            if (!Private.checkPrivate(this, MenuId, "PQUERY")) return;
            if (Session["userid"] == null)
            {
                Response.Redirect("login.aspx");
                return;
            }

            if (Master is DefaultSub master) master.Menuname = menuname;
            if (!IsPostBack) BindLatestData();
        }

        protected void lnkbutton_search_Click(object sender, EventArgs e)
        {
            MainDataGrid.CurrentPageIndex = 0;
            BindData();
        }

        protected void MainDataGrid_PageIndexChanged(object source, DataGridPageChangedEventArgs e)
        {
            MainDataGrid.CurrentPageIndex = e.NewPageIndex;
            BindData();
        }

        private void BindData()
        {
            List<PurchaseOrderInfo> orders = purchaseOrderService.SearchPurchaseOrders(
                CustomerAbbr,
                (TextBox_PurchaseOrderNo.Text ?? string.Empty).Trim(),
                string.Empty);
            BindOrderRows(orders);
            Label_Message.Text = string.Format("共查询到 {0} 条 OTWB 采购订单。", orders.Count);
        }

        private void BindLatestData()
        {
            List<PurchaseOrderInfo> orders = purchaseOrderService.GetLatestPurchaseOrders(CustomerAbbr);
            MainDataGrid.CurrentPageIndex = 0;
            BindOrderRows(orders);
            Label_Message.Text = orders.Count == 0
                ? "暂无 OTWB 采购订单。"
                : "默认显示最后一个 OTWB 采购订单。";
        }

        private void BindOrderRows(List<PurchaseOrderInfo> orders)
        {
            List<OTWBOrderDetailRow> rows = new List<OTWBOrderDetailRow>();
            foreach (PurchaseOrderInfo order in orders ?? new List<PurchaseOrderInfo>())
            {
                if (order == null || !order.Id.HasValue || order.Id.Value <= 0) continue;
                PurchaseOrderInfo detailOrder = purchaseOrderService.GetPurchaseOrderById(order.Id.Value);
                foreach (PurchaseOrderItemInfo item in detailOrder == null ? new List<PurchaseOrderItemInfo>() : detailOrder.DeliveryItems)
                {
                    rows.Add(OTWBOrderDetailRow.Create(order, item));
                }
            }

            MainDataGrid.DataSource = rows;
            MainDataGrid.DataBind();
        }

        private sealed class OTWBOrderDetailRow
        {
            public string PurchaseOrderNo { get; private set; }
            public string OrderType { get; private set; }
            public string Version { get; private set; }
            public string ReceiveDock { get; private set; }
            public string LineNo { get; private set; }
            public string PartNo { get; private set; }
            public string PartDescription { get; private set; }
            public string RequiredDate { get; private set; }
            public string RequiredQuantity { get; private set; }
            public string ReceivedQuantity { get; private set; }
            public string Unit { get; private set; }
            public string PackageQuantity { get; private set; }
            public string PackageCapacity { get; private set; }
            public string RequiredBoxQuantity { get; private set; }

            public static OTWBOrderDetailRow Create(PurchaseOrderInfo order, PurchaseOrderItemInfo item)
            {
                return new OTWBOrderDetailRow
                {
                    PurchaseOrderNo = Safe(order.PurchaseOrderNo),
                    OrderType = Safe(order.OrderType),
                    Version = Safe(order.Version),
                    ReceiveDock = Safe(!string.IsNullOrWhiteSpace(order.DockName) ? order.DockName : order.DockNo),
                    LineNo = Safe(item.LineNo),
                    PartNo = Safe(item.PartNo),
                    PartDescription = Safe(item.PartDescription),
                    RequiredDate = FormatDate(item.RequiredDate),
                    RequiredQuantity = FormatNumber(item.DeliveryQuantity),
                    ReceivedQuantity = FormatNumber(item.ReceivedQuantity),
                    Unit = Safe(item.Unit),
                    PackageQuantity = FormatNumber(item.PackageQuantity),
                    PackageCapacity = FormatNumber(item.PackageCapacity),
                    RequiredBoxQuantity = FormatNumber(item.RequiredBoxQuantity)
                };
            }

            private static string Safe(string value) { return value == null ? string.Empty : value.Trim(); }
            private static string FormatDate(DateTime? value) { return value.HasValue ? value.Value.ToString("yyyy-MM-dd") : string.Empty; }
            private static string FormatNumber(decimal? value) { return value.HasValue ? value.Value.ToString("0.###") : string.Empty; }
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
