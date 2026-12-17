using System.Security.Claims;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Auth;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;
using ComandasApp.Security;

namespace ComandasApp.Endpoints
{
    public static class AuthEndpoints
    {
        public static RouteGroupBuilder MapAuthEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/auth")
                .WithTags("Auth");

            // Lista pública de personal activo para selector de perfil en pantalla de PIN
            group.MapGet("/staff", async (IStaffUserRepository repo, CancellationToken ct) =>
            {
                var staff = await repo.GetAllAsync(onlyActive: true, ct);
                return Results.Ok(staff.Select(ToDto).ToList());
            });

            // Lista completa (solo Admin)
            group.MapGet("/staff/all", async (HttpContext ctx, IStaffUserRepository repo, CancellationToken ct) =>
            {
                if (!IsAdmin(ctx))
                    return Results.Forbid();

                var staff = await repo.GetAllAsync(onlyActive: false, ct);
                return Results.Ok(staff.Select(ToDto).ToList());
            });

            // Login rápido por PIN (opcionalmente acotado a un StaffId)
            group.MapPost("/login-pin", async (
                LoginPinRequestDto request,
                IStaffUserRepository repo,
                StaffTokenService tokenService,
                CancellationToken ct) =>
            {
                if (string.IsNullOrWhiteSpace(request.Pin))
                    return Results.BadRequest(new { error = "Ingresa tu PIN de acceso." });

                StaffUser? matchedUser = null;

                if (request.StaffId.HasValue)
                {
                    var candidate = await repo.GetByIdAsync(request.StaffId.Value, ct);
                    if (candidate != null && candidate.IsActive && candidate.VerifyPin(request.Pin))
                    {
                        matchedUser = candidate;
                    }
                }
                else
                {
                    var activeStaff = await repo.GetAllAsync(onlyActive: true, ct);
                    matchedUser = activeStaff.FirstOrDefault(u => u.VerifyPin(request.Pin));
                }

                if (matchedUser is null)
                    return Results.Unauthorized();

                var (token, expiresAt) = tokenService.GenerateToken(matchedUser);

                return Results.Ok(new LoginResponseDto
                {
                    Token = token,
                    ExpiresAt = expiresAt,
                    User = ToDto(matchedUser)
                });
            });

            // Validar sesión actual
            group.MapGet("/me", async (HttpContext ctx, IStaffUserRepository repo, CancellationToken ct) =>
            {
                var sub = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(sub, out var userId))
                    return Results.Unauthorized();

                var user = await repo.GetByIdAsync(userId, ct);
                if (user is null || !user.IsActive)
                    return Results.Unauthorized();

                return Results.Ok(ToDto(user));
            });

            // Crear integrante de personal (solo Admin)
            group.MapPost("/staff", async (
                HttpContext ctx,
                CreateStaffRequestDto request,
                IStaffUserRepository repo,
                CancellationToken ct) =>
            {
                if (!IsAdmin(ctx))
                    return Results.Forbid();

                if (!Enum.TryParse<StaffRole>(request.Role, ignoreCase: true, out var parsedRole))
                    return Results.BadRequest(new { error = "Rol no válido. Usa Admin, Waiter, Kitchen o Cashier." });

                try
                {
                    var created = StaffUser.Create(request.Name, parsedRole, request.Pin);
                    await repo.AddAsync(created, ct);
                    await repo.SaveChangesAsync(ct);

                    return Results.Ok(ToDto(created));
                }
                catch (DomainException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            // Activar / desactivar integrante (solo Admin)
            group.MapPatch("/staff/{id:guid}/toggle", async (
                HttpContext ctx,
                Guid id,
                IStaffUserRepository repo,
                CancellationToken ct) =>
            {
                if (!IsAdmin(ctx))
                    return Results.Forbid();

                var currentId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(currentId, out var adminId) && adminId == id)
                    return Results.BadRequest(new { error = "No puedes desactivar tu propio usuario en turno." });

                var user = await repo.GetByIdAsync(id, ct);
                if (user is null)
                    return Results.NotFound(new { error = "Integrante no encontrado." });

                user.ToggleActive();
                await repo.UpdateAsync(user, ct);
                await repo.SaveChangesAsync(ct);

                return Results.Ok(ToDto(user));
            });

            return group;
        }

        private static bool IsAdmin(HttpContext ctx) =>
            ctx.User.Identity?.IsAuthenticated == true &&
            string.Equals(ctx.User.FindFirstValue(ClaimTypes.Role), StaffRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);

        public static StaffUserDto ToDto(StaffUser user) => new()
        {
            Id = user.Id,
            Name = user.Name,
            Role = user.Role.ToString(),
            RoleLabel = GetRoleLabel(user.Role),
            IsActive = user.IsActive
        };

        public static string GetRoleLabel(StaffRole role) => role switch
        {
            StaffRole.Admin => "Jefe de Sala",
            StaffRole.Waiter => "Mesero",
            StaffRole.Kitchen => "Cocina",
            StaffRole.Cashier => "Caja",
            _ => role.ToString()
        };
    }
}
