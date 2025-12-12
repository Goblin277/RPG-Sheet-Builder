using System.Text.Json;

namespace TEST_rpg_sheet_maker.DTOs;

public class TemplateElementDto
{
    public int? Id { get; set; }
    public int? TemplateId { get; set; }
    public int ElementTypeId { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public JsonElement Properties { get; set; }
}
