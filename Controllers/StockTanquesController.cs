using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using FormBuilder.API.Data;
using FormBuilder.API.Models;
using FormBuilder.API.Services;

namespace FormBuilder.API.Controllers
{
    /// <summary>
    /// 📦 STOCK DE TANQUES (MT-04) — cuánto gas hay, por producto y por botella.
    ///
    /// Lee las altas del FOR-MT-04 (RECEPCIÓN DE TANQUES DE GAS), que es donde
    /// entran las botellas: de cada fila toma PRODUCTO, # BOTELLA y PESO, y arma
    /// el total por producto con el detalle de cada botella y de cada formulario
    /// (fecha, número de formulario y libras ingresadas).
    ///
    /// Además guarda un UMBRAL por producto (inventario de seguridad) y una lista
    /// de correos: cuando el stock queda por debajo, se puede avisar por mail.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class StockTanquesController : ControllerBase
    {
        private const int TEMPLATE_MT04 = 162;   // FOR-MT-10 · Recepción de Tanques de Gas
        private const int TEMPLATE_MT07 = 160;   // FOR-MT-07 · Control de Consumo Diario (salidas)
        private const string NOMBRE_CONFIG = "STOCK_TANQUES";

        private readonly ApplicationDbContext _context;
        private readonly IEmailService _email;
        private readonly ILogger<StockTanquesController> _logger;

        public StockTanquesController(ApplicationDbContext context, IEmailService email, ILogger<StockTanquesController> logger)
        {
            _context = context;
            _email = email;
            _logger = logger;
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private static string Norm(string? s) =>
            (s ?? string.Empty).Trim().ToUpperInvariant()
                .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
                .Replace("Ó", "O").Replace("Ú", "U").Replace("Ñ", "N");

        private static string Texto(JsonElement fila, string clave)
        {
            if (fila.ValueKind != JsonValueKind.Object) return "";
            foreach (var p in fila.EnumerateObject())
            {
                if (Norm(p.Name) == clave)
                    return p.Value.ValueKind == JsonValueKind.String
                        ? (p.Value.GetString() ?? "")
                        : p.Value.ToString();
            }
            return "";
        }

        private static string TextoQueContenga(JsonElement fila, string contiene, string excluir = "")
        {
            if (fila.ValueKind != JsonValueKind.Object) return "";
            foreach (var p in fila.EnumerateObject())
            {
                var n = Norm(p.Name);
                if (n.Contains(contiene) && (excluir == "" || !n.Contains(excluir)))
                    return p.Value.ValueKind == JsonValueKind.String
                        ? (p.Value.GetString() ?? "")
                        : p.Value.ToString();
            }
            return "";
        }

        private static decimal Numero(string v)
        {
            v = (v ?? "").Replace(",", ".").Trim();
            return decimal.TryParse(v, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0m;
        }

        /// <summary>Configuración guardada (umbrales + correos).</summary>
        private async Task<ConfigStockDto> LeerConfigAsync()
        {
            var fila = await _context.ConfiguracionesReporte.AsNoTracking()
                .FirstOrDefaultAsync(c => c.TemplateID == TEMPLATE_MT04 && c.Nombre == NOMBRE_CONFIG);
            if (fila == null || string.IsNullOrWhiteSpace(fila.Operaciones))
                return new ConfigStockDto();
            try
            {
                return JsonSerializer.Deserialize<ConfigStockDto>(fila.Operaciones,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ConfigStockDto();
            }
            catch
            {
                return new ConfigStockDto();
            }
        }

        /// <summary>Totales por producto a partir de los formularios del MT-04.</summary>
        private async Task<List<ProductoStockDto>> CalcularAsync()
        {
            var forms = await _context.FilledForms.AsNoTracking()
                .Where(f => f.TemplateID == TEMPLATE_MT04)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new { f.FormID, f.BodyData, f.CreatedAt })
                .ToListAsync();

            var productos = new Dictionary<string, ProductoStockDto>();

            // Saldo actual de cada lote: para mostrar, al lado del valor de
            // ingreso, cuánto queda hoy en el inventario (los consumos del MT-07
            // ya están descontados ahí).
            var saldoPorLote = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in await _context.LotesInventario.AsNoTracking()
                         .Select(x => new { x.NumeroLote, x.Saldo })
                         .ToListAsync())
            {
                if (string.IsNullOrWhiteSpace(l.NumeroLote)) continue;
                if (!saldoPorLote.ContainsKey(l.NumeroLote.Trim()))
                    saldoPorLote[l.NumeroLote.Trim()] = l.Saldo;
            }

            foreach (var f in forms)
            {
                if (string.IsNullOrWhiteSpace(f.BodyData)) continue;
                JsonDocument doc;
                try { doc = JsonDocument.Parse(f.BodyData); } catch { continue; }

                using (doc)
                {
                    if (doc.RootElement.ValueKind != JsonValueKind.Array) continue;

                    foreach (var bloque in doc.RootElement.EnumerateArray())
                    {
                        if (bloque.ValueKind != JsonValueKind.Object) continue;
                        if (!bloque.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) continue;

                        foreach (var fila in data.EnumerateArray())
                        {
                            if (fila.ValueKind != JsonValueKind.Object) continue;

                            var producto = TextoQueContenga(fila, "PRODUCTO");
                            var botella = TextoQueContenga(fila, "BOTELLA");
                            var lote = TextoQueContenga(fila, "LOTE INTERNO")
                                       is var li && !string.IsNullOrWhiteSpace(li) ? li
                                       : TextoQueContenga(fila, "LOTE", "PROVEEDOR").Trim();
                            var loteProveedor = TextoQueContenga(fila, "LOTE PROVEEDOR");
                            // El valor puede venir como PESO (lb) o como PRESIÓN PSI
                            // según cómo se armó la tabla del MT-04. Antes solo se
                            // buscaba "PESO" y en las tablas con PRESIÓN PSI el total
                            // salía en 0 aunque hubiera 70 lotes cargados.
                            var valorPeso = TextoQueContenga(fila, "PESO");
                            var unidad = "lb";
                            if (string.IsNullOrWhiteSpace(valorPeso))
                            {
                                valorPeso = TextoQueContenga(fila, "PRESION");
                                if (string.IsNullOrWhiteSpace(valorPeso)) valorPeso = TextoQueContenga(fila, "PSI");
                                if (!string.IsNullOrWhiteSpace(valorPeso)) unidad = "PSI";
                            }
                            var peso = Numero(valorPeso);

                            if (string.IsNullOrWhiteSpace(producto) && peso <= 0) continue;
                            if (string.IsNullOrWhiteSpace(producto)) producto = "(sin producto)";

                            var clave = Norm(producto);
                            if (!productos.TryGetValue(clave, out var p))
                            {
                                p = new ProductoStockDto { Producto = producto.Trim() };
                                productos[clave] = p;
                            }

                            p.TotalLbs += peso;
                            p.Filas++;
                            if (unidad == "PSI" && p.Unidad == "lb") p.Unidad = "PSI";

                            var b = botella.Trim();
                            if (!string.IsNullOrWhiteSpace(b) && !p.Botellas.Contains(b)) p.Botellas.Add(b);
                            var l = (string.IsNullOrWhiteSpace(lote) ? loteProveedor : lote).Trim();
                            if (!string.IsNullOrWhiteSpace(l)) p.Lotes.Add(l);

                            p.Ingresos.Add(new IngresoStockDto
                            {
                                FormId = f.FormID,
                                Fecha = f.CreatedAt.Date,
                                Botella = b,
                                Lote = l,
                                LoteProveedor = loteProveedor.Trim(),
                                Peso = peso,
                                SaldoActual = !string.IsNullOrWhiteSpace(l) && saldoPorLote.ContainsKey(l.Trim())
                                    ? saldoPorLote[l.Trim()]
                                    : (decimal?)null,
                            });
                        }
                    }
                }
            }

            // Agrupar los ingresos por formulario (fecha + subtotal + lotes)
            foreach (var p in productos.Values)
            {
                p.DetallePorFormulario = p.Ingresos
                    .GroupBy(i => i.FormId)
                    .Select(g => new FormularioStockDto
                    {
                        FormId = g.Key,
                        Fecha = g.Min(x => x.Fecha),
                        SubtotalLbs = g.Sum(x => x.Peso),
                        Botellas = g.Select(x => x.Botella).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList(),
                        Lotes = g.Select(x => x.Lote).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList(),
                    })
                    .OrderByDescending(x => x.Fecha)
                    .ToList();

                p.BotellasCount = p.Botellas.Count;
                p.LotesCount = p.Lotes.Count;
            }

            // ── CONSUMOS (FOR-MT-07) ────────────────────────────────────────
            // Los formularios de consumo diario dicen cuántas libras salieron de
            // cada lote. Se descuentan del total ingresado para mostrar lo que
            // realmente queda en los tanques.
            var loteAProducto = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in productos.Values)
                foreach (var l in p.Lotes)
                    if (!string.IsNullOrWhiteSpace(l)) loteAProducto[l] = p.Producto;

            var consumos = await _context.FilledForms.AsNoTracking()
                .Where(f => f.TemplateID == TEMPLATE_MT07)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new { f.FormID, f.BodyData, f.CreatedAt })
                .ToListAsync();

            foreach (var f in consumos)
            {
                if (string.IsNullOrWhiteSpace(f.BodyData)) continue;
                JsonDocument doc;
                try { doc = JsonDocument.Parse(f.BodyData); } catch { continue; }

                using (doc)
                {
                    if (doc.RootElement.ValueKind != JsonValueKind.Array) continue;
                    foreach (var bloque in doc.RootElement.EnumerateArray())
                    {
                        if (bloque.ValueKind != JsonValueKind.Object) continue;
                        if (!bloque.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) continue;

                        foreach (var fila in data.EnumerateArray())
                        {
                            if (fila.ValueKind != JsonValueKind.Object) continue;
                            var lote = TextoQueContenga(fila, "LOTE INTERNO");
                            if (string.IsNullOrWhiteSpace(lote)) lote = TextoQueContenga(fila, "CODIGO");
                            if (string.IsNullOrWhiteSpace(lote)) continue;
                            var consumido = Numero(TextoQueContenga(fila, "CONSUMO"));
                            if (consumido <= 0) continue;

                            var producto = loteAProducto.TryGetValue(lote.Trim(), out var pr) ? pr : "(sin producto)";
                            var clave = Norm(producto);
                            if (!productos.TryGetValue(clave, out var p))
                            {
                                p = new ProductoStockDto { Producto = producto };
                                productos[clave] = p;
                            }

                            var grupo = p.ConsumosPorFormulario.FirstOrDefault(x => x.FormId == f.FormID);
                            if (grupo == null)
                            {
                                grupo = new FormularioStockDto
                                {
                                    FormId = f.FormID,
                                    Fecha = f.CreatedAt.Date,
                                };
                                p.ConsumosPorFormulario.Add(grupo);
                            }
                            grupo.SubtotalLbs += consumido;
                            if (!grupo.Lotes.Contains(lote.Trim())) grupo.Lotes.Add(lote.Trim());
                            p.Consumido += consumido;
                        }
                    }
                }
            }

            foreach (var p in productos.Values)
            {
                p.TotalLbs = Math.Round(p.TotalLbs, 4);
                p.Consumido = Math.Round(p.Consumido, 4);
                p.Disponible = Math.Round(p.TotalLbs - p.Consumido, 4);
                p.ConsumosPorFormulario = p.ConsumosPorFormulario
                    .OrderByDescending(x => x.Fecha)
                    .ToList();
            }

            return productos.Values
                .OrderByDescending(p => p.TotalLbs)
                .ToList();
        }

        // ── GET /api/StockTanques ────────────────────────────────────────────
        [HttpGet]
        public async Task<ActionResult> Get()
        {
            var productos = await CalcularAsync();
            var config = await LeerConfigAsync();
            return Ok(new
            {
                templateId = TEMPLATE_MT04,
                productos,
                config,
            });
        }

        // ── PUT /api/StockTanques/config ─────────────────────────────────────
        public class ConfigStockDto
        {
            /// <summary>Umbral general (lb). 0 = no configurado.</summary>
            public decimal UmbralGeneral { get; set; } = 0;
            /// <summary>Umbral por producto, con la clave normalizada (MAYÚSCULAS).</summary>
            public Dictionary<string, decimal> Umbrales { get; set; } = new();
            /// <summary>Correos a los que se avisa.</summary>
            public List<string> Emails { get; set; } = new();
        }

        [HttpPut("config")]
        public async Task<ActionResult> GuardarConfig([FromBody] ConfigStockDto dto)
        {
            if (dto == null) return BadRequest(new { message = "Falta la configuración." });
            dto.Emails = (dto.Emails ?? new List<string>())
                .Where(e => !string.IsNullOrWhiteSpace(e) && e.Contains('@'))
                .Select(e => e.Trim())
                .Distinct()
                .ToList();
            dto.Umbrales ??= new Dictionary<string, decimal>();

            var fila = await _context.ConfiguracionesReporte
                .FirstOrDefaultAsync(c => c.TemplateID == TEMPLATE_MT04 && c.Nombre == NOMBRE_CONFIG);
            if (fila == null)
            {
                fila = new ConfiguracionReporte
                {
                    TemplateID = TEMPLATE_MT04,
                    Nombre = NOMBRE_CONFIG,
                    ColumnasVisibles = "[]",
                };
                _context.ConfiguracionesReporte.Add(fila);
            }
            fila.Operaciones = JsonSerializer.Serialize(dto);
            fila.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            return Ok(dto);
        }

        // ── POST /api/StockTanques/avisar ────────────────────────────────────
        /// <summary>
        /// Compara el stock contra los umbrales y manda un correo por cada
        /// producto que esté por debajo. Si no hay correos configurados devuelve
        /// el detalle sin enviar nada.
        /// </summary>
        [HttpPost("avisar")]
        public async Task<ActionResult> Avisar()
        {
            var config = await LeerConfigAsync();
            var productos = await CalcularAsync();

            var bajos = productos.Where(p =>
            {
                var umbral = config.Umbrales.TryGetValue(Norm(p.Producto), out var u) && u > 0
                    ? u
                    : config.UmbralGeneral;
                return umbral > 0 && p.TotalLbs < umbral;
            }).ToList();

            var resultados = new List<object>();
            var enviados = 0;

            foreach (var p in bajos)
            {
                var umbral = config.Umbrales.TryGetValue(Norm(p.Producto), out var u) && u > 0
                    ? u : config.UmbralGeneral;

                var asunto = $"⚠️ Stock bajo: {p.Producto} ({p.TotalLbs:0.##} lb de {umbral:0.##} lb)";
                var cuerpo = $@"
                    <h3>⚠️ Stock por debajo del umbral</h3>
                    <p><strong>Producto:</strong> {p.Producto}</p>
                    <p><strong>Disponible:</strong> {p.TotalLbs:0.##} lb</p>
                    <p><strong>Umbral (inventario de seguridad):</strong> {umbral:0.##} lb</p>
                    <p><strong>Botellas:</strong> {p.BotellasCount} &nbsp; <strong>Lotes:</strong> {p.LotesCount}</p>
                    <hr/>
                    <table border='1' cellpadding='6' cellspacing='0'>
                      <tr><th>Formulario</th><th>Fecha</th><th>Libras</th><th>Botellas</th></tr>
                      {string.Join("", p.DetallePorFormulario.Select(d =>
                          $"<tr><td>#{d.FormId}</td><td>{d.Fecha:dd/MM/yyyy}</td><td>{d.SubtotalLbs:0.##}</td><td>{d.Botellas.Count}</td></tr>"))}
                    </table>";

                var destinos = config.Emails.Count > 0 ? config.Emails : new List<string>();
                if (destinos.Count == 0)
                {
                    resultados.Add(new { producto = p.Producto, enviado = false, motivo = "No hay correos configurados." });
                    continue;
                }

                foreach (var correo in destinos)
                {
                    var ok = await _email.SendAlertEmailAsync(correo, asunto, cuerpo);
                    if (ok) enviados++;
                    resultados.Add(new { producto = p.Producto, correo, enviado = ok });
                }
            }

            return Ok(new
            {
                umbralGeneral = config.UmbralGeneral,
                emails = config.Emails,
                productosBajos = bajos.Count,
                enviados,
                resultados,
            });
        }
    }

    // ── DTOs de respuesta ───────────────────────────────────────────────────
    public class ProductoStockDto
    {
        public string Producto { get; set; } = "";
        /// <summary>Unidad del total: "lb" (PESO) o "PSI" (PRESIÓN).</summary>
        public string Unidad { get; set; } = "lb";
        public decimal TotalLbs { get; set; }
        public int Filas { get; set; }
        public int BotellasCount { get; set; }
        public int LotesCount { get; set; }
        public List<string> Botellas { get; set; } = new();
        public List<string> Lotes { get; set; } = new();
        public List<IngresoStockDto> Ingresos { get; set; } = new();
        public List<FormularioStockDto> DetallePorFormulario { get; set; } = new();
        /// <summary>Consumos (MT-07) de este producto.</summary>
        public List<FormularioStockDto> ConsumosPorFormulario { get; set; } = new();
        /// <summary>Total consumido por los formularios de consumo.</summary>
        public decimal Consumido { get; set; }
        /// <summary>Total ingresado − consumido.</summary>
        public decimal Disponible { get; set; }
    }

    public class IngresoStockDto
    {
        public int FormId { get; set; }
        public DateTime Fecha { get; set; }
        public string Botella { get; set; } = "";
        public string Lote { get; set; } = "";
        public string LoteProveedor { get; set; } = "";
        public decimal Peso { get; set; }
        /// <summary>Lo que queda hoy en el inventario de ese lote (null = no existe).</summary>
        public decimal? SaldoActual { get; set; }
    }

    public class FormularioStockDto
    {
        public int FormId { get; set; }
        public DateTime Fecha { get; set; }
        public decimal SubtotalLbs { get; set; }
        public List<string> Botellas { get; set; } = new();
        public List<string> Lotes { get; set; } = new();
    }
}
