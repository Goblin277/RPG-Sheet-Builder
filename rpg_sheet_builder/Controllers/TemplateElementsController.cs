using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TEST_rpg_sheet_maker.DTOs;
using TEST_rpg_sheet_maker.Models;

namespace TEST_rpg_sheet_maker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TemplateElementsController : ControllerBase
{
    private readonly AppDbContext _context;

    public TemplateElementsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /api/templateelements/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<TemplateElements>> GetById(int id)
    {
        var element = await _context.TemplateElements
            .Include(e => e.ElementType)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (element == null)
            return NotFound();

        return element;
    }
    // GET: /api/templateelements/by-template/{templateId}
    [HttpGet("by-template/{templateId}")]
    public async Task<ActionResult<IEnumerable<TemplateElements>>> GetByTemplate(int templateId)
    {
        var elements = await _context.TemplateElements
            .Include(e => e.ElementType)
            .Where(e => e.TemplateId == templateId)
            .ToListAsync();

        return elements;
    }

    // POST: /api/templateelements
    [HttpPost]
    public async Task<ActionResult<TemplateElements>> Create(TemplateElementDto dto)
    {
        if (!dto.TemplateId.HasValue)
            return BadRequest("TemplateId is required");

        var element = new TemplateElements
        {
            TemplateId = dto.TemplateId.Value,
            ElementTypeId = dto.ElementTypeId,
            X = dto.X,
            Y = dto.Y,
            Width = dto.Width,
            Height = dto.Height,
            Properties = dto.Properties.ValueKind == JsonValueKind.Undefined
                ? "{}"
                : dto.Properties.GetRawText()
        };

        _context.TemplateElements.Add(element);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = element.Id }, element);
    }


    // PUT: /api/templateelements/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, TemplateElementDto dto)
    {
        var element = await _context.TemplateElements.FindAsync(id);
        if (element == null)
            return NotFound();

        if (dto.TemplateId.HasValue)
        {
            element.TemplateId = dto.TemplateId.Value;
        }

        element.ElementTypeId = dto.ElementTypeId;
        element.X = dto.X;
        element.Y = dto.Y;
        element.Width = dto.Width;
        element.Height = dto.Height;
        element.Properties = dto.Properties.ValueKind == JsonValueKind.Undefined
            ? "{}"
            : dto.Properties.GetRawText();

        await _context.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: /api/templateelements/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var element = await _context.TemplateElements.FindAsync(id);
        if (element == null)
            return NotFound();

        _context.TemplateElements.Remove(element);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
