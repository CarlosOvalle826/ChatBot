using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace ChatBot.Services
{
    public class KnowledgeItem
    {
        public int Id { get; set; }
        public string Question { get; set; } = "";
        public string Answer { get; set; } = "";
    }

    public class SqlKnowledgeService
    {
        private readonly string _dbPath;
        private readonly ILogger<SqlKnowledgeService> _logger;

        public SqlKnowledgeService(string dbPath, ILogger<SqlKnowledgeService> logger)
        {
            _dbPath = dbPath;
            _logger = logger;
        }

        // Obtiene todos los items desde la DB
        public IEnumerable<KnowledgeItem> GetAll()
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Question, Answer FROM Knowledge";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                yield return new KnowledgeItem
                {
                    Id = rdr.GetInt32(0),
                    Question = rdr.GetString(1),
                    Answer = rdr.GetString(2)
                };
            }
        }

        // Tokenizador simple
        private static IEnumerable<string> Tokenize(string text)
        {
            var lower = text?.ToLowerInvariant() ?? "";
            return Regex.Matches(lower, @"\w+")
                        .Select(m => m.Value)
                        .Where(s => s.Length > 1);
        }

        // Jaccard
        private static double JaccardScore(string a, string b)
        {
            var s1 = new HashSet<string>(Tokenize(a));
            var s2 = new HashSet<string>(Tokenize(b));
            if (s1.Count == 0 && s2.Count == 0) return 1.0;
            if (s1.Count == 0 || s2.Count == 0) return 0.0;
            var inter = s1.Intersect(s2).Count();
            var uni = s1.Union(s2).Count();
            return (double)inter / uni;
        }

        // Busca la mejor coincidencia: devuelve item y score
        public (KnowledgeItem? item, double score) FindBestMatch(string userText)
        {
            if (string.IsNullOrWhiteSpace(userText)) return (null, 0);

            KnowledgeItem? best = null;
            double bestScore = 0.0;

            foreach (var it in GetAll())
            {
                var score = JaccardScore(userText, it.Question);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = it;
                }
                // Log individual candidate (opcional, comentalo si resulta muy verboso)
                _logger.LogDebug("Compare Q(id={Id}): '{Q}' with '{User}' => score={Score:F3}", it.Id, it.Question, userText, score);
            }

            if (best != null)
            {
                _logger.LogInformation("Best match: id={Id} score={Score:F3} question='{Q}'", best.Id, bestScore, best.Question);
            }
            else
            {
                _logger.LogInformation("No KB candidates found for '{User}'", userText);
            }

            return (best, bestScore);
        }

        // Insertar nuevo item (útil para el endpoint add)
        public void Insert(string question, string answer)
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Knowledge(Question, Answer) VALUES ($q, $a)";
            cmd.Parameters.AddWithValue("$q", question);
            cmd.Parameters.AddWithValue("$a", answer);
            cmd.ExecuteNonQuery();
            _logger.LogInformation("Inserted KB item: '{Q}'", question);
        }
    }
}
