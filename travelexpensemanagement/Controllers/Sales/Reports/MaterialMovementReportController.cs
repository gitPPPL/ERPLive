using Microsoft.AspNetCore.Mvc;

namespace travelexpensemanagement.Controllers.Sales.Reports
{
    public class MaterialMovementReportController : Controller
    {
        public IActionResult Index()
        {
            return View("~/Views/Sales/Reports/MaterialMovementReport/Index.cshtml");
        }
    }
}
