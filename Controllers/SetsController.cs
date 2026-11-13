using AkkWebService.DTOs;
using AkkWebService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AkkWebService.Controllers;

[ApiController]
[Route("api/sets")]
public class SetsController : ControllerBase
{
    private readonly ICookieCutterSetService _service;

    public SetsController(ICookieCutterSetService service)
    {
        _service = service;
    }

    /// <summary>List all sets, ordered by name, with member counts.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CookieCutterSetDto>>> GetAll() =>
        Ok(await _service.GetAllAsync());

    /// <summary>Get a set with its member cutters in set order.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<CookieCutterSetDetailDto>> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Create a set. Requires authentication. Add cutters to it by setting their
    /// setId and setSortOrder through the cookie cutter endpoints.
    /// </summary>
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CookieCutterSetDto>> Create([FromBody] SaveCookieCutterSetDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.SetId }, created);
    }

    /// <summary>Update a set. Requires authentication.</summary>
    [Authorize]
    [HttpPut("{id}")]
    public async Task<ActionResult<CookieCutterSetDto>> Update(int id, [FromBody] SaveCookieCutterSetDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var updated = await _service.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Delete a set. Its cutters are kept and become ungrouped. Requires authentication.</summary>
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id) =>
        await _service.DeleteAsync(id) ? NoContent() : NotFound();
}
