using Microsoft.AspNetCore.Mvc;
using ChatBot.Services;

namespace ChatBot.Controllers
{
    [ApiController]
    [Route("api/agencies")]
    public class AgencyController : ControllerBase
    {
        private readonly AgencyService _service;

        public AgencyController(AgencyService service)
        {
            _service = service;
        }

        // GET /api/agencies/search?city=Guatemala&q=Zona%201
        [HttpGet("search")]
        public IActionResult Search([FromQuery] string? city, [FromQuery] string? q)
        {
            var items = _service.Search(city, q).Select(a => new {
                a.Id,
                a.City,
                a.Zone,
                a.Address,
                a.Phone
            }).ToList();
            return Ok(items);
        }
    }
}
