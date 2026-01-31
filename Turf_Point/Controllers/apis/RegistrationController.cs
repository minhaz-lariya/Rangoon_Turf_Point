using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Turf_Point.ApplicationContext;
using Turf_Point.Models;

namespace Turf_Point.Controllers.apis
{
    [Route("api/Registration")]
    [ApiController]
    public class RegistrationController : ControllerBase
    {
        private readonly ApplicationDBContext _dbContext;
        
        public RegistrationController(ApplicationDBContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var users = await _dbContext.registrations.ToListAsync();
                return Ok(new { Status = "OK", Data = users });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Status = "Error", Message = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var user = await _dbContext.registrations.FindAsync(id);
                if (user == null)
                    return NotFound(new { Status = "Error", Message = "User not found" });

                return Ok(new { Status = "OK", Data = user });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Status = "Error", Message = ex.Message });
            }
        }

        [HttpPost("Save")]
        public async Task<IActionResult> Create([FromBody] Registration registration)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(new { Status = "Error", Result = "Invalid data", Errors = ModelState });

                var errors = new List<string>();

                // Check unique ContactNo
                if (await _dbContext.registrations.AnyAsync(r => r.ContactNo == registration.ContactNo))
                    errors.Add("Contact number already exists");

                // Check unique UserName (Email)
                if (await _dbContext.registrations.AnyAsync(r => r.UserName == registration.UserName))
                    errors.Add("Email already exists");

                if (errors.Count > 0)
                    return BadRequest(new { Status = "Error", Result = errors });

                registration.Created_At = DateTime.Now;
                _dbContext.registrations.Add(registration);
                await _dbContext.SaveChangesAsync();

                return Ok(new { Status = "OK", Result = "User registered successfully"});
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Status = "Error", Result = ex.Message });
            }
        }

        // ✅ Update
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Registration updatedUser)
        {
            try
            {
                if (id != updatedUser.Id)
                    return BadRequest(new { Status = "Error", Message = "Id mismatch" });

                if (!ModelState.IsValid)
                    return BadRequest(new { Status = "Error", Message = "Invalid data", Errors = ModelState });

                var existingUser = await _dbContext.registrations.FindAsync(id);
                if (existingUser == null)
                    return NotFound(new { Status = "Error", Message = "User not found" });

                // Check unique ContactNo (excluding current user)
                if (await _dbContext.registrations.AnyAsync(r => r.ContactNo == updatedUser.ContactNo && r.Id != id))
                    return BadRequest(new { Status = "Error", Message = "Contact number already exists" });

                // Check unique Email (excluding current user)
                if (await _dbContext.registrations.AnyAsync(r => r.UserName == updatedUser.UserName && r.Id != id))
                    return BadRequest(new { Status = "Error", Message = "Email already exists" });

                existingUser.FullName = updatedUser.FullName;
                existingUser.ContactNo = updatedUser.ContactNo;
                existingUser.UserName = updatedUser.UserName;

                _dbContext.Entry(existingUser).State = EntityState.Modified;
                await _dbContext.SaveChangesAsync();

                return Ok(new { Status = "OK", Message = "User updated successfully", Data = existingUser });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Status = "Error", Message = ex.Message });
            }
        }

        // ✅ Delete
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var user = await _dbContext.registrations.FindAsync(id);
                if (user == null)
                    return NotFound(new { Status = "Error", Message = "User not found" });

                _dbContext.registrations.Remove(user);
                await _dbContext.SaveChangesAsync();

                return Ok(new { Status = "OK", Message = "User deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Status = "Error", Message = ex.Message });
            }
        }

        [HttpPost("Authentication")]
        public async Task<IActionResult> Login([FromBody] Authentication loginRequest)
        {
            try
            {
                if (string.IsNullOrEmpty(loginRequest.UserName) || string.IsNullOrEmpty(loginRequest.Password))
                    return BadRequest(new { Status = "Error", Message = "Username and password are required" });

                var user = await _dbContext.registrations.FirstOrDefaultAsync(u => u.ContactNo == loginRequest.UserName && u.Password == loginRequest.Password);

                if (user == null)
                    return Unauthorized(new { Status = "Error", Message = "Invalid username or password" });

                return Ok(new
                {
                    Status = "OK",
                    Message = "Login successful",
                    Data = new
                    {
                        user.Id,
                        user.FullName,
                        user.UserName,
                        user.ContactNo
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Status = "Error", Message = ex.Message });
            }
        }


        [HttpPost("ChangePassword")]
        public async Task<IActionResult> changePasswd([FromBody] Authentication loginRequest)
        {
            try
            {
                var existData = await _dbContext.registrations.FirstOrDefaultAsync(o=> o.Password == loginRequest.oldPassword && o.Id == loginRequest.Id);
                if (existData == null)
                {
                    return StatusCode(402, new { Status = "Fail", Result = "Old Password is Incorrect" });
                }

                existData.Password = loginRequest.Password;
                _dbContext.registrations.Update(existData);
                await _dbContext.SaveChangesAsync();
                return StatusCode(200, new { Status = "OK", Result = "Successfully Saved" });
            }
            catch (Exception exp)
            {
                return BadRequest(new
                {
                    Status = "OK",
                    Result = exp.Message,
                });
            }
        }

        public async Task SendEmailAsync(string to, string subject, string htmlBody)
        {
            var message = new MimeMessage();

            message.From.Add(new MailboxAddress(
                "Rangoon Box Cricket",
                "rangoonturfcricket@bytecraze.in" // MUST match SMTP login
            ));

            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = "A login attempt was detected on your account."
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync("mail.bytecraze.in", 587, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync("rangoonturfcricket@bytecraze.in", "Rangoonwala@2026");
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        [HttpGet("FrogotPassword")]
        public async Task<IActionResult> ForgotPassword([FromQuery] string email)
        {
            try
            {
                var existData = await _dbContext.registrations.FirstOrDefaultAsync(o => o.UserName == email);

                if (existData == null)
                {
                    return NotFound(new
                    {
                        Status = "Fail",
                        Result = "User not found"
                    });
                }

                // HTML Email Body
                var emailBody = $@"
        <!DOCTYPE html>
        <html>
        <head>
            <style>
                body {{
                    font-family: Arial, sans-serif;
                    background-color: #f4f6f8;
                    padding: 20px;
                }}
                .container {{
                    max-width: 500px;
                    background: #ffffff;
                    padding: 25px;
                    border-radius: 8px;
                    box-shadow: 0 2px 6px rgba(0,0,0,0.1);
                }}
                h2 {{
                    color: #2c3e50;
                }}
                .password {{
                    font-size: 18px;
                    font-weight: bold;
                    color: #e74c3c;
                    background: #f9f9f9;
                    padding: 10px;
                    border-radius: 4px;
                    display: inline-block;
                }}
                .footer {{
                    margin-top: 30px;
                    font-size: 12px;
                    color: #777;
                }}
            </style>
        </head>
        <body>
            <div class='container'>
                <h2>🔐 Password Recovery</h2>

                <p>Dear User,</p>

                <p>We received a request to recover your account password.</p>

                <p><strong>Your Password:</strong></p>
                <p class='password'>{existData.Password}</p>

                <p>Please keep this information confidential.</p>

                <div class='footer'>
                    <p>
                        Regards,<br/>
                        <strong>Rangoon Box Cricket Team</strong>
                    </p>
                </div>
            </div>
        </body>
        </html>";

                await SendEmailAsync(
                    email, // send to actual user
                    "Password Recovery – Rangoon Box Cricket",
                    emailBody
                );

                return Ok(new
                {
                    Status = "OK",
                    Result = "Password sent to your registered email"
                });
            }
            catch (Exception exp)
            {
                return StatusCode(500, new
                {
                    Status = "Error",
                    Result = exp.Message
                });
            }
        }

    }
}
