using TOEIC.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TOEIC.Web.Controllers;

public class HomeController : TOEICControllerBase
{
    [AllowAnonymous]
    public ActionResult Index()
    {
        return View();
    }
}
