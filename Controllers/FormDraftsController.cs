using Microsoft.AspNetCore.Mvc;
using FormBuilder.API.Services;
using Microsoft.EntityFrameworkCore;
using FormBuilder.API.Data;
using FormBuilder.API.Models;

namespace FormBuilder.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FormDraftsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public FormDraftsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ── BORRADORES CON SUS DATOS, PARA LOS INDICADORES EN VIVO ──────────
        /// <summary>
        /// Los borradores activos CON su encabezado y su cuerpo, con la misma
        /// forma que un formulario guardado.
        ///
        /// Para qué: mientras el operador no cierra el registro, lo que ya
        /// cargó no existe para nadie — el plan y los indicadores lo ven recién
        /// cuando guarda, que puede ser al final del turno. Con esto se pueden
        /// alimentar en vivo, avisando que son provisionales.
        ///
        /// No hay doble conteo: el borrador se borra cuando el formulario se
        /// guarda de verdad (FillForm lo elimina después del POST), así que un
        /// registro está o en borradores o en formularios, nunca en los dos.
        ///
        /// GET api/FormDrafts/con-datos?templateId=101&amp;dias=15
        /// </summary>
        [HttpGet("con-datos")]
        public async Task<ActionResult<IEnumerable<object>>> GetDraftsConDatos(
            [FromQuery] int? templateId = null,
            [FromQuery] int dias = 30)
        {
            var desde = DateTime.Now.AddDays(-Math.Abs(dias));

            var query = _context.FormDrafts
                .AsNoTracking()
                .Where(d => d.IsActive && d.ExpiresAt > DateTime.Now && d.UpdatedAt >= desde);

            if (templateId.HasValue) query = query.Where(d => d.TemplateID == templateId.Value);

            var drafts = await query
                .OrderByDescending(d => d.UpdatedAt)
                .Select(d => new
                {
                    // formID en NEGATIVO: así el borrador viaja con la misma
                    // forma que un formulario (el front no necesita casos
                    // especiales) y su id no se pisa con el de uno real.
                    formID = -d.DraftID,
                    draftID = d.DraftID,
                    esBorrador = true,
                    d.TemplateID,
                    d.TemplateName,
                    templateCodigo = d.TemplateCodigo,
                    d.HeaderData,
                    d.BodyData,
                    filledBy = d.UserName,
                    filledByEmail = d.UserEmail,
                    d.Progress,
                    d.CreatedAt,
                    d.UpdatedAt,
                })
                .ToListAsync();

            return Ok(drafts);
        }

        // ── BORRADORES PENDIENTES, PARA EL AVISO DE COSTOS ──────────────────
        /// <summary>
        /// Los borradores que todavía NO se convirtieron en formulario, en la
        /// forma mínima que necesita el aviso de Inicio: qué formulario es,
        /// quién lo está llenando y su encabezado (de ahí sale la fecha que
        /// escribió el operario, no la de guardado).
        ///
        /// Por defecto solo los PD, que son los que le importan a Costos.
        /// El front puede pedir todos con soloPD=false.
        ///
        /// GET api/FormDrafts/pendientes?soloPD=true
        /// </summary>
        [HttpGet("pendientes")]
        public async Task<ActionResult<IEnumerable<object>>> GetDraftsPendientes(
            [FromQuery] bool soloPD = true)
        {
            var query = _context.FormDrafts
                .AsNoTracking()
                .Where(d => d.IsActive && d.ExpiresAt > DateTime.Now);

            if (soloPD)
            {
                // Los códigos vienen como FOR-PD-15 (y a veces PD-04), así que
                // alcanza con mirar el arranque: no se toca FilledForms.
                query = query.Where(d => d.TemplateCodigo != null &&
                    (d.TemplateCodigo.ToUpper().StartsWith("FOR-PD") ||
                     d.TemplateCodigo.ToUpper().StartsWith("PD")));
            }

            var drafts = await query
                .OrderBy(d => d.TemplateCodigo)
                .ThenByDescending(d => d.UpdatedAt)
                .Select(d => new
                {
                    d.DraftID,
                    d.TemplateID,
                    d.TemplateName,
                    d.TemplateCodigo,
                    d.UserName,
                    d.UserEmail,
                    d.UserRole,
                    d.HeaderData,
                    d.Progress,
                    d.CreatedAt,
                    d.UpdatedAt,
                    DaysLeft = (d.ExpiresAt - DateTime.Now).Days
                })
                .ToListAsync();

            return Ok(drafts);
        }

        // GET: api/FormDrafts — Todos los borradores activos (para admin)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetAllDrafts()
        {
            var drafts = await _context.FormDrafts
                .Where(d => d.IsActive && d.ExpiresAt > DateTime.Now)
                .OrderByDescending(d => d.UpdatedAt)
                .Select(d => new
                {
                    d.DraftID,
                    d.TemplateID,
                    d.TemplateName,
                    d.TemplateCodigo,
                    d.UserName,
                    d.UserEmail,
                    d.UserRole,
                    d.Progress,
                    d.Nota,
                    d.CreatedAt,
                    d.UpdatedAt,
                    d.ExpiresAt
                })
                .ToListAsync();

            return Ok(drafts);
        }

        // GET: api/FormDrafts/my/{userName} — Borradores del usuario actual
        [HttpGet("my/{userName}")]
        public async Task<ActionResult<IEnumerable<object>>> GetMyDrafts(string userName)
        {
            userName = DocsPermissions.Actor(HttpContext)?.Usuario ?? userName;
            var drafts = await _context.FormDrafts
                .Where(d => d.IsActive && d.ExpiresAt > DateTime.Now &&
                       d.UserName != null && d.UserName.ToLower() == userName.ToLower())
                .OrderByDescending(d => d.UpdatedAt)
                .Select(d => new
                {
                    d.DraftID,
                    d.TemplateID,
                    d.TemplateName,
                    d.TemplateCodigo,
                    d.UserName,
                    d.Progress,
                    d.Nota,
                    d.CreatedAt,
                    d.UpdatedAt,
                    d.ExpiresAt,
                    DaysLeft = (d.ExpiresAt - DateTime.Now).Days
                })
                .ToListAsync();

            return Ok(drafts);
        }

        // GET: api/FormDrafts/{id} — Obtener borrador completo (con datos)
        [HttpGet("{id}")]
        public async Task<ActionResult<FormDraft>> GetDraft(int id)
        {
            var draft = await _context.FormDrafts.FindAsync(id);

            if (draft == null || !draft.IsActive)
            {
                return NotFound(new { message = "Borrador no encontrado" });
            }

            if (!PuedeUsarBorrador(draft)) return StatusCode(403);

            if (draft.ExpiresAt <= DateTime.Now)
            {
                draft.IsActive = false;
                await _context.SaveChangesAsync();
                return NotFound(new { message = "Este borrador ha expirado" });
            }

            return Ok(draft);
        }

        // POST: api/FormDrafts — Crear nuevo borrador
        [HttpPost]
        public async Task<ActionResult<FormDraft>> CreateDraft([FromBody] FormDraft draft)
        {
            draft.UserName = DocsPermissions.Actor(HttpContext)?.Usuario ?? draft.UserName;
            draft.CreatedAt = DateTime.Now;
            draft.UpdatedAt = DateTime.Now;
            draft.ExpiresAt = DateTime.Now.AddDays(7);
            draft.IsActive = true;

            _context.FormDrafts.Add(draft);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetDraft), new { id = draft.DraftID }, draft);
        }

        // PUT: api/FormDrafts/{id} — Actualizar borrador existente
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDraft(int id, [FromBody] FormDraft updatedDraft)
        {
            var draft = await _context.FormDrafts.FindAsync(id);
            if (draft == null || !draft.IsActive)
            {
                return NotFound(new { message = "Borrador no encontrado" });
            }

            if (!PuedeUsarBorrador(draft)) return StatusCode(403);

            // Actualizar campos
            draft.HeaderData = updatedDraft.HeaderData;
            draft.BodyData = updatedDraft.BodyData;
            draft.FirmasData = updatedDraft.FirmasData;
            draft.Progress = updatedDraft.Progress;
            draft.Nota = updatedDraft.Nota;
            draft.UpdatedAt = DateTime.Now;
            // Renovar expiración a 7 días desde ahora
            draft.ExpiresAt = DateTime.Now.AddDays(7);

            await _context.SaveChangesAsync();

            return Ok(draft);
        }

        /// <summary>
        /// DELETE: api/FormDrafts/{id} — Eliminar borrador.
        ///
        /// Por defecto es borrado LÓGICO (IsActive = false): si alguien elimina
        /// un borrador a mano y se arrepiente, la fila sigue en la base y se
        /// puede recuperar.
        ///
        /// Con ?definitivo=true la fila se borra de verdad. Lo usa el guardado
        /// del formulario: una vez que el borrador se convirtió en formulario ya
        /// no hay nada que recuperar —el contenido quedó en FilledForms— y la
        /// fila muerta solo estorbaba: hacía crecer la tabla y contaba doble el
        /// consumo de los códigos (el mismo código aparecía como usado en el
        /// formulario Y en el borrador del que salió).
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDraft(int id, [FromQuery] bool definitivo = false)
        {
            var draft = await _context.FormDrafts.FindAsync(id);
            if (draft == null)
            {
                return NotFound();
            }

            if (!PuedeUsarBorrador(draft)) return StatusCode(403);

            if (definitivo)
            {
                _context.FormDrafts.Remove(draft);
                await _context.SaveChangesAsync();
                return Ok(new { message = "Borrador eliminado definitivamente" });
            }

            // Soft delete
            draft.IsActive = false;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Borrador eliminado" });
        }

        private bool PuedeUsarBorrador(FormDraft draft)
        {
            return !DocsPermissions.IsEnforced(HttpContext)
                || string.Equals(draft.UserName, DocsPermissions.Actor(HttpContext)?.Usuario, StringComparison.OrdinalIgnoreCase);
        }

        // POST: api/FormDrafts/cleanup — Limpiar borradores expirados (mantenimiento)
        [HttpPost("cleanup")]
        public async Task<IActionResult> CleanupExpired()
        {
            var expiredDrafts = await _context.FormDrafts
                .Where(d => d.ExpiresAt <= DateTime.Now && d.IsActive)
                .ToListAsync();

            foreach (var draft in expiredDrafts)
            {
                draft.IsActive = false;
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = $"Se desactivaron {expiredDrafts.Count} borradores expirados" });
        }

        // GET: api/FormDrafts/check/{templateId}/{userName} — Verificar si hay borrador existente para un template+usuario
        [HttpGet("check/{templateId}/{userName}")]
        public async Task<ActionResult> CheckExistingDraft(int templateId, string userName)
        {
            userName = DocsPermissions.Actor(HttpContext)?.Usuario ?? userName;
            var draft = await _context.FormDrafts
                .Where(d => d.IsActive && d.ExpiresAt > DateTime.Now &&
                       d.TemplateID == templateId &&
                       d.UserName != null && d.UserName.ToLower() == userName.ToLower())
                .OrderByDescending(d => d.UpdatedAt)
                .Select(d => new
                {
                    d.DraftID,
                    d.TemplateName,
                    d.UpdatedAt,
                    d.Progress,
                    DaysLeft = (d.ExpiresAt - DateTime.Now).Days
                })
                .FirstOrDefaultAsync();

            if (draft == null)
            {
                return Ok(new { exists = false });
            }

            return Ok(new { exists = true, draft });
        }
    }
}
