using AkkWebService.DTOs;
using AkkWebService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TotesController : ControllerBase
{
    private readonly IToteService _service;

    public TotesController(IToteService service)
    {
        _service = service;
    }

    /// <summary>List all totes, ordered by label, with the number of cutters in each.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ToteDto>>> GetAll() =>
        Ok(await _service.GetAllAsync());

    /// <summary>Get a tote by ID. Use /api/cookiecutters/search?toteId=N for its contents.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ToteDto>> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Create a tote. Requires authentication.</summary>
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ToteDto>> Create([FromBody] SaveToteDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.ToteId }, created);
        }
        catch (DbUpdateException)
        {
            return Conflict("A tote with that label already exists.");
        }
    }

    /// <summary>Update a tote. Requires authentication.</summary>
    [Authorize]
    [HttpPut("{id}")]
    public async Task<ActionResult<ToteDto>> Update(int id, [FromBody] SaveToteDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var updated = await _service.UpdateAsync(id, dto);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (DbUpdateException)
        {
            return Conflict("A tote with that label already exists.");
        }
    }

    /// <summary>Delete an empty tote. Requires authentication.</summary>
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            return await _service.DeleteAsync(id) ? NoContent() : NotFound();
        }
        catch (DbUpdateException)
        {
            return Conflict("Cookie cutters are still stored in this tote.");
        }
    }
}
