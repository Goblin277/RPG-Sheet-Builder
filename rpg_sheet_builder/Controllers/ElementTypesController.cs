using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TEST_rpg_sheet_maker.DTOs;
using TEST_rpg_sheet_maker.Models;

namespace TEST_rpg_sheet_maker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ElementTypesController : ControllerBase
{
    private readonly AppDbContext _context;

    public ElementTypesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ElementTypes>>> GetAll()
    {
        return await _context.ElementTypes.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ElementTypes>> GetById(int id)
    {
        var type = await _context.ElementTypes.FindAsync(id);
        if (type == null)
            return NotFound();

        return type;
    }

    [HttpPost]
    public async Task<ActionResult<ElementTypes>> Create(ElementTypeDto dto)
    {
        var type = new ElementTypes
        {
            Name = dto.Name,
            Description = dto.Description,
            DefaultWidth = dto.DefaultWidth,
            DefaultHeight = dto.DefaultHeight,
            DefaultProperties = dto.DefaultProperties
        };

        _context.ElementTypes.Add(type);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = type.Id }, type);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ElementTypes updated)
    {
        var type = await _context.ElementTypes.FindAsync(id);
        if (type == null)
            return NotFound();

        type.Name = updated.Name;
        type.Description = updated.Description;
        type.DefaultWidth = updated.DefaultWidth;
        type.DefaultHeight = updated.DefaultHeight;
        type.DefaultProperties = updated.DefaultProperties;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var type = await _context.ElementTypes.FindAsync(id);
        if (type == null)
            return NotFound();

        _context.ElementTypes.Remove(type);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
