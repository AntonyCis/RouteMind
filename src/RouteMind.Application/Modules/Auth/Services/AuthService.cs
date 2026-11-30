using System.Text.RegularExpressions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Auth.DTOs;
using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Tenancy;

namespace RouteMind.Application.Modules.Auth.Services;

public class AuthService : IAuthService
{
    private readonly IApplicationDbContext _context;
    private readonly IValidator<RegisterTenantRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtGenerator;

    public AuthService(
        IApplicationDbContext context,
        IValidator<RegisterTenantRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtGenerator)
    {
        _context = context;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _passwordHasher = passwordHasher;
        _jwtGenerator = jwtGenerator;
    }

    public async Task<Result<AuthResponse>> RegisterTenantAsync(RegisterTenantRequest request, CancellationToken ct = default)
    {
        var validation = await _registerValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<AuthResponse>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var normalizedTaxId = request.TaxId.Trim().ToUpperInvariant();
        var normalizedEmail = request.ContactEmail.Trim().ToLowerInvariant();

        // 1. Verificar unicidad de RUC
        var taxIdExists = await _context.Tenants.AnyAsync(t => t.TaxId == normalizedTaxId, ct);
        if (taxIdExists)
        {
            return Result<AuthResponse>.Failure($"Ya existe una empresa registrada con el RUC / Identificación Fiscal '{normalizedTaxId}'.");
        }

        // 2. Verificar unicidad de correo
        var emailExists = await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == normalizedEmail, ct);
        if (emailExists)
        {
            return Result<AuthResponse>.Failure($"El correo electrónico '{normalizedEmail}' ya está registrado en el sistema.");
        }

        // 3. Generar slug único para subdominio / URL
        var baseSlug = GenerateSlug(request.CompanyName);
        var slug = baseSlug;
        int counter = 1;
        while (await _context.Tenants.AnyAsync(t => t.Slug == slug, ct))
        {
            slug = $"{baseSlug}-{counter++}";
        }

        // 4. Crear Tenant
        var tenant = new Tenant(request.CompanyName, slug, normalizedTaxId, normalizedEmail);
        _context.Tenants.Add(tenant);

        // 5. Crear Usuario Administrador de la empresa
        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var adminUser = new TenantUser(tenant.Id, normalizedEmail, passwordHash, request.AdminFullName, UserRole.Admin);
        _context.Users.Add(adminUser);

        await _context.SaveChangesAsync(ct);

        // 6. Generar JWT Token
        var token = _jwtGenerator.GenerateToken(tenant, adminUser, out var expiresAtUtc);

        return Result<AuthResponse>.Success(new AuthResponse(
            AccessToken: token,
            ExpiresAtUtc: expiresAtUtc,
            TenantId: tenant.Id,
            TenantName: tenant.Name,
            TenantSlug: tenant.Slug,
            UserId: adminUser.Id,
            UserEmail: adminUser.Email,
            FullName: adminUser.FullName,
            Role: adminUser.Role.ToString()
        ));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var validation = await _loginValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<AuthResponse>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // Buscar usuario sin filtro de tenant inicial
        var user = await _context.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user == null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Result<AuthResponse>.Failure("Credenciales incorrectas. Verifique su correo y contraseña.");
        }

        if (!user.IsActive)
        {
            return Result<AuthResponse>.Failure("Su cuenta de usuario se encuentra inactiva. Contacte al administrador.");
        }

        var tenant = await _context.Tenants.FirstOrDefaultAsync(t => t.Id == user.TenantId, ct);
        if (tenant == null || !tenant.IsActive)
        {
            return Result<AuthResponse>.Failure("La empresa asociada a su cuenta se encuentra inactiva.");
        }

        var token = _jwtGenerator.GenerateToken(tenant, user, out var expiresAtUtc);

        return Result<AuthResponse>.Success(new AuthResponse(
            AccessToken: token,
            ExpiresAtUtc: expiresAtUtc,
            TenantId: tenant.Id,
            TenantName: tenant.Name,
            TenantSlug: tenant.Slug,
            UserId: user.Id,
            UserEmail: user.Email,
            FullName: user.FullName,
            Role: user.Role.ToString()
        ));
    }

    private static string GenerateSlug(string name)
    {
        var slug = name.ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? "empresa" : slug;
    }
}
