namespace TEST_rpg_sheet_maker.DTOs;

public class ElementTypeDto
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int DefaultWidth { get; set; } = 100;
    public int DefaultHeight { get; set; } = 30;
    public string DefaultProperties { get; set; } = "{}";
}
