using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using travelexpensemanagement.Common.DropdownService;
using travelexpensemanagement.Common.Globalvariable;
using travelexpensemanagement.Dbconnection;

namespace travelexpensemanagement.Controllers.Sales.Reports
{
    public class SalePurchaseRegisterGridController : Controller
    {
        private readonly DataBaseConnection _dbConnection;
        private readonly GlobalVariableService _globalVariableService;
        private readonly GlobalValidationdate _globalValidationdate;
        private readonly DropdownService _dropdownService;
        private readonly travelexpensemanagement.Common.DbHelper.DbHelper _dbHelper;
        private readonly travelexpensemanagement.ModuleService.ModuleService _moduleService;

        public SalePurchaseRegisterGridController(DataBaseConnection dbConnection, GlobalVariableService globalVariableService,
        travelexpensemanagement.Common.DropdownService.DropdownService dropdownService, travelexpensemanagement.Common.DbHelper.DbHelper dbHelper,
        ModuleService.ModuleService moduleService, GlobalValidationdate globalValidationdate)
        {
            _dbConnection = dbConnection;
            _globalVariableService = globalVariableService;
            _globalValidationdate = globalValidationdate;
            _dropdownService = dropdownService;
            _dbHelper = dbHelper;
            _moduleService = moduleService;
        }
        public async Task<IActionResult> Index()
        {
            var globalVariables = _globalVariableService.GetGlobalVariables();

            var loadGeneralSetting = await _globalVariableService.LoadGeneralSetting();

            ViewBag.LoadGeneralSetting = loadGeneralSetting;

            string databaseName;

            using (var connection = _dbConnection.GetErpConnection())
            {
                databaseName = connection.Database;
            }

            ViewBag.GlobalVariables = globalVariables;
            ViewBag.DatabaseName = databaseName;
            return View("~/Views/Sales/Reports/SalePurchaseRegisterGrid/Index.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> GetData(string? vType, DateTime? fromDate, DateTime? toDate, string? cbEYSale = "0", string? cbEYPurchase = "0")
        {
            try
            {
                var globalVariables = _globalVariableService.GetGlobalVariables();

                using (var connection = _dbConnection.GetErpConnection())
                {
                    await connection.OpenAsync();

                    using (var cmd = new SqlCommand("sp_SalePurchaseRegisterGrid", connection))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 120;

                        cmd.Parameters.Add("@YEAR_CODE", SqlDbType.Int).Value = globalVariables.PubFYearCode;
                        cmd.Parameters.Add("@COMP_CODE", SqlDbType.Int).Value = globalVariables.PubCompCode;
                        cmd.Parameters.Add("@BRANCH_CODE", SqlDbType.Int).Value = globalVariables.PubBranchCode;
                        cmd.Parameters.Add("@V_TYPE", SqlDbType.NVarChar, 25).Value = (object?)vType ?? DBNull.Value;
                        cmd.Parameters.Add("@FromDate", SqlDbType.SmallDateTime).Value = (object?)fromDate ?? DBNull.Value;
                        cmd.Parameters.Add("@ToDATE", SqlDbType.SmallDateTime).Value = (object?)toDate ?? DBNull.Value;
                        cmd.Parameters.Add("@cbEYSale", SqlDbType.NVarChar, 10).Value = cbEYSale ?? "0";
                        cmd.Parameters.Add("@cbEYPurchase", SqlDbType.NVarChar, 10).Value = cbEYPurchase ?? "0";
                        cmd.Parameters.Add("@pubCompGSTIN", SqlDbType.NVarChar, 30).Value = (object?)globalVariables.gstin ?? DBNull.Value;
                        SqlParameter errorParameter = new SqlParameter("@ErrorMessage", SqlDbType.NVarChar, 4000)
                        {
                            Direction = ParameterDirection.Output
                        };

                        cmd.Parameters.Add(errorParameter);

                        var result = new List<Dictionary<string, object?>>();

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object?>(
                                    StringComparer.OrdinalIgnoreCase);

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    string columnName = reader.GetName(i);

                                    // Handle duplicate column names
                                    string key = columnName;
                                    int count = 1;

                                    while (row.ContainsKey(key))
                                    {
                                        count++;
                                        key = $"{columnName}_{count}";
                                    }

                                    row[key] = reader.IsDBNull(i)
                                        ? null
                                        : reader.GetValue(i);
                                }

                                result.Add(row);
                            }
                        }

                        string errorMessage = errorParameter.Value == DBNull.Value
                            ? ""
                            : errorParameter.Value?.ToString() ?? "";

                        if (!string.IsNullOrEmpty(errorMessage))
                        {
                            return Json(new { success = false, message = errorMessage });
                        }

                        return Json(new { success = true, data = result, totalCount = result.Count });
                    }
                }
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


    }
}