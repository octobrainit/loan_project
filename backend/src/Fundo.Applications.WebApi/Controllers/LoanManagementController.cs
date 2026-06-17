using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace Fundo.Applications.WebApi.Controllers
{
    /// <summary>
    /// Legacy health/liveness stub retained for backward compatibility.
    /// </summary>
    [AllowAnonymous]
    [Route("/loan")]
    public class LoanManagementController : Controller
    {
        [HttpGet]
        public Task<ActionResult> Get()
        {
            return Task.FromResult<ActionResult>(Ok());
        }
    }
}
