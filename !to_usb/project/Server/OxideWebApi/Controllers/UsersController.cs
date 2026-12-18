using Microsoft.AspNetCore.Mvc;
using OxideClassLibrary.DTOs;
using OxideClassLibrary.Extensions;
using OxideWebApi.Contexts;

namespace OxideWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController(OxideDbContext context) : ControllerBase
    {
        private readonly OxideDbContext _context = context;

        //[Authorize]
        [HttpGet("userId={userId}")]
        public async Task<ActionResult<UserDto>> GetUserData(Guid? userId)
        {
            var user = await _context.Users.FindAsync(userId);

            return user is null
                ? NotFound()
                : Ok(user.ToDto());
        }
    }
}
