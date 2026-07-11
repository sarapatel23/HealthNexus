using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using HealthNexus.Models;
using HealthNexus.Repositories;
using BCrypt.Net;

namespace HealthNexus.Services
{
    public interface IAuthService
    {
        Task<(bool Success, string Message, User User)> RegisterAsync(string fullName, string email, string password, int roleId);
        Task<(bool Success, string Message, string Token, User User)> LoginAsync(string email, string password);
        string HashPassword(string password);
        bool VerifyPassword(string password, string hash);
        string GenerateJwtToken(User user);
    }

    public class AuthService : IAuthService
    {
        private readonly IRepository<User> _userRepository;
        private readonly IConfiguration _configuration;

        public AuthService(IRepository<User> userRepository, IConfiguration configuration)
        {
            _userRepository = userRepository;
            _configuration = configuration;
        }

        public async Task<(bool Success, string Message, User User)> RegisterAsync(string fullName, string email, string password, int roleId)
        {
            try
            {
                var users = await _userRepository.GetAllAsync();
                if (users.Any(u => u.Email == email))
                {
                    return (false, "Email already registered", null);
                }

                if (password.Length < 6)
                {
                    return (false, "Password must be at least 6 characters", null);
                }

                var user = new User
                {
                    FullName = fullName,
                    Email = email,
                    PasswordHash = HashPassword(password),
                    RoleId = roleId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userRepository.AddAsync(user);
                return (true, "Registration successful", result);
            }
            catch (Exception ex)
            {
                return (false, $"Registration failed: {ex.Message}", null);
            }
        }

        public async Task<(bool Success, string Message, string Token, User User)> LoginAsync(string email, string password)
        {
            try
            {
                var users = await _userRepository.GetAllAsync();
                var user = users.FirstOrDefault(u => u.Email == email);

                if (user == null || !VerifyPassword(password, user.PasswordHash))
                {
                    return (false, "Invalid email or password", null, null);
                }

                if (!user.IsActive)
                {
                    return (false, "User account is inactive", null, null);
                }

                user.LastLoginAt = DateTime.UtcNow;
                await _userRepository.UpdateAsync(user);

                var token = GenerateJwtToken(user);
                return (true, "Login successful", token, user);
            }
            catch (Exception ex)
            {
                return (false, $"Login failed: {ex.Message}", null, null);
            }
        }

        public string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        public bool VerifyPassword(string password, string hash)
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }

        public string GenerateJwtToken(User user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role?.Name ?? "User")
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(int.Parse(jwtSettings["ExpirationInHours"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
