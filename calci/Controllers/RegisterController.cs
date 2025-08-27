using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using Microsoft.AspNetCore.Identity;
using NuGet.Common;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using calci.Models;
using Microsoft.AspNetCore.Authorization;

namespace calci.Controllers
{
    public class RegisterController : Controller
    {
        private readonly IConfiguration _configuration;
        public RegisterController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [HttpPost]
        public IActionResult Register(string username, string password)
        {
            var passwordHasher = new PasswordHasher<string>();
            string hashedPassword = passwordHasher.HashPassword(null, password);

            string connectionString = _configuration.GetConnectionString("con");

            if (string.IsNullOrEmpty(connectionString))
            {
                ViewBag.Message = "Database connection string is not configured.";
                return View("index");
            }

            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand("sp_registration", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@mode", 1);
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", hashedPassword);

                        con.Open();
                        int i = cmd.ExecuteNonQuery();
                        con.Close();

                        if (i > 0)
                        {
                            ViewBag.Message = "Registered successfully.";
                        }
                        else
                        {
                            ViewBag.Message = "Something went wrong while registering.";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Message = "An error occurred: " + ex.Message;
            }

            return View("index");
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            Login l = new Login();
            string connectionString = _configuration.GetConnectionString("con");
            string storedHashedPassword = null;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_registration", con)) 
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@mode", 2);
                    cmd.Parameters.AddWithValue("@username", username);
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            storedHashedPassword = reader["password"].ToString();
                        }
                    }
                }
            }

            if (storedHashedPassword == null)
            {
                ViewBag.message = "Invalid username or password.";
                
                return View();
            }

            var passwordHasher = new PasswordHasher<string>();
            var result = passwordHasher.VerifyHashedPassword(null, storedHashedPassword, password);

            if (result == PasswordVerificationResult.Success)
            {
                
               l.Token = GenerateJwtToken(username);
                l.Username = username;
                if(checkpasswordchanged(username)==true)
                {
                    return RedirectToAction("Index","Chat", l);
                }
                else
                {
                    return View("ChangePassword", l);
                }
                    
            }
            else
            {
                
                ViewBag.message = "Invalid username or password.";
                return View();
            }
        }
        public bool checkpasswordchanged(string username)
        {
            bool result = false;
            string connectionString = _configuration.GetConnectionString("con");
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_registration", con)) 
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@mode", 2);
                    cmd.Parameters.AddWithValue("@username", username);
                    SqlDataAdapter adp = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adp.Fill(dt);
                    if(dt.Rows.Count>0)
                    {
                        if (dt.Rows[0]["passwordchange"].ToString()=="1")
                        {
                            result = true;
                        }
                    }
                }
            }
            return result;
        }
        private string GenerateJwtToken(string username)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: new[] { new Claim(ClaimTypes.Name, username) },
                expires: DateTime.Now.AddMinutes(double.Parse(jwtSettings["ExpireMinutes"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
        
        
       
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string username,string OldPassword, string NewPassword, string ConfirmPassword)
        {
            
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login", "Register");
            }

            if (NewPassword != ConfirmPassword)
            {
                ViewBag.Message = "New password and confirm password do not match.";
                return View();
            }

            string connectionString = _configuration.GetConnectionString("con");
            string storedHashedPassword = null;

            
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_registration", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@mode", 2);
                    cmd.Parameters.AddWithValue("@username", username);
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            storedHashedPassword = reader["password"].ToString();
                        }
                    }
                }
            }

            if (storedHashedPassword == null)
            {
                ViewBag.Message = "User not found.";
                return View();
            }

            var hasher = new PasswordHasher<string>();
            var result = hasher.VerifyHashedPassword(null, storedHashedPassword, OldPassword);

            if (result != PasswordVerificationResult.Success)
            {
                ViewBag.Message = "Old password is incorrect.";
                return View();
            }

          
            string newHashedPassword = hasher.HashPassword(null, NewPassword);

            
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_registration", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@mode", 3);
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@password", newHashedPassword);

                    con.Open();
                    int i = cmd.ExecuteNonQuery();
                    con.Close();

                    if (i > 0)
                    {
                        ViewBag.Message = "password Updated successfully";
                        return View("Login");
                    }
                    else
                    {
                        ViewBag.Message = "Failed to update password.";
                        return View();
                    }
                }
            }

            
        }

    }
}
