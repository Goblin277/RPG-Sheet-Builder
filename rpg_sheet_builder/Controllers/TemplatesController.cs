using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TEST_rpg_sheet_maker.DTOs;
using TEST_rpg_sheet_maker.Models;

namespace TEST_rpg_sheet_maker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TemplatesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public TemplatesController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // GET: /api/templates
    [Authorize]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TemplateResponseDto>>> GetAll()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Ok(new List<TemplateResponseDto>());
        }

        var templates = await _context.Templates
            .Include(t => t.Author)
            .Include(t => t.TemplateElements)
                .ThenInclude(e => e.ElementType)
            .Where(t => t.AuthorId == userId)
            .ToListAsync();

        var result = templates
            .Select(BuildTemplateResponse)
            .ToList();

        return Ok(result);
    }

    // GET: /api/templates/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<TemplateResponseDto>> GetById(int id)
    {
        var template = await LoadTemplateAsync(id);
        if (template == null)
            return NotFound();

        return Ok(BuildTemplateResponse(template));
    }

    // GET: /api/templates/{id}/export
    [HttpGet("{id}/export")]
    public async Task<IActionResult> Export(int id)
    {
        var template = await LoadTemplateAsync(id);
        if (template == null)
            return NotFound();

        var exportModel = BuildTemplateExport(template);
        var json = JsonSerializer.Serialize(exportModel, JsonOptionsIndented);
        var bytes = Encoding.UTF8.GetBytes(json);

        return File(bytes, "application/json", $"template_{id}.json");
    }

    // POST: /api/templates
    [HttpPost]
    public async Task<ActionResult<TemplateResponseDto>> Create(TemplateSaveDto dto)
    {
        var normalizedTitle = (dto.Title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            return BadRequest("Название шаблона обязательно");
        }

        var exists = await _context.Templates
            .AnyAsync(t => t.Title == normalizedTitle);
        if (exists)
        {
            return Conflict("Шаблон с таким названием уже существует");
        }

        var template = new Templates
        {
            Title = normalizedTitle,
            Description = dto.Description,
            AuthorId = dto.AuthorId,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var elementDto in dto.Elements ?? new List<TemplateElementSaveDto>())
        {
            template.TemplateElements.Add(MapToEntity(elementDto));
        }

        _context.Templates.Add(template);
        await _context.SaveChangesAsync();

        var savedTemplate = await LoadTemplateAsync(template.Id);
        if (savedTemplate == null)
            return NotFound();

        await PersistTemplateJsonAsync(savedTemplate);

        var response = BuildTemplateResponse(savedTemplate);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    // PUT: /api/templates/{id}
    [HttpPut("{id}")]
    public async Task<ActionResult<TemplateResponseDto>> Update(int id, TemplateSaveDto dto)
    {
        var normalizedTitle = (dto.Title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            return BadRequest("Название шаблона обязательно");
        }

        var duplicateExists = await _context.Templates
            .AnyAsync(t => t.Id != id && t.Title == normalizedTitle);
        if (duplicateExists)
        {
            return Conflict("Шаблон с таким названием уже существует");
        }

        var template = await _context.Templates
            .Include(t => t.TemplateElements)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (template == null)
            return NotFound();

        template.Title = normalizedTitle;
        template.Description = dto.Description;
        template.AuthorId = dto.AuthorId;

        var incomingElements = dto.Elements ?? new List<TemplateElementSaveDto>();

        var elementsToRemove = template.TemplateElements
            .Where(existing => incomingElements.All(e => e.Id != existing.Id))
            .ToList();

        if (elementsToRemove.Count > 0)
        {
            _context.TemplateElements.RemoveRange(elementsToRemove);
        }

        foreach (var elementDto in incomingElements)
        {
            TemplateElements? elementEntity = null;

            if (elementDto.Id.HasValue)
            {
                elementEntity = template.TemplateElements
                    .FirstOrDefault(e => e.Id == elementDto.Id.Value);
            }

            if (elementEntity == null)
            {
                elementEntity = new TemplateElements
                {
                    TemplateId = template.Id
                };
                template.TemplateElements.Add(elementEntity);
            }

            UpdateEntity(elementEntity, elementDto);
        }

        await _context.SaveChangesAsync();

        var refreshedTemplate = await LoadTemplateAsync(template.Id);
        if (refreshedTemplate == null)
            return NotFound();

        await PersistTemplateJsonAsync(refreshedTemplate);

        return Ok(BuildTemplateResponse(refreshedTemplate));
    }

    // DELETE: /api/templates/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var template = await _context.Templates
            .Include(t => t.TemplateElements)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (template == null)
            return NotFound();

        _context.TemplateElements.RemoveRange(template.TemplateElements);
        _context.Templates.Remove(template);
        await _context.SaveChangesAsync();

        var templatesDirectory = EnsureTemplatesDirectory();
        var filePath = Path.Combine(templatesDirectory, $"template_{id}.json");
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }

        return NoContent();
    }

    private async Task<Templates?> LoadTemplateAsync(int id)
    {
        return await _context.Templates
            .Include(t => t.Author)
            .Include(t => t.TemplateElements)
                .ThenInclude(e => e.ElementType)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    private TemplateElements MapToEntity(TemplateElementSaveDto dto)
    {
        var entity = new TemplateElements
        {
            ElementTypeId = dto.ElementTypeId
        };

        UpdateEntity(entity, dto);
        return entity;
    }

    private void UpdateEntity(TemplateElements entity, TemplateElementSaveDto dto)
    {
        entity.ElementTypeId = dto.ElementTypeId;
        entity.X = dto.X;
        entity.Y = dto.Y;
        entity.Width = dto.Width;
        entity.Height = dto.Height;
        entity.Properties = dto.Properties.ValueKind == JsonValueKind.Undefined
            ? "{}"
            : dto.Properties.GetRawText();
    }

    private TemplateResponseDto BuildTemplateResponse(Templates template)
    {
        var exportModel = BuildTemplateExport(template);
        var jsonSnapshot = JsonSerializer.Serialize(exportModel, JsonOptionsIndented);

        var exportUrl = Url.Action(
            nameof(Export),
            "Templates",
            new { id = template.Id },
            Request?.Scheme,
            Request?.Host.Value
        );

        return new TemplateResponseDto
        {
            Id = template.Id,
            Title = template.Title,
            Description = template.Description,
            AuthorId = template.AuthorId,
            AuthorName = template.Author?.Username,
            CreatedAt = template.CreatedAt,
            ExportUrl = exportUrl,
            JsonSnapshot = jsonSnapshot,
            Elements = template.TemplateElements.Select(element => new TemplateElementResponseDto
            {
                Id = element.Id,
                ElementTypeId = element.ElementTypeId,
                ElementTypeName = element.ElementType?.Name ?? string.Empty,
                X = element.X ?? 0,
                Y = element.Y ?? 0,
                Width = element.Width ?? element.ElementType?.DefaultWidth ?? 0,
                Height = element.Height ?? element.ElementType?.DefaultHeight ?? 0,
                Properties = DeserializeProperties(element.Properties)
            }).ToList()
        };
    }

    private TemplateExportModel BuildTemplateExport(Templates template)
    {
        var elements = template.TemplateElements.Select(element => new TemplateExportElement(
            element.Id,
            element.ElementTypeId,
            element.ElementType?.Name ?? string.Empty,
            element.X ?? 0,
            element.Y ?? 0,
            element.Width ?? element.ElementType?.DefaultWidth ?? 0,
            element.Height ?? element.ElementType?.DefaultHeight ?? 0,
            DeserializeProperties(element.Properties)
        )).ToList();

        return new TemplateExportModel(
            template.Id,
            template.Title,
            template.Description,
            template.AuthorId,
            template.Author?.Username,
            template.CreatedAt,
            elements
        );
    }

    private static object DeserializeProperties(string? properties)
    {
        if (string.IsNullOrWhiteSpace(properties))
        {
            return new Dictionary<string, object?>();
        }

        try
        {
            return JsonSerializer.Deserialize<object>(properties!) ?? new Dictionary<string, object?>();
        }
        catch
        {
            return new Dictionary<string, object?>();
        }
    }

    private async Task PersistTemplateJsonAsync(Templates template)
    {
        var exportModel = BuildTemplateExport(template);
        var json = JsonSerializer.Serialize(exportModel, JsonOptionsIndented);
        var directory = EnsureTemplatesDirectory();
        var filePath = Path.Combine(directory, $"template_{template.Id}.json");
        await System.IO.File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
    }

    private string EnsureTemplatesDirectory()
    {
        var webRoot = !string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? _environment.WebRootPath!
            : Path.Combine(AppContext.BaseDirectory, "wwwroot");

        var templatesPath = Path.Combine(webRoot, "templates");
        Directory.CreateDirectory(templatesPath);
        return templatesPath;
    }

    private static readonly JsonSerializerOptions JsonOptionsIndented = new()
    {
        WriteIndented = true
    };

    private record TemplateExportModel(
        int Id,
        string Title,
        string? Description,
        int? AuthorId,
        string? AuthorName,
        DateTime? CreatedAt,
        IReadOnlyCollection<TemplateExportElement> Elements
    );

    private record TemplateExportElement(
        int Id,
        int ElementTypeId,
        string ElementTypeName,
        int X,
        int Y,
        int Width,
        int Height,
        object Properties
    );
}

