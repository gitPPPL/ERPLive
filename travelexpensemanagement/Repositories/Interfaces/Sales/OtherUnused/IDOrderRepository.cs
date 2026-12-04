using travelexpensemanagement.Models.Purchase.Transaction;
using travelexpensemanagement.Models.Sales.OtherUnused;

namespace travelexpensemanagement.Repositories.Interfaces.Sales.OtherUnused
{
    public interface IDOrderRepository
    {
        Task<RepositoryResponseData<object>> GetPartyAddress(int code, int addressId);
        Task<RepositoryResponseData<object>> GetSaudaDataList(string saudaNo);
        Task<RepositoryResponseData<object>> GetIssueDetails(string issueNo);
        Task<RepositoryResponseData<object>> GetPackingDetail(int vno, string packingNo, string doctype);
        Task<RepositoryResponseData<object>> GetLinkedOrders(int saudaNo);
        Task<RepositoryResponseData<object>> GetSaudaRate(GetSaudaRateRequest request);
        Task<RepositoryResponseData<List<CalculateAmtItemModel>>> GetCalculateAmtData(int itemCode);
        Task<RepositoryResponseData<bool>> CheckItemSold(int itemCode, int docNo);
        Task<RepositoryResponse> ValidateData(ValidateDataModel model);
        RepositoryResponseData<string> getMgroupType(int itemCode);
        Task<RepositoryResponse> ValidateDeliveryPlan(DeliveryPlanValidationModel model);
        Task<(int fg, string Message)> CheckSaudaApproval(PurchaseOrder model);
        Task<RepositoryResponseData<object>> SaveOrUpdateDOrder(PurchaseOrder POmodel, string doctype, int? fg);
        Task<RepositoryResponseData<object>> GetDOrderRecordsById(int id, string vType);
        RepositoryResponseData<object> GetOrderAdjustment(int ordNo);
        RepositoryResponse SaveDispatchDetails(List<DispatchDeliveryPlaning> dispatch, string doctype);
        RepositoryResponseData<List<DispatchDeliveryPlaning>> GetDispatchDeliveryPlan(int vNo, string doctype);

    }
}
