using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OnGaki_Server.Contracts;
using OnGaki_Server.Infrastructure.Security;

namespace OnGaki_Server.Controllers.Api.v1
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(AccountService accountService) : ControllerBase
    {
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterUserRequest request)
        {
            try
            {
                var result = await accountService.Register(request.Email, request.Phone, request.Password, request.Username, request.CountyLive);
                if (!result.IsSuccess)
                {
                    return result.CodeError switch
                    {
                        404 => NotFound(new
                        {
                            code = result.CodeError,
                            message = result.Message
                        }),

                        _ => BadRequest(
                            new
                            {
                                code = result.CodeError,
                                message = result.Message
                            })
                    };
                }

                return Ok(result.Value);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                var result = await accountService.Login(request.Email, request.Password);

                if (!result.IsSuccess)
                {
                    return result.CodeError switch
                    {
                        404 => NotFound(new
                        {
                            code = result.CodeError,
                            message = result.Message
                        }),

                        _ => BadRequest(
                            new
                            {
                                code = result.CodeError,
                                message = result.Message
                            })
                    };
                }
                else
                {
                    var token = result.Value;
                    if (token == null)
                        return NotFound();
                    return Ok(token);
                }
            }
            catch (Exception ex)
            {
                return Problem(ex.Message);
            }
        }
    }
}
