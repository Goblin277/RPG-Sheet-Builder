using System.Text.Json;

namespace TEST_rpg_sheet_maker.DTOs;

public class TemplateSaveDto
{
    public int? Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public int AuthorId { get; set; }
    public List<TemplateElementSaveDto> Elements { get; set; } = new();
}

public class TemplateElementSaveDto
{
    public int? Id { get; set; }
    public int ElementTypeId { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public JsonElement Properties { get; set; }
}
