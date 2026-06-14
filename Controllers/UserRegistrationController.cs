using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer.Query.Internal;
using Microsoft.Extensions.Configuration;
using RegisterApicallWithAngular.Data;
using RegisterApicallWithAngular.Model;
using Microsoft.AspNetCore.Http;



// 🔥 NEW
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace RegisterApicallWithAngular.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserRegistrationController : ControllerBase
    {
        private readonly StudentDbContext _Context;
        private readonly IConfiguration _configuration;

        // 🔥 UPDATED CONSTRUCTOR
        public UserRegistrationController(StudentDbContext Context, IConfiguration configuration)
        {
            _Context = Context;
            _configuration = configuration;
        }

        // 🔐 LOGIN API
        [HttpPost("login")]
      
        public async Task<IActionResult> Login([FromBody] Users model)
        {
            var user = await _Context.Students
                .FirstOrDefaultAsync(x => x.Email == model.Email);

            if (user == null)
                return Unauthorized("User not found");

            bool isValid = false;

            if (user.password.StartsWith("$2a")) // hashed
            {
                isValid = BCrypt.Net.BCrypt.Verify(model.Password, user.password);
            }
            else
            {
                isValid = user.password == model.Password;
            }

            if (!isValid)
                return Unauthorized("Invalid Password");

            var token = GenerateToken(user);

            Response.Cookies.Append("jwt", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = true, // ⚠️ HTTPS required
                SameSite = SameSiteMode.None,
                Expires = DateTime.UtcNow.AddHours(1)
            });

            return Ok(new { message = "Login successful" });
        }
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("jwt");
            return Ok(new { message = "Logged out" });
        }
        // 🔐 TOKEN GENERATION
        private string GenerateToken(Student user)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("UserId", user.Id.ToString())
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(1),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // 🔐 PROTECTED API
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetAlldata()
        {
            var data = await _Context.Students.ToListAsync();
            return Ok(data);
        }

        [Authorize]
        [HttpGet("{id}")]
        public async Task<ActionResult> GetById(int id)
        {
            var data = await _Context.Students.FindAsync(id);
            if (data == null)
                return NotFound();

            return Ok(data);
        }

        // 🔥 REGISTER (PASSWORD HASH)
        [HttpPost]
        public async Task<IActionResult> Addusers(Student usersdto)
        {
            // 🔐 HASH PASSWORD
            usersdto.password = BCrypt.Net.BCrypt.HashPassword(usersdto.password);

            _Context.Students.Add(usersdto);
            await _Context.SaveChangesAsync();

            return Ok(usersdto);
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var student = await _Context.Students.FirstOrDefaultAsync(x => x.Id == id);
            if (student == null)
            {
                return NotFound();
            }

            _Context.Students.Remove(student);
            await _Context.SaveChangesAsync();

            return Ok(new { message = "Deleted Successfully" });
        }

        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> Edit(int id, Student model)
        {
            var student = await _Context.Students.FindAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            student.Name = model.Name;
            student.Email = model.Email;

            // 🔐 HASH PASSWORD AGAIN IF UPDATED
            student.password = BCrypt.Net.BCrypt.HashPassword(model.password);

            student.Phone = model.Phone;
            student.Age = model.Age;
            student.Gender = model.Gender;
            student.Course = model.Course;

            await _Context.SaveChangesAsync();

            return Ok(new { message = "Update Successfully" });
        }
    }
}