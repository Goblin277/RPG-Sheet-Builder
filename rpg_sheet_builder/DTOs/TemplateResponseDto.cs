using System.Text.Json.Serialization;

namespace TEST_rpg_sheet_maker.DTOs;

public class TemplateResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public int? AuthorId { get; set; }
    public string? AuthorName { get; set; }
    public DateTime? CreatedAt { get; set; }
    public IEnumerable<TemplateElementResponseDto> Elements { get; set; } = new List<TemplateElementResponseDto>();
    public string? ExportUrl { get; set; }
    public string JsonSnapshot { get; set; } = "{}";
}

public class TemplateElementResponseDto
{
    public int Id { get; set; }
    public int ElementTypeId { get; set; }
    public string ElementTypeName { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public object Properties { get; set; } = new { };
}
