using AkkWebService.DTOs;
using AkkWebService.Models;
using AkkWebService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TagsController : ControllerBase
{
    private readonly ITagService _service;

    public TagsController(ITagService service)
    {
        _service = service;
    }

    /// <summary>
    /// List tags (with how many cutters use each), ordered by category then name.
    /// Optional ?category=Occasion|Subject|Style.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TagDto>>> GetAll([FromQuery] string? category)
    {
        if (!string.IsNullOrWhiteSpace(category) &&
            !Tag.Categories.Contains(category.Trim(), StringComparer.Ordinal))
            return BadRequest("category must be Occasion, Subject, or Style.");

        return Ok(await _service.GetAllAsync(category));
    }

    /// <summary>Get a tag by ID.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<TagDto>> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Create a tag. Requires authentication.</summary>
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<TagDto>> Create([FromBody] SaveTagDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.TagId }, created);
        }
        catch (DbUpdateException)
        {
            return Conflict("A tag with that name already exists.");
        }
    }

    /// <summary>Update a tag. Requires authentication.</summary>
    [Authorize]
    [HttpPut("{id}")]
    public async Task<ActionResult<TagDto>> Update(int id, [FromBody] SaveTagDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var updated = await _service.UpdateAsync(id, dto);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (DbUpdateException)
        {
            return Conflict("A tag with that name already exists.");
        }
    }

    /// <summary>Delete a tag and remove it from every cutter. Requires authentication.</summary>
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id) =>
        await _service.DeleteAsync(id) ? NoContent() : NotFound();
}
