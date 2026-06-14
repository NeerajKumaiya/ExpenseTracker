using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ExpenseTracker.API.Data;
using ExpenseTracker.API.DTOs;
using ExpenseTracker.API.Models;
using Microsoft.AspNetCore.Authorization;

namespace ExpenseTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // POST: api/auth/login
    [HttpPost("login")]
    public IActionResult Login(LoginDto dto)
    {
        var user = _db.Users.SingleOrDefault(u => u.Email == dto.Email);

       if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password" });

        var token = GenerateToken(user);
        return Ok(new { token, role = user.Role, email = user.Email });
    }

    // POST: api/auth/create-user  ← Admin only
    [HttpPost("create-user")]
    [Authorize(Roles = "admin")]
    public IActionResult CreateUser(CreateUserDto dto)
    {
        if (_db.Users.Any(u => u.Email == dto.Email))
            return BadRequest(new { message = "User already exists" });

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = dto.Role
        };

        _db.Users.Add(user);
        _db.SaveChanges();

        return Ok(new { message = "User created", email = user.Email, role = user.Role });
    }

    // GET: api/auth/users  ← Admin only
    [HttpGet("users")]
    [Authorize(Roles = "admin")]
    public IActionResult GetUsers()
    {
        var users = _db.Users
            .Select(u => new { u.Id, u.Email, u.Role, u.CreatedAt })
            .ToList();
        return Ok(users);
    }

    // DELETE: api/auth/users/3  ← Admin only
    [HttpDelete("users/{id}")]
    [Authorize(Roles = "admin")]
    public IActionResult DeleteUser(int id)
    {
        var user = _db.Users.Find(id);
        if (user == null) return NotFound();

        _db.Users.Remove(user);
        _db.SaveChanges();
        return Ok(new { message = "User deleted" });
    }

    private string GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Issuer"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(30),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}