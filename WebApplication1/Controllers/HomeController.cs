using Microsoft.AspNetCore.Mvc;

namespace CoffeeShopApi.Controllers;

public class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}