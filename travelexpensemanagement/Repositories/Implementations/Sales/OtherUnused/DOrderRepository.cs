using DocumentFormat.OpenXml.Office.Word;
using Microsoft.Data.SqlClient;
using System.Data;
using travelexpensemanagement.Common.DbHelper;
using travelexpensemanagement.Common.Globalvariable;
using travelexpensemanagement.Dbconnection;
using travelexpensemanagement.Models.Purchase.Transaction;
using travelexpensemanagement.Models.Sales.OtherUnused;
using travelexpensemanagement.Repositories.Interfaces.Sales.OtherUnused;

namespace travelexpensemanagement.Repositories.Implementations.Sales.OtherUnused
{
    public class DOrderRepository : IDOrderRepository
    {
        private readonly DbHelper _dbHelper;
        private readonly DataBaseConnection _dbcontext;
        private readonly GlobalVariableService _globalVariableService;
        private readonly LogService.LogService _logService;
        public DOrderRepository(DataBaseConnection dbcontext, DbHelper dbHelper, GlobalVariableService globalValue, LogService.LogService logService)
        {
            _dbHelper = dbHelper;
            _dbcontext = dbcontext;
            _globalVariableService = globalValue;
            _logService = logService;
        }

        public async Task<RepositoryResponseData<object>> GetPartyAddress(int code, int addressId)
        {
            try
            {
                var gv = _globalVariableService.GetGlobalVariables();
                var PartyAddList = await _dbHelper.GetJsonDataAsync(
                                    $@"select sg.ADD1 as add1, sg.ADD2 as add2, sg.ADD3 as add3, sg.PINCODE as pincode, sg.CITY_CODE as cityCode, sg.GSTIN as gstin,
                                     sgm.MOBILE as mobile
                                     from SUBGROUP_ADDRESS sg 
                                     left join CITY_MAST cm on sg.CITY_CODE=cm.CODE  
                                     left join SUBGROUP_MAST sgm on sg.CODE = sgm.CODE
                                     where sg.COMP_CODE={gv.PubCompCode} and sg.code={code} and sg.ADDRESS_ID = {addressId} order by ADD1"
                );
                return new RepositoryResponseData<object> { status = true, data = PartyAddList };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<object> { status = true, message = "data load failed" };
            }
        }

        public async Task<RepositoryResponseData<object>> GetSaudaDataList(string saudaNo)
        {
            try
            {
                var gv = _globalVariableService.GetGlobalVariables();

                string qry = $@"SELECT a.PARTY_CODE, a.ADD1, a.ADD2, a.ADD3, a.CITY_CODE, city.NAME AS C_Name, a.PHONE, a.PARTY_TO, a.PAYTERM_CODE, 
                            sg.GSTIN, sg.PINCODE, a.ITEM_CODE, im.SHORTNAME, im.NAME AS ITEM_NAME, a.QTY, COALESCE(a.NOS, 0) AS NOS, a.RATE, 
                            party.NAME AS Party, a.TENACITY_GRP
                            FROM SAUDA a
                            LEFT JOIN SUBGROUP_MAST sg ON sg.CODE = a.PARTY_CODE AND sg.COMP_CODE = a.COMP_CODE 
                            LEFT JOIN CITY_MAST city ON city.CODE = a.CITY_CODE
                            LEFT JOIN PAYTERM_MAST pt ON pt.CODE = a.PAYTERM_CODE AND pt.COMP_CODE = a.COMP_CODE
                            LEFT JOIN ITEM_MAST im ON im.CODE = a.ITEM_CODE AND im.COMP_CODE = a.COMP_CODE
                            LEFT JOIN SUBGROUP_MAST party ON party.CODE = a.PARTY_CODE AND party.COMP_CODE = a.COMP_CODE
                            WHERE a.STATUS = 1 AND a.DOC_ID = '{saudaNo}' AND a.COMP_CODE = {gv.PubCompCode} AND a.BRANCH_CODE = {gv.PubBranchCode}
                            ORDER BY a.V_NO;";

                var dataList = await _dbHelper.GetJsonDataAsync(qry);
                return new RepositoryResponseData<object> { status = true, data = dataList };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<object> { status = false, message = "data load failed" };
            }
        }

        public async Task<RepositoryResponseData<object>> GetIssueDetails(string issueNo)
        {
            var gv = _globalVariableService.GetGlobalVariables();
            string qry = $@"select ITEM_CODE, ITEM_NAME, sum(Nos) as NOS, sum(QTY) as QTY from ISSUE2 where COMP_CODE= {gv.PubCompCode} and Branch_code={gv.PubBranchCode} and 
                            DOC_ID = '{issueNo}' group by item_code,item_name order by Item_code;";
            var dataList = await _dbHelper.GetJsonDataAsync(qry);
            return new RepositoryResponseData<object> { status = true, data = dataList };
        }

        public async Task<RepositoryResponseData<object>> GetPackingDetail(int vno, string packingNo, string doctype)
        {
            try
            {
                var gv = _globalVariableService.GetGlobalVariables();

                string saleQry = $@"SELECT a.ITEM_CODE AS ItemCode, b.NAME AS ITEM_NAME, SUM(a.Nos) AS Nos, SUM(a.Qty) AS Qty FROM Sale2 a
                            LEFT JOIN ITEM_MAST b ON a.ITEM_CODE = b.CODE AND a.COMP_CODE = b.COMP_CODE
							WHERE a.STATUS <> 2 AND a.ORD_TYPE = '{doctype}' AND a.ORD_NO = {vno} AND a.COMP_CODE = {gv.PubCompCode}
							AND a.BRANCH_CODE = {gv.PubBranchCode} GROUP BY a.ITEM_CODE, b.NAME ORDER BY a.ITEM_CODE;";

                var saleRows = await _dbHelper.GetJsonDataAsync(saleQry);
                var saleData = saleRows.Select(x =>
                {
                    var row = (IDictionary<string, object?>)x;
                    return new PackingDetailModel
                    {
                        ITEM_CODE = Convert.ToInt32(row["ItemCode"] ?? 0),
                        ITEM_NAME = Convert.ToString(row["ITEM_NAME"]) ?? "",
                        NOS = Convert.ToDecimal(row["Nos"] ?? 0),
                        QTY = Convert.ToDecimal(row["Qty"] ?? 0)
                    };
                }).ToList();


                string productionQry = $@"SELECT a.ITEM_CODE AS ItemCode, b.NAME AS ITEM_NAME, SUM(a.Nos) AS Nos, SUM(a.Qty) AS Qty 
								  FROM production2 a LEFT JOIN ITEM_MAST b ON a.ITEM_CODE = b.CODE AND a.COMP_CODE = b.COMP_CODE
								  WHERE a.DOC_ID = '{packingNo}' AND a.COMP_CODE = {gv.PubCompCode} AND a.BRANCH_CODE = 
								  {gv.PubBranchCode} GROUP BY a.ITEM_CODE, b.NAME ORDER BY a.ITEM_CODE;";

                var productionRows = await _dbHelper.GetJsonDataAsync(productionQry);
                var productionData = productionRows.Select(x =>
                {
                    var row = (IDictionary<string, object?>)x;
                    return new PackingDetailModel
                    {
                        ITEM_CODE = Convert.ToInt32(row["ItemCode"] ?? 0),
                        ITEM_NAME = Convert.ToString(row["ITEM_NAME"]) ?? "",
                        NOS = Convert.ToDecimal(row["Nos"] ?? 0),
                        QTY = Convert.ToDecimal(row["Qty"] ?? 0)
                    };
                }).ToList();


                var result = new List<PackingDetailModel>();
                foreach (var sale in saleData)
                {
                    result.Add(new PackingDetailModel
                    {
                        ITEM_CODE = sale.ITEM_CODE,
                        ITEM_NAME = sale.ITEM_NAME,
                        NOS = 0,
                        QTY = sale.QTY
                    });
                }

                foreach (var production in productionData)
                {
                    var existingItem = result.FirstOrDefault(
                        x => x.ITEM_CODE == production.ITEM_CODE
                    );

                    if (existingItem != null)
                    {
                        existingItem.NOS += production.NOS;
                        existingItem.QTY += production.QTY;
                    }
                    else
                    {
                        result.Add(new PackingDetailModel
                        {
                            ITEM_CODE = production.ITEM_CODE,
                            ITEM_NAME = production.ITEM_NAME,
                            NOS = production.NOS,
                            QTY = production.QTY
                        });
                    }
                }

                decimal totalQty = result.Sum(x => x.QTY);
                decimal totalNos = result.Sum(x => x.NOS);

                return new RepositoryResponseData<object>
                {
                    status = true,
                    data = new
                    {
                        details = result,
                        totalQty = result.Sum(x => x.QTY),
                        totalNos = result.Sum(x => x.NOS)
                    }
                };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<object> { status = false, message = "Data load failed: " + ex.Message };
            }
        }

        public async Task<RepositoryResponseData<object>> GetLinkedOrders(int saudaNo)
        {
            var gv = _globalVariableService.GetGlobalVariables();
            string qry = $@"Select CONCAT(a.V_TYPE,a.V_NO) as OrderNo, c.NAME as Party, b.ITEM_NAME as ItemName, b.QTY as Quantity, b.Rate, b.TENACITY_NAME as Tenacity,
                            b.TENACITY_TYPE as TenacityGrp from ORDER1 a 
                            inner join ORDER2 b on a.V_TYPE = b.v_type and a.v_no = b.v_no and a.COMP_CODE = b.COMP_CODE and a.BRANCH_CODE = b.BRANCH_CODE and 
                            a.YEAR_CODE = b.YEAR_CODE
                            left join SUBGROUP_MAST c on a.PARTY_CODE = c.CODE and a.COMP_CODE = c.COMP_CODE 
                            where a.SAUDA_TYPE = 'SAUD' and a.SAUDA_NO = {saudaNo}
                            and a.COMP_CODE = {gv.PubCompCode} and a.BRANCH_CODE = {gv.PubBranchCode}";
            var dataList = await _dbHelper.GetJsonDataAsync(qry);
            return new RepositoryResponseData<object> { status = true, data = dataList };
        }

        public async Task<RepositoryResponseData<object>> GetSaudaRate(GetSaudaRateRequest request)
        {
            if (request == null || request.SaudaNo <= 0)
                return new RepositoryResponseData<object> { status = false, message = "Invalid Request!" };

            var gv = _globalVariableService.GetGlobalVariables();

            try
            {
                decimal saudaRate = 0;

                if (request.Items?.Count > 0)
                {
                    string saudaQuery = @"SELECT TOP 1 ISNULL(rate,0) FROM SAUDA
                    WHERE V_TYPE='SAUD' AND Status=1 AND V_NO=@V_NO
                    AND COMP_CODE=@COMP_CODE AND BRANCH_CODE=@BRANCH_CODE";

                    using (var con = _dbcontext.GetErpConnection())
                    using (var cmd = new SqlCommand(saudaQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@V_NO", request.SaudaNo);
                        cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                        cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                        await con.OpenAsync();
                        saudaRate = Convert.ToDecimal(await cmd.ExecuteScalarAsync() ?? 0);
                    }
                }

                if (saudaRate == 0)
                    return new RepositoryResponseData<object> { status = false, message = "Sauda Rate is blank" };

                // Discount Group
                string discGrpQuery = @"SELECT ISNULL(DISCGRP_CODE,0) FROM SUBGROUP_MAST
                WHERE CODE=@CODE AND COMP_CODE=@COMP_CODE";

                var parameters = new Dictionary<string, object>
                {
                    { "@CODE", request.BillToCode },
                    { "@COMP_CODE", gv.PubCompCode }
                };

                int discGrpCode = await _dbHelper.GetExecuteScalarAsync<int>(discGrpQuery, parameters);

                if (discGrpCode <= 0)
                {
                    string agentQuery = @"SELECT ISNULL(AGENT_CODE,0) FROM SUBGROUP_MAST
                    WHERE CODE=@CODE AND COMP_CODE=@COMP_CODE";

                    int agentCode = await _dbHelper.GetExecuteScalarAsync<int>(agentQuery, parameters);

                    if (agentCode > 0)
                    {
                        parameters["@CODE"] = agentCode;
                        discGrpCode = await _dbHelper.GetExecuteScalarAsync<int>(discGrpQuery, parameters);
                    }
                }

                // Item Rate Calculation
                foreach (var item in request.Items)
                {
                    if (item.ItemCode <= 0) continue;

                    var p = new Dictionary<string, object>
                    {
                        { "@ITEM_CODE", item.ItemCode },
                        { "@COMP_CODE", gv.PubCompCode },
                        { "@DISCGRP_CODE", discGrpCode }
                    };

                    string sizeQuery = @"SELECT TOP 1 ISNULL(size_diff,0)
                    FROM disc_mast
                    LEFT JOIN ITEMSIZE_MAST ON ITEMSIZE_MAST.CODE=disc_mast.size_code
                        AND ITEMSIZE_MAST.COMP_CODE=disc_mast.COMP_CODE
                    LEFT JOIN ITEM_MAST ON ITEM_MAST.size_code=disc_mast.size_code
                        AND ITEM_MAST.COMP_CODE=disc_mast.COMP_CODE
                    WHERE ITEM_MAST.CODE=@ITEM_CODE AND ITEM_MAST.COMP_CODE=@COMP_CODE
                    AND disc_mast.CODE=@DISCGRP_CODE AND disc_mast.V_TYPE='SALE'";

                    decimal sizeDiff = await _dbHelper.GetExecuteScalarAsync<decimal>(sizeQuery, p);

                    string colorQuery = @"SELECT TOP 1 ISNULL(color_diff,0)
                    FROM disc_mast
                    LEFT JOIN color_mast ON color_mast.CODE=disc_mast.color_code
                        AND color_mast.COMP_CODE=disc_mast.COMP_CODE
                    LEFT JOIN ITEM_MAST ON ITEM_MAST.color_code=disc_mast.color_code
                        AND ITEM_MAST.COMP_CODE=disc_mast.COMP_CODE
                    WHERE ITEM_MAST.CODE=@ITEM_CODE AND ITEM_MAST.COMP_CODE=@COMP_CODE
                    AND disc_mast.CODE=@DISCGRP_CODE AND disc_mast.V_TYPE='SALE'";

                    decimal colorDiff = await _dbHelper.GetExecuteScalarAsync<decimal>(colorQuery, p);

                    string gramQuery = @"SELECT TOP 1 ISNULL(gram_diff,0)
                    FROM disc_mast
                    LEFT JOIN ITEMCAT_MAST ON ITEMCAT_MAST.CODE=disc_mast.gram_code
                        AND ITEMCAT_MAST.COMP_CODE=disc_mast.COMP_CODE
                    LEFT JOIN ITEM_MAST ON ITEM_MAST.CAT_code=disc_mast.gram_code
                        AND ITEM_MAST.COMP_CODE=disc_mast.COMP_CODE
                    WHERE ITEM_MAST.CODE=@ITEM_CODE AND ITEM_MAST.COMP_CODE=@COMP_CODE
                    AND disc_mast.CODE=@DISCGRP_CODE AND disc_mast.V_TYPE='SALE'";

                    decimal gramDiff = await _dbHelper.GetExecuteScalarAsync<decimal>(gramQuery, p);

                    string itemDiffQuery = @"SELECT TOP 1 ISNULL(item_diff,0)
                    FROM disc_mast
                    WHERE disc_mast.CODE=@ITEM_CODE AND disc_mast.COMP_CODE=@COMP_CODE
                    AND disc_mast.CODE=@DISCGRP_CODE AND disc_mast.V_TYPE='SALE'";

                    decimal itemDiff = await _dbHelper.GetExecuteScalarAsync<decimal>(itemDiffQuery, p);

                    string meshQuery = @"SELECT TOP 1 ISNULL(mesh_diff,0)
                    FROM disc_mast
                    LEFT JOIN MESHCONV_MAST ON MESHCONV_MAST.CODE=disc_mast.gram_code
                        AND MESHCONV_MAST.COMP_CODE=disc_mast.COMP_CODE
                    LEFT JOIN ITEM_MAST ON ITEM_MAST.MeshConv_code=disc_mast.Mesh_code
                        AND ITEM_MAST.COMP_CODE=disc_mast.COMP_CODE
                    WHERE ITEM_MAST.CODE=@ITEM_CODE AND ITEM_MAST.COMP_CODE=@COMP_CODE
                    AND disc_mast.CODE=@DISCGRP_CODE AND disc_mast.V_TYPE='SALE'";

                    decimal meshRate = await _dbHelper.GetExecuteScalarAsync<decimal>(meshQuery, p);

                    item.Rate = saudaRate + sizeDiff + colorDiff + gramDiff + itemDiff + meshRate;
                }

                return new RepositoryResponseData<object>
                {
                    status = true,
                    data = new { saudaNo = request.SaudaNo, saudaRate = saudaRate, items = request.Items }
                };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<object>
                {
                    status = false,
                    message = ex.Message
                };
            }
        }

        public async Task<RepositoryResponseData<List<CalculateAmtItemModel>>> GetCalculateAmtData(int itemCode)
        {
            var gv = _globalVariableService.GetGlobalVariables();
            var gs = await _globalVariableService.LoadGeneralSetting();
            try
            {
                string query = @"SELECT b.REPORT_TYPE, a.Sale_Rate, a.Taxable_Rate, a.Net_Wt FROM Item_mast a LEFT JOIN ITEM_MGROUP b  ON a.MGROUP_CODE = b.code AND a.comp_code = 
                                b.comp_code WHERE a.comp_code = @COMP_CODE AND a.code = @ITEM_CODE ORDER BY REPORT_TYPE";


                using var con = _dbcontext.GetErpConnection();
                using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                cmd.Parameters.AddWithValue("@ITEM_CODE", itemCode);

                await con.OpenAsync();

                var result = new List<CalculateAmtItemModel>();

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new CalculateAmtItemModel
                    {
                        ReportType = reader["REPORT_TYPE"] == DBNull.Value ? "" : Convert.ToString(reader["REPORT_TYPE"]),
                        SaleRate = reader["Sale_Rate"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Sale_Rate"]),
                        TaxableRate = reader["Taxable_Rate"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Taxable_Rate"]),
                        NetWt = reader["Net_Wt"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Net_Wt"]),
                        pubDefTonnageRate = gs.pubDefTonnageRate,
                        pubDefWtCalconBales = gs.pubDefWtCalconBales
                    });
                }

                return new RepositoryResponseData<List<CalculateAmtItemModel>> { status = true, data = result };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<List<CalculateAmtItemModel>> { status = false, message = ex.Message };
            }
        }

        public async Task<RepositoryResponseData<bool>> CheckItemSold(int itemCode, int docNo)
        {
            try
            {
                var gv = _globalVariableService.GetGlobalVariables();

                string query = @"SELECT CASE WHEN EXISTS (SELECT 1 FROM SALE2 WHERE 
                                    STATUS <> 2 AND ORD_TYPE = 'SORD' AND ORD_NO = @ORD_NO
                                    AND COMP_CODE = @COMP_CODE AND BRANCH_CODE = @BRANCH_CODE AND 
                                    ITEM_CODE = @ITEM_CODE) 
                                THEN 1 ELSE 0 END";

                using var con = _dbcontext.GetErpConnection();
                using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@ORD_NO", docNo);
                cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                cmd.Parameters.AddWithValue("@ITEM_CODE", itemCode);

                await con.OpenAsync();

                bool isSold = Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 1;

                return new RepositoryResponseData<bool> { status = true, data = isSold };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<bool> { status = false, message = ex.Message };
            }
        }

        public async Task<RepositoryResponse> ValidateData(ValidateDataModel model)
        {
            var gv = _globalVariableService.GetGlobalVariables();

            try
            {
                string query = @"SELECT a.ITEM_CODE FROM SALE2 a LEFT JOIN ITEM_MAST b ON a.ITEM_CODE = b.CODE AND a.COMP_CODE = b.COMP_CODE WHERE a.STATUS <> 2
                                AND a.ORD_TYPE = 'SORD' AND a.ORD_NO = @VNO AND a.COMP_CODE = @COMP_CODE AND a.BRANCH_CODE = @BRANCH_CODE GROUP BY a.ITEM_CODE, a.V_NO, 
                                b.SHORTNAME ORDER BY a.V_NO";

                using var con = _dbcontext.GetErpConnection();

                await con.OpenAsync();

                using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@VNO", model.VNo);
                    cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                    cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            int itemCode = Convert.ToInt32(reader["ITEM_CODE"]);
                            if (!model.ItemCodes.Contains(itemCode))
                            {
                                return new RepositoryResponse { status = false, message = "Sold item must exist in Order." };
                            }
                        }
                    }
                }

                return new RepositoryResponse { status = true };
            }
            catch (Exception ex)
            {
                return new RepositoryResponse { status = false, message = ex.Message };
            }
        }

        public RepositoryResponseData<string> getMgroupType(int itemCode)
        {
            var gv = _globalVariableService.GetGlobalVariables();

            string mgroupTypeQry = @"select top 1 MGROUP_TYPE from ITEM_MGROUP  where comp_code=@comp_code and code = 
                                        (select MGROUP_CODE from ITEM_MAST where COMP_CODE=@COMP_CODE and code=@code)";

            using var con = _dbcontext.GetErpConnection();

            using (var mgroupCmd = new SqlCommand(mgroupTypeQry, con))
            {
                mgroupCmd.Parameters.AddWithValue("@code", itemCode);
                mgroupCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);

                var result = mgroupCmd.ExecuteScalarAsync();

                if (result != null)
                {
                    return new RepositoryResponseData<string> { status = true, data = result.ToString() };
                }
            }

            return new RepositoryResponseData<string> { status = false, message = "Error in fetching Mgroup Type." };
        }

        public async Task<RepositoryResponse> ValidateDeliveryPlan(DeliveryPlanValidationModel model)
        {
            var gv = _globalVariableService.GetGlobalVariables();

            try
            {
                string query = @"SELECT ITEM_CODE, SUM(QTY) AS QTY FROM ORDER_DELPLAN WHERE COMP_CODE = @COMP_CODE
                                AND V_TYPE = @V_TYPE AND V_NO = @V_NO GROUP BY ITEM_CODE";

                using var con = _dbcontext.GetErpConnection();
                using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                cmd.Parameters.AddWithValue("@V_TYPE", model.VType);
                cmd.Parameters.AddWithValue("@V_NO", model.VNo);

                await con.OpenAsync();

                var planItems = new Dictionary<int, decimal>();

                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        planItems[Convert.ToInt32(reader["ITEM_CODE"])] =
                            Convert.ToDecimal(reader["QTY"]);
                    }
                }

                // Delivery Plan Exists Validation
                foreach (var item in model.Items)
                {
                    if (!planItems.ContainsKey(item.ItemCode))
                    {
                        // return new RepositoryResponse { status = false, message = "Delivery Plan not yet defined for Item : " + item.ItemCode };
                    }
                }

                // Total Quantity Validation
                decimal tqty = model.Items.Sum(x => x.Qty);
                decimal planQty = planItems.Values.Sum();

                if (planQty != tqty)
                {
                    // return new RepositoryResponse { status = false, message = "Order Qty not matched with Delivery Plan Qty." };
                }

                // Item-wise Quantity Validation
                foreach (var item in planItems)
                {
                    bool nflg = true;

                    foreach (var orderItem in model.Items)
                    {
                        if (item.Key == orderItem.ItemCode && item.Value == orderItem.Qty)
                        {
                            nflg = false;
                            break;
                        }
                    }

                    if (nflg)
                    {
                        // return new RepositoryResponse { status = false, message = "Order Item/Qty not matched with Delivery Plan Item/Qty." };
                    }
                }

                return new RepositoryResponse { status = true };
            }
            catch (Exception ex)
            {
                return new RepositoryResponse { status = false, message = ex.Message };
            }
        }

        public async Task<(int fg, string Message)> CheckSaudaApproval(PurchaseOrder model)
        {
            using var con = _dbcontext.GetErpConnection();
            await con.OpenAsync();

            var gv = _globalVariableService.GetGlobalVariables();
            bool isFinalApprovalBody = false;

            string approvalSql = @"SELECT TOP 1 APPROV_USER FROM DOC_APPROSTAGE WHERE USER_CODE=@USER_CODE AND DOC_CODE=@DOC_CODE AND COMP_CODE=@COMP_CODE";

            using (var approvalCmd = new SqlCommand(approvalSql, con))
            {
                approvalCmd.Parameters.AddWithValue("@USER_CODE", gv.PubUserId);
                approvalCmd.Parameters.AddWithValue("@DOC_CODE", "SORD");
                approvalCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);

                using var reader = await approvalCmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    isFinalApprovalBody = reader["APPROV_USER"] != DBNull.Value && reader["APPROV_USER"].ToString() == "FINAL";
                }
            }

            int fg = 0;
            int saudaICode = 0;
            decimal saudaRate = 0;

            var gs = await _globalVariableService.LoadGeneralSetting();

            // SAUDA / RATE VALIDATION
            if (gs.pubDefSSINSO == "Yes")
            {
                if (model.SaudaNo > 0)
                {
                    string sql = @"SELECT TOP 1 ITEM_CODE, RATE FROM SAUDA WHERE V_TYPE=@V_TYPE AND V_NO=@V_NO AND COMP_CODE=@COMP_CODE AND BRANCH_CODE=@BRANCH_CODE";

                    using var cmd = new SqlCommand(sql, con);
                    cmd.Parameters.AddWithValue("@V_TYPE", model.SaudaType ?? "");
                    cmd.Parameters.AddWithValue("@V_NO", model.SaudaNo);
                    cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                    cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);

                    using var dr = await cmd.ExecuteReaderAsync();

                    if (await dr.ReadAsync())
                    {
                        saudaICode = dr["ITEM_CODE"] == DBNull.Value ? 0 : Convert.ToInt32(dr["ITEM_CODE"]);
                        saudaRate = dr["RATE"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["RATE"]);
                    }
                }

                foreach (var item in model.ItemRecords)
                {
                    string existSql = @"SELECT TOP 1 1 FROM RMDISC_MAST WHERE DTYPE='Sales' AND SAUDA_ITEM=@SAUDA_ITEM AND COMP_CODE=@COMP_CODE";

                    using var existCmd = new SqlCommand(existSql, con);
                    existCmd.Parameters.AddWithValue("@SAUDA_ITEM", saudaICode);
                    existCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);

                    object existResult = await existCmd.ExecuteScalarAsync();

                    if (existResult != null)
                    {
                        string rateSql = @"SELECT TOP 1 ISNULL(RATE,0) FROM RMDISC_MAST WHERE ITEM_CODE=@ITEM_CODE AND COMP_CODE=@COMP_CODE AND SAUDA_ITEM=@SAUDA_ITEM AND EFF_DATE<@EFF_DATE ORDER BY EFF_DATE DESC";

                        using var rateCmd = new SqlCommand(rateSql, con);
                        rateCmd.Parameters.AddWithValue("@ITEM_CODE", item.ItemCode);
                        rateCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                        rateCmd.Parameters.AddWithValue("@SAUDA_ITEM", saudaICode);
                        rateCmd.Parameters.AddWithValue("@EFF_DATE", model.VDate);

                        object result = await rateCmd.ExecuteScalarAsync();

                        if (result == null || result == DBNull.Value)
                            fg = 1;
                        else if (item.Rate > saudaRate + Convert.ToDecimal(result))
                            fg = 1;
                    }
                    else
                    {
                        string saudaCheckSql = @"SELECT TOP 1 1 FROM SAUDA WHERE V_TYPE='SAUD' AND V_NO=@V_NO AND PARTY_CODE=@PARTY_CODE AND ITEM_CODE=@ITEM_CODE AND RATE=@RATE AND COMP_CODE=@COMP_CODE AND BRANCH_CODE=@BRANCH_CODE";

                        using var saudaCheckCmd = new SqlCommand(saudaCheckSql, con);
                        saudaCheckCmd.Parameters.AddWithValue("@V_NO", model.SaudaNo);
                        saudaCheckCmd.Parameters.AddWithValue("@PARTY_CODE", model.PartyCode);
                        saudaCheckCmd.Parameters.AddWithValue("@ITEM_CODE", item.ItemCode);
                        saudaCheckCmd.Parameters.AddWithValue("@RATE", item.Rate);
                        saudaCheckCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                        saudaCheckCmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);

                        if (await saudaCheckCmd.ExecuteScalarAsync() == null)
                            fg = 1;
                    }
                }
            }

            string message = (!isFinalApprovalBody && fg == 1)
                ? $"Item Name/Party Name/Rate not matched with data in SAUDA of Sauda No:{model.SaudaNo}, Approval Required."
                : "";

            return (fg, message);
        }

        public async Task<RepositoryResponseData<object>> SaveOrUpdateDOrder(PurchaseOrder POmodel, string doctype, int? fg)
        {
            if (POmodel == null)
                return new RepositoryResponseData<object> { status = false, message = " data save failed." };
            try
            {
                using (var con = _dbcontext.GetErpConnection())
                {
                    await con.OpenAsync();
                    var gv = _globalVariableService.GetGlobalVariables();
                    var logAction = "";

                    var isApprovalBody = false;
                    var isFinalApprovalBody = false;

                    string approvalSql = @"SELECT TOP 1 APPROV_USER FROM DOC_APPROSTAGE WHERE USER_CODE=@USER_CODE AND DOC_CODE=@DOC_CODE AND COMP_CODE=@COMP_CODE";

                    using (var approvalCmd = new SqlCommand(approvalSql, con))
                    {
                        approvalCmd.Parameters.AddWithValue("@USER_CODE", gv.PubUserId);
                        approvalCmd.Parameters.AddWithValue("@DOC_CODE", doctype ?? "");
                        approvalCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);

                        using var approvalReader = await approvalCmd.ExecuteReaderAsync();

                        if (await approvalReader.ReadAsync())
                        {
                            isApprovalBody = true;

                            if (approvalReader["APPROV_USER"] != DBNull.Value &&
                                approvalReader["APPROV_USER"].ToString() == "FINAL")
                            {
                                isFinalApprovalBody = true;
                            }
                        }
                    }


                    var validation = await ValidateDOrder(con, POmodel, isFinalApprovalBody);

                    bool isWarning = !string.IsNullOrWhiteSpace(validation.Message);
                    string warningMessage = validation.Message;

                    if (!validation.IsValid)
                    {
                        return new RepositoryResponseData<object>
                        {
                            status = true,
                            message = validation.Message,
                            data = new
                            {
                                isWarning = true,
                                warningMessage = validation.Message,
                                isSaved = false
                            }
                        };
                    }

                    string fappstatus = "";
                    string fappRemark = "";

                    if (isFinalApprovalBody)
                    {
                        fappstatus = "Approved";
                        fappRemark = "Document Approved.";
                    }
                    else if (fg == 0)
                    {
                        fappstatus = "Approved";
                        fappRemark = "Document Approved.";
                    }

                    using (var transaction = con.BeginTransaction())
                    {
                        try
                        {
                            var docid = $"{doctype}{POmodel.VNo}";

                            // Header Insert/Update
                            using (SqlCommand cmd = new SqlCommand("[dbo].[sp_DOrder]", con, transaction))
                            {
                                cmd.CommandType = CommandType.StoredProcedure;

                                if (POmodel.SaveOrUpdate == "Save")
                                {
                                    cmd.Parameters.AddWithValue("@Action", "HeaderInsert");
                                    cmd.Parameters.AddWithValue("@UUSER", gv.PubUserId ?? (object)DBNull.Value);
                                    logAction = "Insert";
                                }
                                else
                                {
                                    cmd.Parameters.AddWithValue("@Action", "Update");
                                    cmd.Parameters.AddWithValue("@EUSER", gv.PubUserId ?? (object)DBNull.Value);
                                    logAction = "Update";
                                }

                                cmd.Parameters.AddWithValue("@DOC_ID", docid ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@YEAR_CODE", gv.PubFYearCode);
                                cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                                cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                                cmd.Parameters.AddWithValue("@V_TYPE", doctype ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@V_NO", POmodel.VNo ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@V_DATE", POmodel.VDate ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@PARTY_CODE", POmodel.PartyCode ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@PARTY_NAME", POmodel.PartyName ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@BILL_ADD1", POmodel.BillAdd1 ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@BILL_ADD2", POmodel.BillAdd2 ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@BILL_ADD3", POmodel.BillAdd3 ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@BILL_CITY", POmodel.BillCity ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@BILL_PINCODE", POmodel.BillPincode ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@BILL_GST", POmodel.BillGst ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_CODE", POmodel.ShipCode ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_NAME", POmodel.ShipName ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_ADD1", POmodel.ShipAdd1 ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_ADD2", POmodel.ShipAdd2 ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_ADD3", POmodel.ShipAdd3 ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_CITY", POmodel.ShipCity ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_PINCODE", POmodel.ShipPincode ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SHIP_GST", POmodel.ShipGst ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SAUDA_TYPE", POmodel.SaudaType ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SAUDA_NO", POmodel.SaudaNo ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@FAPROV_STATUS", fappstatus);
                                cmd.Parameters.AddWithValue("@FAPROV_REMARKS", fappRemark);
                                cmd.Parameters.AddWithValue("@DELIVERY_PERIOD", POmodel.DeliveryPeriod ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@DELIVERY_TO", POmodel.DeliveryTo ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@PAYTERM_CODE", POmodel.PaytermCode ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@REMARKS", POmodel.Remarks ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@DISC_AMT", POmodel.DiscAmt ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@CDISC_AMT", POmodel.CDiscAmt ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@TAX_CODE", POmodel.TaxCode ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@ITEM_TYPE", POmodel.ItemType ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@SUPPLY_TYPE", POmodel.SupplyType ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@TRAN_TYPE", POmodel.TranType ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@FORM_CODE", POmodel.FormCode ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@VEHICLE_NO", POmodel.VehicleNo ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@STATUS", POmodel.Status ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@WSID", gv.PubWorkStationID ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@LIP", gv.PubLocalId ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@LID", Environment.MachineName);

                                cmd.ExecuteNonQuery();

                            }


                            // Footer Insert

                            string delQry = @"DELETE FROM ORDER2 WHERE COMP_CODE = @COMP_CODE AND YEAR_CODE = @YEAR_CODE AND BRANCH_CODE = @BRANCH_CODE AND 
                                                V_TYPE = @V_TYPE AND V_NO = @V_NO";
                            using (SqlCommand cmd = new SqlCommand(delQry, con, transaction))
                            {
                                cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                                cmd.Parameters.AddWithValue("@YEAR_CODE", gv.PubFYearCode);
                                cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                                cmd.Parameters.AddWithValue("@V_TYPE", doctype);
                                cmd.Parameters.AddWithValue("@V_NO", POmodel.VNo ?? (object)DBNull.Value);

                                cmd.ExecuteNonQuery();
                            }

                            int i = 1;
                            foreach (var item in POmodel.ItemRecords)
                            {
                                using (SqlCommand cmd = new SqlCommand("[dbo].[sp_DOrder]", con, transaction))
                                {
                                    cmd.CommandType = CommandType.StoredProcedure;
                                    cmd.Parameters.AddWithValue("@Action", "FooterInsert");
                                    cmd.Parameters.AddWithValue("@DOC_ID", docid ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@YEAR_CODE", gv.PubFYearCode);
                                    cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                                    cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                                    cmd.Parameters.AddWithValue("@V_TYPE", doctype ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@V_NO", POmodel.VNo ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@V_DATE", POmodel.VDate ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@ITEM_CODE", item.ItemCode ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@ITEM_NAME", item.ItemName ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@NOS", item.NOS ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@QTY", item.Qty);
                                    cmd.Parameters.AddWithValue("@RATE", item.Rate ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@AMOUNT", item.Amount ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@TENACITY_GRPCODE", item.TenacityGrpCode ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@TENACITY_TYPE", item.TenacityType ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@TENACITY_CODE", item.TenacityCode ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@TENACITY_NAME", item.TenacityName ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@DELIVERY_DATE", item.DeliveryDate ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@SAUDA_TYPE", POmodel.SaudaType ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@SAUDA_NO", POmodel.SaudaNo ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@REMARKS", item.Remarks ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@STATUS", POmodel.Status ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@SNO", i++);
                                    cmd.Parameters.AddWithValue("@UUSER", gv.PubUserId ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@WSID", gv.PubWorkStationID ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@LIP", gv.PubLocalId ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@LID", Environment.MachineName);

                                    cmd.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();
                            //_logService.InsertLog("ORDER1", "DOrder", "Other Unused", logAction, POmodel.VType, POmodel.VNo.ToString(), POmodel.VDate);
                            //_logService.InsertLog("ORDER2", "DOrder", "Other Unused", logAction, POmodel.VType, POmodel.VNo.ToString(), POmodel.VDate);

                            return new RepositoryResponseData<object>
                            {
                                status = true,
                                message = "Data saved/updated successfully.",
                                data = new
                                {
                                    isWarning = isWarning,
                                    warningMessage = warningMessage,
                                    isSaved = true
                                }
                            };
                        }
                        catch (Exception ex)
                        {
                            transaction?.Rollback();
                            return new RepositoryResponseData<object> { status = false, message = "Transaction failed: " + ex.Message };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<object> { status = false, message = "Transaction failed: " + ex.Message };
            }
        }

        private async Task<(bool IsValid, string Message)> ValidateDOrder(SqlConnection con, PurchaseOrder model, bool isFinalApprovalBody)
        {

            var gv = _globalVariableService.GetGlobalVariables();
            var gs = await _globalVariableService.LoadGeneralSetting();

            // SAUDA QTY VS ORDER QTY
            decimal currentOrderQty = model.ItemRecords.Where(x => x.ItemCode > 0).Sum(x => x.Qty);

            string sqlSaudaQty = @"SELECT ISNULL(SUM(QTY),0) FROM SAUDA WHERE V_TYPE='SAUD' AND V_NO=@V_NO AND COMP_CODE=@COMP_CODE AND BRANCH_CODE=@BRANCH_CODE";

            using (var cmd = new SqlCommand(sqlSaudaQty, con))
            {
                cmd.Parameters.AddWithValue("@V_NO", model.SaudaNo);
                cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);

                decimal saudaQty = Convert.ToDecimal(await cmd.ExecuteScalarAsync());

                string sqlOldOrderQty = @"SELECT ISNULL(SUM(QTY),0) FROM ORDER2 WHERE SAUDA_TYPE='SAUD' AND SAUDA_NO=@SAUDA_NO AND COMP_CODE=@COMP_CODE
                                            AND BRANCH_CODE=@BRANCH_CODE AND V_TYPE='SORD' AND V_NO<>@V_NO";

                using var cmd2 = new SqlCommand(sqlOldOrderQty, con);
                cmd2.Parameters.AddWithValue("@SAUDA_NO", model.SaudaNo);
                cmd2.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                cmd2.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                cmd2.Parameters.AddWithValue("@V_NO", model.VNo);

                decimal oldOrderQty = Convert.ToDecimal(await cmd2.ExecuteScalarAsync());

                if (gs.pubDefSSINSO == "Yes" && Math.Round(currentOrderQty + oldOrderQty, 2) > saudaQty)
                {
                    string msg = $"Total Order Quantity ({currentOrderQty + oldOrderQty}) is greater than Sauda Quantity ({saudaQty}).";

                    if (gv.PubCompCode == "2" || gv.PubCompCode == "5")
                    {
                        return (true, msg); // Warning, saving allowed
                    }

                    return (false, msg); // Warning, saving stopped
                }
            }

            // SALES QTY VS ORDER QTY
            string sqlSales = @"SELECT ITEM_CODE, b.SHORTNAME, SUM(QTY) AS QTY FROM SALE2 a LEFT JOIN ITEM_MAST b ON a.ITEM_CODE=b.CODE
                                AND b.COMP_CODE=a.COMP_CODE WHERE a.STATUS<>2 AND ORD_TYPE='SORD' AND ORD_NO=@ORD_NO AND a.COMP_CODE=@COMP_CODE 
                                AND a.BRANCH_CODE=@BRANCH_CODE
                                GROUP BY a.ITEM_CODE,b.SHORTNAME";

            using var salesCmd = new SqlCommand(sqlSales, con);

            salesCmd.Parameters.AddWithValue("@ORD_NO", model.VNo);
            salesCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
            salesCmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);

            using var reader = await salesCmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                int itemCode = Convert.ToInt32(reader["ITEM_CODE"]);
                string itemName = reader["SHORTNAME"] == DBNull.Value ? "" : reader["SHORTNAME"].ToString();
                decimal soldQty = Convert.ToDecimal(reader["QTY"]);

                var matchingItems = model.ItemRecords.Where(x => x.ItemCode == itemCode).ToList();

                // Item not found in Order
                if (!matchingItems.Any())
                {
                    return (false, $"Item :({itemCode}) {itemName} and Sale qty ={soldQty} not found in Order, serial no {model.VNo} as per sales record.");
                }

                decimal orderQty = matchingItems.Sum(x => x.Qty);

                // Sold Qty > Order Qty
                if (soldQty > orderQty)
                {
                    return (false, $"Item : {itemName} and Order Qty ({orderQty}) can not less than Sold Qty ({soldQty})");
                }
            }

            return (true, "");
        }

        public async Task<RepositoryResponseData<object>> GetDOrderRecordsById(int id, string vType)
        {
            try
            {

                if (string.IsNullOrEmpty(vType) || id <= 0)
                {
                    return new RepositoryResponseData<object> { status = false, message = "Invalid ID" };
                }
                var userSession = _globalVariableService.GetGlobalVariables();
                var parametersHeader = new Dictionary<string, object>
                {
                { "@COMP_CODE", int.Parse(userSession.PubCompCode) },
                { "@YEAR_CODE", int.Parse(userSession.PubFYearCode) },
                { "@BRANCH_CODE", userSession.PubBranchCode },
                { "@V_TYPE", vType},
                { "@V_NO", id },
                { "@Action", "DOrderHeader" }
                };

                var parametersDetail = new Dictionary<string, object>
                {
                { "@COMP_CODE", int.Parse(userSession.PubCompCode) },
                { "@YEAR_CODE", int.Parse(userSession.PubFYearCode) },
                { "@BRANCH_CODE", userSession.PubBranchCode },
                { "@V_TYPE", vType},
                { "@V_NO", id },
                { "@Action", "DOrderDetail" }
                };

                var parametersExistingItems = new Dictionary<string, object>
                {
                    { "@COMP_CODE", int.Parse(userSession.PubCompCode) },
                    { "@BRANCH_CODE", userSession.PubBranchCode },
                    { "@V_NO", id },
                    { "@Action", "ExistingDOrderItems" }
                };

                var header = await _dbHelper.GetJsonFromProcedureAsync("[dbo].[sp_DOrder]", parametersHeader);
                var detail = await _dbHelper.GetJsonFromProcedureAsync("[dbo].[sp_DOrder]", parametersDetail);
                var existingItems = await _dbHelper.GetJsonFromProcedureAsync("[dbo].[sp_DOrder]", parametersExistingItems);

                return new RepositoryResponseData<object>
                {
                    status = true,
                    data = new
                    {
                        header,
                        detail,
                        existingItems
                    }
                };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<object> { status = false, message = ex.Message };
            }
        }

        public RepositoryResponseData<object> GetOrderAdjustment(int ordNo)
        {
            try
            {
                var result = new List<object>();
                var gv = _globalVariableService.GetGlobalVariables();

                string qry = @"SELECT a.v_no AS BillNo, FORMAT(a.v_Date, 'dd/MM/yyyy') AS BillDate, IIF(ISNULL(b.SHORTNAME, '') = '', b.Name, b.SHORTNAME) AS ItemName,
                                SUM(a.qty) AS Quantity FROM SALE2 a LEFT JOIN item_mast b ON a.ITEM_CODE = b.CODE AND a.COMP_CODE = b.COMP_CODE
                                WHERE a.Status <> 2 AND a.ORD_TYPE='SORD' AND a.ORD_NO = @ORD_NO AND a.comp_code = @COMP_CODE AND a.branch_code = @BRANCH_CODE
                                GROUP BY a.v_no, a.v_Date, b.SHORTNAME, b.NAME ORDER BY a.V_NO";

                using (SqlConnection con = _dbcontext.GetErpConnection())
                using (SqlCommand cmd = new SqlCommand(qry, con))
                {
                    cmd.Parameters.AddWithValue("@ORD_NO", ordNo);
                    cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                    cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);

                    if (con.State != ConnectionState.Open)
                        con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            result.Add(new
                            {
                                BillNo = dr["BillNo"],
                                BillDate = dr["BillDate"],
                                ItemName = dr["ItemName"],
                                Quantity = dr["Quantity"]
                            });
                        }
                    }
                }

                return new RepositoryResponseData<object> { status = true, data = result };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<object> { status = false, message = ex.Message };
            }
        }

        public RepositoryResponse SaveDispatchDetails(List<DispatchDeliveryPlaning> dispatch, string doctype)
        {
            var gv = _globalVariableService.GetGlobalVariables();

            if (dispatch == null || dispatch.Count == 0)
                return new RepositoryResponse { status = false, message = "Invalid delivery plan data." };

            var validation = ValidateDispatchDetails(dispatch);

            if (!validation.status)
            {
                return new RepositoryResponse { status = false, message = validation.message };
            }

            try
            {
                using var conn = _dbcontext.GetErpConnection();
                conn.Open();

                using var transaction = conn.BeginTransaction();

                try
                {
                    int vNo = dispatch[0].v_no;

                    string deleteSql = @"DELETE FROM ORDER_DELPLAN WHERE COMP_CODE = @COMP_CODE AND V_NO = @V_NO AND BRANCH_CODE = @BRANCH_CODE
                                        AND YEAR_CODE = @YEAR_CODE AND V_TYPE = @V_TYPE";

                    using (var deleteCmd = new SqlCommand(deleteSql, conn, transaction))
                    {
                        deleteCmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                        deleteCmd.Parameters.AddWithValue("@V_NO", vNo);
                        deleteCmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                        deleteCmd.Parameters.AddWithValue("@YEAR_CODE", gv.PubFYearCode);
                        deleteCmd.Parameters.AddWithValue("@V_TYPE", doctype);
                        deleteCmd.ExecuteNonQuery();
                    }

                    string qry = @"INSERT INTO ORDER_DELPLAN (YEAR_CODE, COMP_CODE, BRANCH_CODE, V_TYPE, V_NO, DOC_ID, V_DATE, SNO, ITEM_NAME, ITEM_CODE, 
                                    DELIVERY_DATE, QTY, BAL_QTY, UUSER, UDATE, EUSER, EDATE, AED, WSID, LIP, LID, Remarks)
                                    VALUES (@YEAR_CODE, @COMP_CODE, @BRANCH_CODE, @V_TYPE, @V_NO, @DOC_ID, @V_DATE, @SNO, @ITEM_NAME, @ITEM_CODE, @DELIVERY_DATE, 
                                    @QTY, @BAL_QTY, @UUSER, @UDATE, @EUSER, @EDATE, @AED, @WSID, @LIP, @LID, @Remarks)";

                    int sno = 1;

                    foreach (var item in dispatch)
                    {
                        using var cmd = new SqlCommand(qry, conn, transaction);

                        cmd.Parameters.AddWithValue("@YEAR_CODE", gv.PubFYearCode);
                        cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                        cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                        cmd.Parameters.AddWithValue("@V_TYPE", doctype);
                        cmd.Parameters.AddWithValue("@V_NO", item.v_no);
                        cmd.Parameters.AddWithValue("@DOC_ID", doctype + item.v_no);
                        cmd.Parameters.AddWithValue("@V_DATE", item.V_DATE ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@SNO", sno++);
                        cmd.Parameters.AddWithValue("@ITEM_NAME", item.ItemName ?? "");
                        cmd.Parameters.AddWithValue("@ITEM_CODE", item.ItemCode);
                        cmd.Parameters.AddWithValue("@DELIVERY_DATE", item.DeliveryDate);
                        cmd.Parameters.AddWithValue("@QTY", item.Qty);
                        cmd.Parameters.AddWithValue("@BAL_QTY", DBNull.Value);
                        cmd.Parameters.AddWithValue("@UUSER", gv.PubUserId);
                        cmd.Parameters.AddWithValue("@UDATE", DateTime.Now);
                        cmd.Parameters.AddWithValue("@EUSER", gv.PubUserId);
                        cmd.Parameters.AddWithValue("@EDATE", DBNull.Value);
                        cmd.Parameters.AddWithValue("@AED", "A");
                        cmd.Parameters.AddWithValue("@WSID", gv.PubWorkStationID);
                        cmd.Parameters.AddWithValue("@LIP", gv.PubLocalId);
                        cmd.Parameters.AddWithValue("@LID", Environment.MachineName);
                        cmd.Parameters.AddWithValue("@Remarks", item.Remarks ?? "");

                        cmd.ExecuteNonQuery();
                    }

                    transaction.Commit();

                    return new RepositoryResponse { status = true, message = "Delivery plan saved successfully." };
                }
                catch (Exception ex)
                {
                    transaction.Rollback();

                    return new RepositoryResponse { status = false, message = $"Save failed: {ex.Message}" };
                }
            }
            catch (Exception ex)
            {
                return new RepositoryResponse { status = false, message = ex.Message };
            }
        }
        private (bool status, string message) ValidateDispatchDetails(List<DispatchDeliveryPlaning> dispatch)
        {
            if (dispatch == null || dispatch.Count == 0)
                return (false, "No Record in grid to save.");

            var gv = _globalVariableService.GetGlobalVariables();

            try
            {
                int vNo = dispatch[0].v_no;

                using var conn = _dbcontext.GetErpConnection();
                conn.Open();

                string sql = @"SELECT ITEM_CODE, ISNULL(SUM(QTY), 0) AS QTY FROM ORDER2 WHERE V_TYPE = 'SORD' AND V_NO = @V_NO AND COMP_CODE = @COMP_CODE
                                AND BRANCH_CODE = @BRANCH_CODE AND YEAR_CODE = @YEAR_CODE GROUP BY ITEM_CODE";

                var orderItems = new Dictionary<int, decimal>();

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@V_NO", vNo);
                    cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                    cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                    cmd.Parameters.AddWithValue("@YEAR_CODE", gv.PubFYearCode);

                    using var reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        orderItems[Convert.ToInt32(reader["ITEM_CODE"])] = Convert.ToDecimal(reader["QTY"]);
                    }
                }

                // Total Qty validation
                decimal orderTotalQty = orderItems.Values.Sum();
                decimal planTotalQty = dispatch.Sum(x => x.Qty);

                if (planTotalQty != orderTotalQty)
                {
                    return (false, $"Qty not matched. Order Qty: {orderTotalQty},<br>Delivery Plan Qty: {planTotalQty}.");
                }

                // Item-wise Qty validation
                foreach (var item in orderItems)
                {
                    decimal planQty = dispatch
                        .Where(x => x.ItemCode == item.Key)
                        .Sum(x => x.Qty);

                    if (planQty != item.Value)
                    {
                        return (false, $"Qty not matched of Item Code => {item.Key}.<br>Order Qty: {item.Value}, Delivery Plan Qty: {planQty}.");
                    }
                }

                return (true, "Validation successful.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public RepositoryResponseData<List<DispatchDeliveryPlaning>> GetDispatchDeliveryPlan(int vNo, string doctype)
        {
            try
            {
                var gv = _globalVariableService.GetGlobalVariables();
                var list = new List<DispatchDeliveryPlaning>();

                string sql = @"SELECT ITEM_CODE, ITEM_NAME, DELIVERY_DATE, QTY, Remarks
                       FROM ORDER_DELPLAN
                       WHERE V_TYPE = @V_TYPE AND V_NO = @V_NO AND COMP_CODE = @COMP_CODE
                       AND BRANCH_CODE = @BRANCH_CODE AND YEAR_CODE = @YEAR_CODE
                       ORDER BY SNO";

                using var conn = _dbcontext.GetErpConnection();
                conn.Open();

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@V_NO", vNo);
                cmd.Parameters.AddWithValue("@V_TYPE", doctype);
                cmd.Parameters.AddWithValue("@COMP_CODE", gv.PubCompCode);
                cmd.Parameters.AddWithValue("@BRANCH_CODE", gv.PubBranchCode);
                cmd.Parameters.AddWithValue("@YEAR_CODE", gv.PubFYearCode);

                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    list.Add(new DispatchDeliveryPlaning
                    {
                        ItemCode = Convert.ToInt32(reader["ITEM_CODE"]),
                        ItemName = reader["ITEM_NAME"]?.ToString(),
                        DeliveryDate = Convert.ToDateTime(reader["DELIVERY_DATE"]),
                        Qty = Convert.ToDecimal(reader["QTY"]),
                        Remarks = reader["Remarks"]?.ToString(),
                        v_no = vNo
                    });
                }

                return new RepositoryResponseData<List<DispatchDeliveryPlaning>> { status = true, data = list };
            }
            catch (Exception ex)
            {
                return new RepositoryResponseData<List<DispatchDeliveryPlaning>> { status = false, message = ex.Message };
            }
        }
    }
}
