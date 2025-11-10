using Microsoft.AspNetCore.Mvc;
using ChatBot.Services;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace ChatBot.Controllers
{
    [ApiController]
    [Route("api/kb")]
    public class KnowledgeController : ControllerBase
    {
        private readonly SqlKnowledgeService _kbService;
        private readonly DbInitializer _initializer;
        private readonly ILogger<KnowledgeController> _logger;

        public KnowledgeController(SqlKnowledgeService kbService, DbInitializer initializer, ILogger<KnowledgeController> logger)
        {
            _kbService = kbService;
            _initializer = initializer;
            _logger = logger;
        }

        [HttpGet("list")]
        public IActionResult List()
        {
            var list = _kbService.GetAll().Select(i => new { i.Id, i.Question, i.Answer }).ToList();
            return Ok(list);
        }

        [HttpPost("add")]
        public IActionResult Add([FromBody] KnowledgeEntryModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Question) || string.IsNullOrWhiteSpace(model.Answer))
                return BadRequest("Question and Answer required.");

            _kbService.Insert(model.Question, model.Answer);
            return Ok(new { ok = true });
        }

        [HttpGet("search")]
        public IActionResult Search([FromQuery] string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return BadRequest("Query parameter 'q' required.");
            var (item, score) = _kbService.FindBestMatch(q);
            if (item == null) return NotFound(new { message = "No match" });
            return Ok(new { id = item.Id, question = item.Question, answer = item.Answer, score });
        }

        [HttpPost("reload")]
        public IActionResult Reload()
        {
            // Si quieres reseedear (recrear tablas/semillas), puedes ejecutar Initialize()
            _initializer.Initialize();
            _logger.LogInformation("DB initializer executed via /api/kb/reload");
            return Ok(new { ok = true });
        }

        public class KnowledgeEntryModel
        {
            public string Question { get; set; } = "";
            public string Answer { get; set; } = "";
        }
    }
}
