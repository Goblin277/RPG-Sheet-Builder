using System.Text.Json;

namespace TEST_rpg_sheet_maker.DTOs;

public class CharacterSheetSaveDto
{
    public string Title { get; set; } = string.Empty;
    public int TemplateId { get; set; }
    public int OwnerId { get; set; }
    public string? System { get; set; }
    public JsonElement SheetData { get; set; }
}
