using AkkWebService.DTOs;
using AkkWebService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MaterialsController : ControllerBase
{
    private readonly IMaterialService _service;

    public MaterialsController(IMaterialService service)
    {
        _service = service;
    }

    /// <summary>List all materials, ordered by name.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MaterialDto>>> GetAll() =>
        Ok(await _service.GetAllAsync());

    /// <summary>Get a material by ID.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<MaterialDto>> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Create a material. Requires authentication.</summary>
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<MaterialDto>> Create([FromBody] SaveMaterialDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.MaterialId }, created);
        }
        catch (DbUpdateException)
        {
            return Conflict("A material with that name already exists.");
        }
    }

    /// <summary>Rename a material. Requires authentication.</summary>
    [Authorize]
    [HttpPut("{id}")]
    public async Task<ActionResult<MaterialDto>> Update(int id, [FromBody] SaveMaterialDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var updated = await _service.UpdateAsync(id, dto);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (DbUpdateException)
        {
            return Conflict("A material with that name already exists.");
        }
    }

    /// <summary>Delete a material that no cutter uses. Requires authentication.</summary>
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
            return Conflict("This material is still used by cookie cutters.");
        }
    }
}
