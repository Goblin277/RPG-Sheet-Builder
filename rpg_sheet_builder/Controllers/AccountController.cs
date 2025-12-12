using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TEST_rpg_sheet_maker.DTOs;
using TEST_rpg_sheet_maker.Models;
using TEST_rpg_sheet_maker.Services;

namespace TEST_rpg_sheet_maker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly JwtService _jwt;
    private readonly PasswordHasher<Users> _hasher = new();

    public AccountController(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _jwt = new JwtService(config);
    }

    // POST: /api/account/register
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
            return BadRequest("Пароль должен содержать минимум 6 символов");

        if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            return BadRequest("Email уже используется");

        var user = new Users
        {
            Username = dto.Username,
            Email = dto.Email,
            CreatedAt = DateTime.Now
        };

        user.PasswordHash = _hasher.HashPassword(user, dto.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var token = _jwt.GenerateToken(user);

        return Ok(new
        {
            token,
            email = user.Email,
            username = user.Username,
            userId = user.Id
        });
    }

    // POST: /api/account/login
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
            return Unauthorized("Неверный email или пароль");

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (result != PasswordVerificationResult.Success)
            return Unauthorized("Неверный email или пароль");

        var token = _jwt.GenerateToken(user);

        return Ok(new
        {
            token,
            email = user.Email,
            username = user.Username,
            userId = user.Id
        });
    }

    // PUT: /api/account/update-username
    [Authorize]
    [HttpPut("update-username")]
    public async Task<ActionResult> UpdateUsername(UpdateUsernameDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NewUsername))
            return BadRequest("Новое имя пользователя не может быть пустым");

        var user = await GetCurrentUserAsync();
        if (user == null)
            return Unauthorized();

        if (!string.Equals(user.Username, dto.NewUsername, StringComparison.OrdinalIgnoreCase))
        {
            var usernameExists = await _context.Users
                .AnyAsync(u => u.Username == dto.NewUsername && u.Id != user.Id);

            if (usernameExists)
                return BadRequest("Имя пользователя уже занято");

            user.Username = dto.NewUsername;
            await _context.SaveChangesAsync();
        }

        var refreshedToken = _jwt.GenerateToken(user);

        return Ok(new
        {
            token = refreshedToken,
            email = user.Email,
            username = user.Username,
            userId = user.Id
        });
    }

    // PUT: /api/account/change-password
    [Authorize]
    [HttpPut("change-password")]
    public async Task<ActionResult> ChangePassword(ChangePasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.CurrentPassword) || string.IsNullOrWhiteSpace(dto.NewPassword))
            return BadRequest("Пароль не может быть пустым");

        if (dto.NewPassword.Length < 6)
            return BadRequest("Пароль должен содержать минимум 6 символов");

        var user = await GetCurrentUserAsync();
        if (user == null)
            return Unauthorized();

        var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, dto.CurrentPassword);
        if (check != PasswordVerificationResult.Success)
            return BadRequest("Текущий пароль указан неверно");

        user.PasswordHash = _hasher.HashPassword(user, dto.NewPassword);
        await _context.SaveChangesAsync();

        var refreshedToken = _jwt.GenerateToken(user);

        return Ok(new
        {
            token = refreshedToken,
            email = user.Email,
            username = user.Username,
            userId = user.Id
        });
    }

    private async Task<Users?> GetCurrentUserAsync()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userIdValue))
            return null;

        if (!int.TryParse(userIdValue, out var userId))
            return null;

        return await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
    }
}
