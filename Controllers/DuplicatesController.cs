using AkkWebService.DTOs;
using AkkWebService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AkkWebService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DuplicatesController : ControllerBase
{
    private readonly IDuplicateService _service;

    public DuplicatesController(IDuplicateService service)
    {
        _service = service;
    }

    /// <summary>
    /// List duplicate pairs with name, image, and tote for each cutter, so they can be
    /// compared side by side. Optional ?cookieCutterId=N limits it to pairs including that cutter.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DuplicatePairDto>>> GetAll([FromQuery] long? cookieCutterId) =>
        Ok(await _service.GetAllAsync(cookieCutterId));

    /// <summary>Mark two cutters as duplicates of each other. Requires authentication.</summary>
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<DuplicatePairDto>> Create([FromBody] CreateDuplicateDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var created = await _service.CreateAsync(dto);
            return Created($"/api/duplicates?cookieCutterId={created.First.CookieCutterId}", created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    /// <summary>Remove a duplicate pair (either order). Requires authentication.</summary>
    [Authorize]
    [HttpDelete("{idA:long}/{idB:long}")]
    public async Task<IActionResult> Delete(long idA, long idB) =>
        await _service.DeleteAsync(idA, idB) ? NoContent() : NotFound();
}
