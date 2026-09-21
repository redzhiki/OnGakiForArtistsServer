using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OnGaki_Server.Services;

namespace OnGaki_Server.Controllers.Api.v1
{
    [Route("api/[controller]")]

    [ApiController]
    public class AlbumsController : ControllerBase
    {
        private readonly IAlbumService _service;

        public AlbumsController(IAlbumService service)
        {
            _service = service;
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetAlbum(
            Guid id,
            CancellationToken cancellationToken = default
        )
        {
            if (!Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId))
            {
                return Challenge();
            }
            var result = await _service.GetAlbumAsync(id, userId, cancellationToken);

            if (!result.IsSuccess)
            {
                return StatusCode(
                    result.CodeError ?? StatusCodes.Status500InternalServerError,
                    new {message = result.Message}
                );
            }
            return Ok(result.Value);
        }

        [HttpGet]
        public async Task<ActionResult> SearchAlbums(
            [FromQuery] string searchTerm,
            CancellationToken cancellationToken = default
        )
        {
            if (!Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId))
            {
                return Challenge();
            }
            var result = await _service.SearchAlbumsAsync(searchTerm, userId, cancellationToken);

            if (!result.IsSuccess)
            {
                return StatusCode(
                    result.CodeError ?? StatusCodes.Status500InternalServerError,
                    new {message = result.Message}
                );
            }
            return Ok(result.Value);
        }

        [HttpGet("{id:Guid}/cover")]
        public async Task<IActionResult> GetCover(
            Guid id,
            [FromQuery] int? size = null,
            CancellationToken cancellationToken = default
        )
        {
            var result = await _service.GetCoverAsync(
                id,
                size,
                cancellationToken
            );

            if (!result.IsSuccess)
            {
                return StatusCode(
                    result.CodeError ?? StatusCodes.Status500InternalServerError,
                    new {message = result.Message}
                );
            }

            var cover = result.Value!;

            return File(cover.Content, cover.ContentType);
        }
    }
}
