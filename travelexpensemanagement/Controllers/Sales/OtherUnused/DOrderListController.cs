using Microsoft.AspNetCore.Mvc;
using travelexpensemanagement.Common.DbHelper;
using travelexpensemanagement.Common.GlobalExcel;
using travelexpensemanagement.Common.Globalvariable;
using travelexpensemanagement.Repositories.Interfaces.Sales.OtherUnused;

namespace travelexpensemanagement.Controllers.Sales.OtherUnused
{
    public class DOrderListController : Controller
    {
        private readonly DbHelper _dbHelper;
        private readonly GlobalVariableService _globalValue;
        private readonly GlobalExcelExport _excel;
        private readonly GlobalValidationdate _globalValidationdate;
        private readonly IDOrderListRepository _repo;
        public DOrderListController(DbHelper dbHelper, GlobalVariableService globalValue, GlobalExcelExport excel,
            GlobalValidationdate globalValidationdate, IDOrderListRepository repo)
        {
            _dbHelper = dbHelper;
            _globalValue = globalValue;
            _excel = excel;
            _globalValidationdate = globalValidationdate;
            _repo = repo;
        }
        public IActionResult Index()
        {
            return View("~/Views/Sales/OtherUnused/DOrderList/Index.cshtml");
        }

        [HttpGet]
        public IActionResult GetDOrderList(string searchTerm = "", int pageNumber = 1, int pageSize = 10)
        {
            var result = _repo.GetDOrderList(searchTerm, pageNumber, pageSize);
            if (result.data == null)
            {
                return Json(new { status = result.status, message = result.message });
            }
            return Json(new { status = true, data = result.data, totalCount = result.totalCount });

        }

        [HttpPost]
        public async Task<IActionResult> DeleteDOrderEntry(int vNo, string docType)
        {
            var result = await _repo.DeleteDOrderEntry(vNo, docType);
            return Json(new { status = result.status, message = result.message });
        }

        [HttpGet]
        public async Task<IActionResult> GetDOrderEntryDetails(string docid)
        {
            try
            {
                var usersession = _globalValue.GetGlobalVariables();
                if (string.IsNullOrEmpty(docid))
                {
                    return Json(new { status = false, message = "Invalid ID" });
                }
                var parameter = new Dictionary<string, object>
                {
                    {"@COMP_CODE", usersession.PubCompCode },
                    {"@YEAR_CODE", usersession.PubFYearCode },
                    {"@BRANCH_CODE", usersession.PubBranchCode},
                    {"@DOC_ID", $"SORD{docid}" },
                    {"@Action", "EntryDetail" }
                };
                var entryDetailList = await _dbHelper.GetJsonFromProcedureAsync("[dbo].[sp_DOrder]", parameter);
                return Json(new { status = true, data = entryDetailList });
            }
            catch (Exception ex)
            {
                return Json(new { status = false, message = ex.Message });
            }
        }

        [HttpGet]
        public IActionResult ExportAllDocs()
        {
            try
            {
                var gv = _globalValue.GetGlobalVariables();

                var parameters = new Dictionary<string, object>
                {
                    { "@YEAR_CODE", gv.PubFYearCode },
                    { "@COMP_CODE", gv.PubCompCode },
                    { "@BRANCH_CODE", gv.PubBranchCode },
                    { "@V_TYPE", "SORD"},
                    { "@Action", "Excel" }
                };

                var fileBytes = _excel.ExportToExcel("sp_DOrder", "DOrder", parameters);

                return File(
                    fileBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"DOrder{DateTime.Now:ddMMyyyy}.xlsx"
                );
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public IActionResult GetSalesEditStatus(string vType, int vNo)
        {
            var result = _repo.GetSalesEditStatus(vType, vNo);
            if (result.data != null)
            {
                return Json(new { success = result.status, data = result.data });
            }
            return Json(new { success = result.status, message = result.message });
        }

        //===Check Modification Days==============
        [HttpGet]
        public JsonResult checkModificationDays(DateTime? vDate)
        {
            if (!vDate.HasValue)
            {
                return Json(new { success = false, message = "Doc Date is empty!!" });
            }
            var (allowed, message) = _globalValidationdate.CheckModificationDays(vDate.Value);
            return Json(new { success = true, isAllowed = allowed, message = message });
        }

        [HttpGet]
        public IActionResult CheckSaleInvoiceBeforeDelete(string vType, int vNo)
        {
            var result = _repo.CheckSaleInvoiceBeforeDelete(vType, vNo);

            if (!result.status)
                return Json(new { status = false, message = result.message });

            dynamic data = result.data;

            return Json(new
            {
                status = true,
                exists = data?.exists ?? false,
                billNo = data?.billNo,
                billDate = data?.billDate
            });
        }
    }
}
