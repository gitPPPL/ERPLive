using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using travelexpensemanagement.Common.DropdownService;
using travelexpensemanagement.Common.Globalvariable;
using travelexpensemanagement.Dbconnection;

namespace travelexpensemanagement.Controllers.Sales.Reports
{
    public class SalesCustomReportController : Controller
    {
        private readonly DataBaseConnection _dbConnection;
        private readonly GlobalVariableService _globalVariableService;
        private readonly GlobalValidationdate _globalValidationdate;
        private readonly DropdownService _dropdownService;
        private readonly travelexpensemanagement.Common.DbHelper.DbHelper _dbHelper;
        private readonly travelexpensemanagement.ModuleService.ModuleService _moduleService;

        public SalesCustomReportController(DataBaseConnection dbConnection, GlobalVariableService globalVariableService,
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
            return View("~/Views/Sales/Reports/SalesCustomReport/Index.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> GetData()
        {
            try
            {
                var result = new List<Dictionary<string, object?>>();

                using (var connection = _dbConnection.GetErpConnection())
                {
                    await connection.OpenAsync();

                    string sql = @"  SELECT CODE, TABLE_NAME, TYPE, ALIAS_NAME FROM CUSTOM_REPORT_TAB ORDER BY ALIAS_NAME";

                    using (var cmd = new SqlCommand(sql, connection))
                    {
                        cmd.CommandType = CommandType.Text;
                        cmd.CommandTimeout = 120;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object?>
                                {
                                    ["CODE"] = reader["CODE"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CODE"]),
                                    ["TABLE_NAME"] = reader["TABLE_NAME"] == DBNull.Value ? null : reader["TABLE_NAME"].ToString(),
                                    ["TYPE"] = reader["TYPE"] == DBNull.Value ? null : reader["TYPE"].ToString(),
                                    ["ALIAS_NAME"] = reader["ALIAS_NAME"] == DBNull.Value ? null : reader["ALIAS_NAME"].ToString()
                                };

                                result.Add(row);
                            }
                        }
                    }
                }

                return Json(new { success = true, data = result, totalCount = result.Count });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        [HttpPost]
        public async Task<IActionResult> GetColumnName(string selectedTable)
        {
            try
            {
                var result = new List<Dictionary<string, object?>>();

                using (var connection = _dbConnection.GetErpConnection())
                {
                    await connection.OpenAsync();

                    string sql = @$"Select 	Select b.name  as table_name,a.name as  column_name ,d.name,d.value as ALIAScolumnname ,e.value as ALIAStablename
                                 from sys.columns a  from sys.columns a 
                                 left join sys.tables b on a.object_id=b.object_id  
                                 left join sys.extended_properties d  on  d.major_id=b.object_id  and  d.minor_id=a.column_id 
                                 left join  sys.extended_properties e on  e.MAJOR_ID =d.major_id  and e.minor_id=0  
                                 where b.name in (" + selectedTable + ") and e.value is not null ";

                    using (var cmd = new SqlCommand(sql, connection))
                    {
                        cmd.CommandType = CommandType.Text;
                        cmd.CommandTimeout = 120;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object?>
                                {
                                    ["table_name"] = reader["table_name"] == DBNull.Value ? null : reader["table_name"].ToString(),
                                    ["column_name"] = reader["column_name"] == DBNull.Value ? null : reader["column_name"].ToString(),
                                    ["name"] = reader["name"] == DBNull.Value ? null : reader["name"].ToString()
                                    ["columnname"] = reader["columnname"] == DBNull.Value ? null : reader["columnname"].ToString()
                                    ["tablename"] = reader["tablename"] == DBNull.Value ? null : reader["tablename"].ToString()
                                };

                                result.Add(row);
                            }
                        }
                    }
                }

                return Json(new { success = true, data = result, totalCount = result.Count });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

    }
}