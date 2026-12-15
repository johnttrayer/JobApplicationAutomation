using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using JobApplicationAutomation.Web.Models;

namespace JobApplicationAutomation.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("ApplicationPipeline", "JobApplication");

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}
