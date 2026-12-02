using Microsoft.Data.SqlClient;
using SIGEPROS.Models;
using System.Data;

namespace SIGEPROS.Services
{
    public class DBDocumentosService
    {
        private readonly DBService _dbservice;
        private readonly ConfiguracionArchivos _cfg;
        public DBDocumentosService(DBService dbservice, IConfiguration configuracion)
        {
            _dbservice = dbservice;
            _cfg = ConfiguracionArchivos.Crear(configuracion);
        }

        public List<TipoDocumentoModel> GetTiposDocumento()
        {
            var listado = new List<TipoDocumentoModel>();

            try
            {
                using (var connection = new SqlConnection(_dbservice.GetConnectionString()))
                using (var command = connection.CreateCommand())
                {
                    command.CommandType = CommandType.Text;
                    command.CommandText = "SELECT Codigo, Nombre, Activo FROM TipoDocumento WHERE Activo = 1 ORDER BY Nombre ASC";

                    connection.Open();
                    using (var dr = command.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            listado.Add(new TipoDocumentoModel
                            {
                                Codigo = dr["Codigo"]?.ToString()?.Trim() ?? string.Empty,
                                Nombre = dr["Nombre"]?.ToString()?.Trim() ?? string.Empty,
                                Activo = dr["Activo"] != DBNull.Value && Convert.ToBoolean(dr["Activo"])
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al consultar TipoDocumento: {ex.Message}");
            }

            return listado;
        }

        public int ExisteDocumentoAdjunto(string rut, string factura)
        {
            string rutSanitizado = new string((rut ?? string.Empty).Where(char.IsDigit).ToArray());
            if (string.IsNullOrWhiteSpace(rutSanitizado) || string.IsNullOrWhiteSpace(factura))
                return 0;

            string basePathAdjuntos = _cfg.RutaBaseFisicaDocumentoAdjuntoBase;
            string basePathComision = _cfg.RutaBaseFisicaComision;
            string prefijo = _cfg.Prefijo;

            try
            {
                // 1. Verificar si existe factura de comisión en su carpeta dedicada
                if (!string.IsNullOrWhiteSpace(basePathComision))
                {
                    string archivoComision = Path.Combine(basePathComision, $"{prefijo}{rutSanitizado}_{factura}.pdf");
                    if (File.Exists(archivoComision))
                        return 1;
                }

                // 2. Verificar documentos adjuntos en la carpeta del proveedor
                if (!string.IsNullOrWhiteSpace(basePathAdjuntos))
                {
                    string proveedorFolder = Path.Combine(basePathAdjuntos, rutSanitizado);
                    if (Directory.Exists(proveedorFolder))
                    {
                        string searchPattern = $"*_{factura}_*.pdf";
                        if (Directory.EnumerateFiles(proveedorFolder, searchPattern, SearchOption.TopDirectoryOnly).Any())
                            return 1;

                        // Búsqueda flexible por si no tiene separadores estrictos
                        if (Directory.EnumerateFiles(proveedorFolder, $"*{factura}*.pdf", SearchOption.TopDirectoryOnly).Any())
                            return 1;
                    }
                }

                return 0;
            }
            catch (UnauthorizedAccessException)
            {
                return 0;
            }
        }
    }
}
