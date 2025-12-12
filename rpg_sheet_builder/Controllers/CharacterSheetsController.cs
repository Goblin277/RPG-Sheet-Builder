using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TEST_rpg_sheet_maker.DTOs;
using TEST_rpg_sheet_maker.Models;

namespace TEST_rpg_sheet_maker.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("api/characters")]
public class CharacterSheetsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly JsonSerializerOptions JsonOptionsIndented = new(JsonOptions)
    {
        WriteIndented = true
    };

    private const string DefaultFieldsJson = "{}";

    private readonly record struct CharacterSheetPayload(string? System, string FieldsJson);

    private readonly record struct CharacterSheetStoredModel(string? System, JsonElement Fields);

    private readonly record struct CharacterSheetExportModel(
        int Id,
        string Title,
        int? TemplateId,
        string? TemplateName,
        int? OwnerId,
        string? OwnerName,
        string? System,
        DateTime? CreatedAt,
        DateTime? UpdatedAt,
        JsonElement Fields
    );

    public CharacterSheetsController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CharacterSheetResponseDto>>> GetAll([FromQuery] int? ownerId)
    {
        var baseQuery = _context.CharacterSheets.AsNoTracking();
        if (ownerId.HasValue)
        {
            baseQuery = baseQuery.Where(sheet => sheet.OwnerId == ownerId.Value);
        }

        var orderedIds = await baseQuery
            .OrderByDescending(sheet => sheet.UpdatedAt)
            .ThenByDescending(sheet => sheet.CreatedAt)
            .ThenByDescending(sheet => sheet.Id)
            .Select(sheet => sheet.Id)
            .ToListAsync();

        if (orderedIds.Count == 0)
        {
            return Ok(Array.Empty<CharacterSheetResponseDto>());
        }

        var sheets = await BuildQuery()
            .Where(sheet => orderedIds.Contains(sheet.Id))
            .ToListAsync();

        var sheetLookup = sheets.ToDictionary(sheet => sheet.Id);
        var results = new List<CharacterSheetResponseDto>(sheetLookup.Count);

        foreach (var id in orderedIds)
        {
            if (!sheetLookup.TryGetValue(id, out var sheet))
            {
                continue;
            }

            var payload = ParseStoredPayload(sheet.Data);
            results.Add(BuildResponse(sheet, payload, includeSnapshot: false));
        }

        return Ok(results);
    }

    [HttpGet("by-user/{userId:int}")]
    public async Task<ActionResult<IEnumerable<CharacterSheetResponseDto>>> GetByUser(int userId)
    {
        return await GetAll(ownerId: userId);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CharacterSheetResponseDto>> GetById(int id)
    {
        var sheet = await BuildQuery().FirstOrDefaultAsync(s => s.Id == id);
        if (sheet == null)
        {
            return NotFound();
        }

        var payload = ParseStoredPayload(sheet.Data);
        return Ok(BuildResponse(sheet, payload, includeSnapshot: true));
    }

    [HttpGet("{id:int}/export")]
    public async Task<IActionResult> Export(int id)
    {
        var sheet = await BuildQuery().FirstOrDefaultAsync(s => s.Id == id);
        if (sheet == null)
        {
            return NotFound();
        }

        var payload = ParseStoredPayload(sheet.Data);
        var exportModel = BuildExportModel(sheet, payload);
        var json = JsonSerializer.Serialize(exportModel, JsonOptionsIndented);
        var bytes = Encoding.UTF8.GetBytes(json);
        return File(bytes, "application/json", $"character_{id}.json");
    }

    [HttpPost]
    public async Task<ActionResult<CharacterSheetResponseDto>> Create(CharacterSheetSaveDto dto)
    {
        var payload = CreatePayload(dto);
        var sheet = new CharacterSheets
        {
            Title = dto.Title,
            TemplateId = dto.TemplateId,
            OwnerId = dto.OwnerId,
            Data = SerializeStoredPayload(payload),
            CreatedAt = DateTime.UtcNow
        };

        _context.CharacterSheets.Add(sheet);
        await _context.SaveChangesAsync();

        var saved = await BuildQuery().FirstOrDefaultAsync(s => s.Id == sheet.Id);
        if (saved == null)
        {
            return NotFound();
        }

        var savedPayload = ParseStoredPayload(saved.Data);
        await PersistCharacterJsonAsync(saved, savedPayload);

        var response = BuildResponse(saved, savedPayload, includeSnapshot: true);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CharacterSheetResponseDto>> Update(int id, CharacterSheetSaveDto dto)
    {
        var sheet = await _context.CharacterSheets.FirstOrDefaultAsync(s => s.Id == id);
        if (sheet == null)
        {
            return NotFound();
        }

        var payload = CreatePayload(dto);

        sheet.Title = dto.Title;
        sheet.TemplateId = dto.TemplateId;
        sheet.OwnerId = dto.OwnerId;
        sheet.Data = SerializeStoredPayload(payload);
        sheet.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var refreshed = await BuildQuery().FirstOrDefaultAsync(s => s.Id == id);
        if (refreshed == null)
        {
            return NotFound();
        }

        var refreshedPayload = ParseStoredPayload(refreshed.Data);
        await PersistCharacterJsonAsync(refreshed, refreshedPayload);

        var response = BuildResponse(refreshed, refreshedPayload, includeSnapshot: true);
        return Ok(response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var sheet = await _context.CharacterSheets.FirstOrDefaultAsync(s => s.Id == id);
        if (sheet == null)
        {
            return NotFound();
        }

        _context.CharacterSheets.Remove(sheet);
        await _context.SaveChangesAsync();

        RemovePersistedCharacterJson(id);
        return NoContent();
    }

    private IQueryable<CharacterSheets> BuildQuery()
    {
        return _context.CharacterSheets
            .AsNoTracking()
            .Include(sheet => sheet.Template)
            .Include(sheet => sheet.Owner);
    }

    private static CharacterSheetPayload CreatePayload(CharacterSheetSaveDto dto)
    {
        var fieldsJson = dto.SheetData.ValueKind == JsonValueKind.Undefined
            ? DefaultFieldsJson
            : dto.SheetData.GetRawText();

        if (string.IsNullOrWhiteSpace(fieldsJson))
        {
            fieldsJson = DefaultFieldsJson;
        }

        var system = string.IsNullOrWhiteSpace(dto.System) ? null : dto.System.Trim();
        return new CharacterSheetPayload(system, fieldsJson);
    }

    private static string SerializeStoredPayload(CharacterSheetPayload payload)
    {
        var model = new CharacterSheetStoredModel(payload.System, ParseFieldsElement(payload.FieldsJson));
        return JsonSerializer.Serialize(model, JsonOptions);
    }

    private static CharacterSheetPayload ParseStoredPayload(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new CharacterSheetPayload(null, DefaultFieldsJson);
        }

        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;

            string? system = null;
            if (root.TryGetProperty("system", out var systemProperty) && systemProperty.ValueKind == JsonValueKind.String)
            {
                system = systemProperty.GetString();
            }

            string fieldsJson = root.TryGetProperty("fields", out var fieldsProperty)
                ? fieldsProperty.GetRawText()
                : root.GetRawText();

            if (string.IsNullOrWhiteSpace(fieldsJson))
            {
                fieldsJson = DefaultFieldsJson;
            }

            return new CharacterSheetPayload(system, fieldsJson);
        }
        catch
        {
            return new CharacterSheetPayload(null, DefaultFieldsJson);
        }
    }

    private static JsonElement ParseFieldsElement(string fieldsJson)
    {
        var json = string.IsNullOrWhiteSpace(fieldsJson) ? DefaultFieldsJson : fieldsJson;
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private CharacterSheetResponseDto BuildResponse(CharacterSheets sheet, CharacterSheetPayload payload, bool includeSnapshot)
    {
        var exportModel = BuildExportModel(sheet, payload);

        return new CharacterSheetResponseDto
        {
            Id = sheet.Id,
            Title = sheet.Title,
            TemplateId = sheet.TemplateId,
            TemplateName = sheet.Template?.Title,
            OwnerId = sheet.OwnerId,
            OwnerName = sheet.Owner?.Username,
            System = payload.System,
            SheetData = exportModel.Fields,
            CreatedAt = sheet.CreatedAt,
            UpdatedAt = sheet.UpdatedAt,
            JsonSnapshot = includeSnapshot ? JsonSerializer.Serialize(exportModel, JsonOptionsIndented) : null
        };
    }

    private CharacterSheetExportModel BuildExportModel(CharacterSheets sheet, CharacterSheetPayload payload)
    {
        return new CharacterSheetExportModel(
            sheet.Id,
            sheet.Title,
            sheet.TemplateId,
            sheet.Template?.Title,
            sheet.OwnerId,
            sheet.Owner?.Username,
            payload.System,
            sheet.CreatedAt,
            sheet.UpdatedAt,
            ParseFieldsElement(payload.FieldsJson)
        );
    }

    private async Task PersistCharacterJsonAsync(CharacterSheets sheet, CharacterSheetPayload payload)
    {
        try
        {
            var directory = EnsureCharactersDirectory();
            var filePath = Path.Combine(directory, $"character_{sheet.Id}.json");
            var exportModel = BuildExportModel(sheet, payload);
            var json = JsonSerializer.Serialize(exportModel, JsonOptionsIndented);
            await System.IO.File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
        }
        catch
        {
            // ignore persistence errors
        }
    }

    private void RemovePersistedCharacterJson(int id)
    {
        try
        {
            var directory = EnsureCharactersDirectory();
            var filePath = Path.Combine(directory, $"character_{id}.json");
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
        catch
        {
            // ignore cleanup failures
        }
    }

    private string EnsureCharactersDirectory()
    {
        var webRoot = !string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? _environment.WebRootPath!
            : Path.Combine(AppContext.BaseDirectory, "wwwroot");

        var charactersPath = Path.Combine(webRoot, "characters");
        Directory.CreateDirectory(charactersPath);
        return charactersPath;
    }
}
