using AkkWebService.DTOs;
using AkkWebService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CookieCuttersController : ControllerBase
{
    private const string InvalidReferenceMessage = "MaterialId, ToteId, or SetId does not exist.";

    private readonly ICookieCutterService _service;

    public CookieCuttersController(ICookieCutterService service)
    {
        _service = service;
    }

    /// <summary>
    /// Get all cookie cutters, ordered by name.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CookieCutterDto>>> GetAll()
    {
        var results = await _service.GetAllAsync();
        return Ok(results);
    }

    /// <summary>
    /// Get a single cookie cutter by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<CookieCutterDto>> GetById(long id)
    {
        var result = await _service.GetByIdAsync(id);
        if (result is null) return NotFound();
        return Ok(result);
    }

    /// <summary>
    /// Search cookie cutters. All filters are optional and combine with AND:
    /// name, q (free text incl. tag synonyms), tagId/tag (repeatable), minSize, maxSize,
    /// materialId, color, hasImprint, toteId, setId, hasDuplicates, page, pageSize.
    /// The total match count is returned in the X-Total-Count header.
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<CookieCutterDto>>> Search([FromQuery] CookieCutterSearchRequest request)
    {
        if (request.MinSize.HasValue && request.MaxSize.HasValue && request.MinSize > request.MaxSize)
            return BadRequest("minSize cannot be greater than maxSize.");
        if (request.PageSize is < 1)
            return BadRequest("pageSize must be at least 1.");

        var (items, total) = await _service.SearchAsync(request);
        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    /// <summary>
    /// Create a new cookie cutter. Requires authentication.
    /// </summary>
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CookieCutterDto>> Create([FromBody] CreateCookieCutterDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.CookieCutterId }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (DbUpdateException)
        {
            return BadRequest(InvalidReferenceMessage);
        }
    }

    /// <summary>
    /// Update an existing cookie cutter. Requires authentication.
    /// Include tagIds to replace the cutter's tags; omit it to leave them unchanged.
    /// </summary>
    [Authorize]
    [HttpPut("{id}")]
    public async Task<ActionResult<CookieCutterDto>> Update(long id, [FromBody] UpdateCookieCutterDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var updated = await _service.UpdateAsync(id, dto);
            if (updated is null) return NotFound();
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (DbUpdateException)
        {
            return BadRequest(InvalidReferenceMessage);
        }
    }

    /// <summary>
    /// Replace all tags on a cookie cutter. Requires authentication.
    /// </summary>
    [Authorize]
    [HttpPut("{id}/tags")]
    public async Task<ActionResult<CookieCutterDto>> SetTags(long id, [FromBody] SetCookieCutterTagsDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var updated = await _service.SetTagsAsync(id, dto.TagIds);
            if (updated is null) return NotFound();
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Delete a cookie cutter by ID. Requires authentication.
    /// Its tag links and duplicate pairs are removed with it.
    /// </summary>
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _service.DeleteAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
