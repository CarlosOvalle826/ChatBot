using System;
using Microsoft.Data.Sqlite;
using System.IO;

namespace ChatBot.Services
{
    // Crea la base de datos si no existe y siembra datos básicos (Knowledge + Agencies)
    public class DbInitializer
    {
        private readonly string _dbPath;

        public DbInitializer(string dbPath)
        {
            _dbPath = dbPath;
        }

        public void Initialize()
        {
            var dir = Path.GetDirectoryName(_dbPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var firstTime = !File.Exists(_dbPath);

            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Knowledge (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Question TEXT NOT NULL,
    Answer TEXT NOT NULL
);
";
            cmd.ExecuteNonQuery();

            if (firstTime)
            {
                using var insert = conn.CreateCommand();
                insert.CommandText = @"
INSERT INTO Knowledge(Question, Answer) VALUES
('¿Cuál es el horario del banco?','Nuestro horario de atención es de lunes a viernes de 9:00 a 17:00 y sábados de 9:00 a 13:00.'),
('¿Cómo abro una cuenta de ahorro?','Para abrir una cuenta de ahorro necesitas: DPI, comprobante de domicilio y llenar la solicitud en una agencia.'),
('¿Qué tipos de préstamos hay?','Ofrecemos préstamos personales, vehiculares y para vivienda. Los requisitos varían según el producto.'),
('¿Dónde están las agencias?','Tenemos agencias en Ciudad de Guatemala, Quetzaltenango y Cobán. Indica tu zona y te ayudo a ubicar la más cercana.');
";
                insert.ExecuteNonQuery();
            }

            // Crear tabla Agencies
            using var cmd2 = conn.CreateCommand();
            cmd2.CommandText = @"
CREATE TABLE IF NOT EXISTS Agencies (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    City TEXT NOT NULL,
    Zone TEXT,
    Address TEXT,
    Phone TEXT
);
";
            cmd2.ExecuteNonQuery();

            // Semillas para Agencies (solo la primera vez)
            if (firstTime)
            {
                using var insertAg = conn.CreateCommand();
                insertAg.CommandText = @"
INSERT INTO Agencies(City, Zone, Address, Phone) VALUES
('Ciudad de Guatemala', 'Zona 1', '6a Avenida 3-45, Zona 1, Ciudad de Guatemala', '2276-0001'),
('Ciudad de Guatemala', 'Zona 10', 'Calzada Roosevelt 12-34, Zona 10, Ciudad de Guatemala', '2276-0010'),
('Ciudad de Guatemala', 'Zona 9', 'Av. Reforma 5-67, Zona 9, Ciudad de Guatemala', '2276-0009'),
('Quetzaltenango', 'Centro', '1a Calle 2-10, Quetzaltenango', '7761-0000'),
('Cobán', 'Centro', '6a Avenida 4-20, Cobán', '7952-0000');
";
                insertAg.ExecuteNonQuery();
            }
        }
    }
}
