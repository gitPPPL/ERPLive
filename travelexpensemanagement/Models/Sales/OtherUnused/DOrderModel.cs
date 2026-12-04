using travelexpensemanagement.Models.Purchase.Transaction;

namespace travelexpensemanagement.Models.Sales.OtherUnused
{
    public class DOrderModel
    {
    }
    public class DeliveryPlanValidationModel
    {
        public string VType { get; set; }
        public int VNo { get; set; }
        public List<DeliveryPlanItemModel> Items { get; set; }
    }

    public class DeliveryPlanItemModel
    {
        public int ItemCode { get; set; }
        public decimal Qty { get; set; }
    }

    public class DORequest
    {
        public PurchaseOrder POmodel { get; set; }
        public int? fg { get; set; }
    }
}
