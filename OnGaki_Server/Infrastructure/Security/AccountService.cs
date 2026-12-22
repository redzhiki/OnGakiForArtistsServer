using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Helper;
using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Infrastructure.Security
{
    public class AccountService(JwtService jwtService, OnGakiDbContext dbContext)
    {

        public async Task<Result<User>> ValidateUser(string email, string password)
        {
             var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null) return Result<User>.Failure(404, "Email or password is invalid");

            var result = new PasswordHasher<User>()
                        .VerifyHashedPassword(user, user.PasswordHash, password);

            if (result == PasswordVerificationResult.Success)
            {
                //generate token
                return Result<User>
                    .Success(
                        user);
            }
            else
            {
                return Result<User>
                    .Failure(404,
                    "Email or password is invalid");
            }
        }

        public async Task<Result<bool>> Register(string email, string phone, string password, string username, string countyCode)
        {
            var account = new User
            {
                Email = email,
                Phone = phone,
                Username = username,
                RoleId = 1,
                CountryCode = countyCode,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var passwordHashed = new PasswordHasher<User>().HashPassword(account, password);
            account.PasswordHash = passwordHashed;

            using (OnGakiDbContext db = new OnGakiDbContext())
            {
                try
                {
                    db.Users.Add(account);
                    db.SaveChanges();
                    Console.WriteLine("User registrated");

                    return Result<bool>.Success(true);
                }
                catch (Exception ex)
                {
                    return Result<bool>.Failure(500, $"Error on server: {ex}");
                }
            }
        }

        public async Task<Result<string>> Login(string email, string password)
        {
            using (OnGakiDbContext db = new OnGakiDbContext())
            {
                try
                {
                    User userLogin = await db.Users
                        .Include(u => u.Role)
                        .FirstAsync(u => u.Email == email);
                    if (userLogin == null)
                    {
                        return Result<string>
                            .Failure(404,
                            "User wasn't found");
                    }

                    var result = new PasswordHasher<User>()
                        .VerifyHashedPassword(userLogin, userLogin.PasswordHash, password);

                    if (result == PasswordVerificationResult.Success)
                    {
                        //generate token
                        return Result<string>
                            .Success(
                                jwtService.GenerateToken(userLogin));
                    }
                    else
                    {
                        return Result<string>
                            .Failure(401,
                            "Unthorized");
                    }
                }
                catch (Exception ex)
                {
                    return Result<string>
                        .Failure(
                        500,
                        ex.Message);
                }
            }
        }
    }
}
