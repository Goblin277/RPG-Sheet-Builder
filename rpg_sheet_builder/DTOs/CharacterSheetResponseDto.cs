using System;
using System.Text.Json;

namespace TEST_rpg_sheet_maker.DTOs;

public class CharacterSheetResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int? TemplateId { get; set; }
    public string? TemplateName { get; set; }
    public int? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public string? System { get; set; }
    public JsonElement SheetData { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? JsonSnapshot { get; set; }
}
