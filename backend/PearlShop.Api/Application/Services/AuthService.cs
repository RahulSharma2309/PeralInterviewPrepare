using PearlShop.Api.Application.DTOs;
using PearlShop.Api.Application.Interfaces;
using PearlShop.Api.Domain.Entities;
using PearlShop.Api.Domain.Interfaces;

namespace PearlShop.Api.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;

    public AuthService(IUnitOfWork unitOfWork, ITokenService tokenService)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
    {
        var existing = await _unitOfWork.Users.GetByEmailAsync(dto.Email, ct);
        if (existing is not null)
            throw new InvalidOperationException("Email already registered");

        var user = new User
        {
            Email = dto.Email.ToLowerInvariant(),
            FullName = dto.FullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = "Customer"
        };

        await _unitOfWork.Users.AddAsync(user, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var token = _tokenService.GenerateToken(user.Id, user.Email, user.Role);
        return new AuthResponseDto(token, user.Email, user.FullName, user.Role);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(dto.Email.ToLowerInvariant(), ct)
            ?? throw new UnauthorizedAccessException("Invalid credentials");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials");

        var token = _tokenService.GenerateToken(user.Id, user.Email, user.Role);
        return new AuthResponseDto(token, user.Email, user.FullName, user.Role);
    }
}
