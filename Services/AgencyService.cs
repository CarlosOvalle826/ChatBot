using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace ChatBot.Services
{
    public class Agency
    {
        public int Id { get; set; }
        public string City { get; set; } = "";
        public string Zone { get; set; } = "";
        public string Address { get; set; } = "";
        public string Phone { get; set; } = "";
    }

    public class AgencyService
    {
        private readonly string _dbPath;
        private readonly ILogger<AgencyService> _logger;

        public AgencyService(string dbPath, ILogger<AgencyService> logger)
        {
            _dbPath = dbPath;
            _logger = logger;
        }

        // Busca agencias por ciudad y/o zona (simple match contains, case-insensitive)
        public IEnumerable<Agency> Search(string? city, string? query)
        {
            var results = new List<Agency>();
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            using var cmd = conn.CreateCommand();

            // Busqueda sencilla: filtrar por city y zone/contains(query)
            // Usamos parámetros para evitar inyección
            if (!string.IsNullOrWhiteSpace(city) && !string.IsNullOrWhiteSpace(query))
            {
                cmd.CommandText = @"
        SELECT Id, City, Zone, Address, Phone
        FROM Agencies
        WHERE LOWER(City) LIKE $city
        AND (LOWER(Zone) LIKE $q OR LOWER(Address) LIKE $q)";
                cmd.Parameters.AddWithValue("$city", $"%{city.ToLowerInvariant()}%");
                cmd.Parameters.AddWithValue("$q", $"%{query.ToLowerInvariant()}%");
            }
            else if (!string.IsNullOrWhiteSpace(city))
            {
                cmd.CommandText = "SELECT Id, City, Zone, Address, Phone FROM Agencies WHERE LOWER(City) LIKE $city";
                cmd.Parameters.AddWithValue("$city", $"%{city.ToLowerInvariant()}%");
            }
            else if (!string.IsNullOrWhiteSpace(query))
            {
                cmd.CommandText = "SELECT Id, City, Zone, Address, Phone FROM Agencies WHERE LOWER(Zone) LIKE $q OR LOWER(Address) LIKE $q";
                cmd.Parameters.AddWithValue("$q", $"%{query.ToLowerInvariant()}%");
            }
            else
            {
                cmd.CommandText = "SELECT Id, City, Zone, Address, Phone FROM Agencies ORDER BY City, Zone";


            }

            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                results.Add(new Agency
                {
                    Id = rdr.GetInt32(0),
                    City = rdr.GetString(1),
                    Zone = rdr.IsDBNull(2) ? "" : rdr.GetString(2),
                    Address = rdr.IsDBNull(3) ? "" : rdr.GetString(3),
                    Phone = rdr.IsDBNull(4) ? "" : rdr.GetString(4)
                });
            }

            _logger.LogInformation("Agency search city='{City}' q='{Q}' found {Count} results", city, query, results.Count);
            return results;
        }

        // Helper: buscar por zona exacta + ciudad
        public Agency? FindByCityAndZone(string city, string zone)
        {
            return Search(city, zone).FirstOrDefault();
        }
    }
}
