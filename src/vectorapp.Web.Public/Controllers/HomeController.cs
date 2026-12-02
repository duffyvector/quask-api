using Microsoft.AspNetCore.Mvc;
using vectorapp.Web.Controllers;

namespace vectorapp.Web.Public.Controllers;

public class HomeController : vectorappControllerBase
{
    public ActionResult Index()
    {
        return View();
    }
}

