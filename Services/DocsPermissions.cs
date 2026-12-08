using System.Data;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;

namespace FormBuilder.API.Services;

internal sealed record DocsActor(string Usuario, string Nombre, string? Correo);

internal sealed class DocsPermissions(IConfiguration configuration, ILogger<DocsPermissions> logger)
{
    internal const string ModeHeader = "X-Docs-Mode";
    internal const string SessionFailure = "docs_session_required";
    internal const string Denied = "docs_permission_denied";
    internal const string Unavailable = "docs_permissions_unavailable";
    private const string Scheme = "Docs";
    private static readonly object AuthorizedRequest = new();

    private string Mode => configuration["DocsPermissions:Mode"]?.ToLowerInvariant() switch
    {
        "observe" => "Observe",
        "enforce" => "Enforce",
        _ => "Legacy"
    };

    public static void AddAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        var issuer = configuration["DocsPermissions:Jwt:Issuer"];
        var audience = configuration["DocsPermissions:Jwt:Audience"];
        var key = configuration["DocsPermissions:Jwt:Key"];

        services.AddAuthentication().AddJwtBearer(Scheme, options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role,
                ValidateIssuerSigningKey = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                IssuerSigningKey = string.IsNullOrEmpty(key)
                    ? null
                    : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        });
    }

    internal static bool IsEnforced(HttpContext context) => context.Items.ContainsKey(AuthorizedRequest);

    internal static bool Allows(HttpContext context, string permission) =>
        !context.Items.TryGetValue(AuthorizedRequest, out var value)
        || value is Snapshot { Permissions: not null } snapshot && snapshot.Permissions.Contains(permission);

    internal static DocsActor? Actor(HttpContext context) =>
        context.Items.TryGetValue(AuthorizedRequest, out var value) && value is Snapshot snapshot
            ? snapshot.Actor
            : null;

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var mode = Mode;
        var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();

        if (mode == "Legacy" || action == null || !DocsEndpointPermissions.AppliesTo(action))
        {
            await next(context);
            return;
        }

        var snapshot = await ResolveAsync(context);
        var status = snapshot.Status;

        if (status == StatusCodes.Status200OK &&
            !DocsEndpointPermissions.IsAllowed(context.Request.Method, action, snapshot.Permissions!))
        {
            status = StatusCodes.Status403Forbidden;
        }

        if (mode == "Observe")
        {
            if (status != StatusCodes.Status200OK)
            {
                logger.LogWarning("Docs observaría un bloqueo {Status} en {Method} {Route}",
                    status, context.Request.Method, action.AttributeRouteInfo?.Template);
            }

            await next(context);
            return;
        }

        context.Response.Headers[ModeHeader] = mode;

        if (status != StatusCodes.Status200OK)
        {
            await Error(status).ExecuteAsync(context);
            return;
        }

        context.User = snapshot.User!;
        context.Items[AuthorizedRequest] = snapshot;
        await next(context);
    }

    public async Task<IResult> MineAsync(HttpContext context)
    {
        var mode = Mode;
        context.Response.Headers[ModeHeader] = mode;
        context.Response.Headers.CacheControl = "no-store";

        if (mode == "Legacy")
            return Results.Ok(new { modo = mode, permisos = Array.Empty<string>() });

        var snapshot = await ResolveAsync(context);
        return snapshot.Status == StatusCodes.Status200OK
            ? Results.Ok(new { modo = mode, permisos = snapshot.Permissions!.OrderBy(code => code).ToArray() })
            : Error(snapshot.Status);
    }

    private async Task<Snapshot> ResolveAsync(HttpContext context)
    {
        var connectionString = configuration.GetConnectionString("DocsPermissions");
        if (string.IsNullOrWhiteSpace(connectionString) ||
            string.IsNullOrWhiteSpace(configuration["DocsPermissions:Jwt:Issuer"]) ||
            string.IsNullOrWhiteSpace(configuration["DocsPermissions:Jwt:Audience"]) ||
            Encoding.UTF8.GetByteCount(configuration["DocsPermissions:Jwt:Key"] ?? "") < 32)
        {
            logger.LogWarning("Falta configurar la conexión o la validación JWT de permisos Docs.");
            return new(StatusCodes.Status503ServiceUnavailable);
        }

        var auth = await context.AuthenticateAsync(Scheme);
        var id = auth.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!auth.Succeeded || string.IsNullOrWhiteSpace(id) || id.Length > 128)
            return new(StatusCodes.Status401Unauthorized);

        try
        {
            var cancellation = context.RequestAborted;
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellation);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 5;
            command.CommandText = """
                SELECT usuario, COALESCE(NULLIF(nombre, ''), usuario), correo
                FROM dbo.v_docs_usuario_perfil WHERE usuario_id = @id;

                SELECT codigo, permitido
                FROM dbo.v_docs_permiso_efectivo
                WHERE usuario_id = @id;
                """;
            command.Parameters.Add("@id", SqlDbType.NVarChar, 128).Value = id;
            await using var reader = await command.ExecuteReaderAsync(cancellation);
            if (!await reader.ReadAsync(cancellation))
                return new(StatusCodes.Status403Forbidden);

            var actor = new DocsActor(reader.GetString(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2));
            await reader.NextResultAsync(cancellation);
            var permissions = new HashSet<string>(StringComparer.Ordinal);
            var configured = false;
            while (await reader.ReadAsync(cancellation))
            {
                configured = true;
                if (reader.GetBoolean(1))
                    permissions.Add(reader.GetString(0));
            }

            return configured
                ? new(StatusCodes.Status200OK, auth.Principal, permissions, actor)
                : new(StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception exception) when (exception is SqlException or InvalidOperationException or ArgumentException)
        {
            logger.LogError(exception, "No se pudieron leer los permisos de Docs.");
            return new(StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static IResult Error(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => Results.Problem(statusCode: status,
            title: "La sesión de Docs requiere autenticación.", extensions: new Dictionary<string, object?> { ["code"] = SessionFailure }),
        StatusCodes.Status403Forbidden => Results.Problem(statusCode: status,
            title: "La cuenta no tiene permiso para esta operación.", extensions: new Dictionary<string, object?> { ["code"] = Denied }),
        _ => Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Los permisos de Docs no están disponibles. Intente de nuevo.",
            extensions: new Dictionary<string, object?> { ["code"] = Unavailable })
    };

    private sealed record Snapshot(int Status, ClaimsPrincipal? User = null, HashSet<string>? Permissions = null, DocsActor? Actor = null);
}
