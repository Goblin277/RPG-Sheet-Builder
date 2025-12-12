using System;
using System.Collections.Generic;

namespace TEST_rpg_sheet_maker.Models;

public partial class ElementTypes
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int? DefaultWidth { get; set; }

    public int? DefaultHeight { get; set; }

    public string? DefaultProperties { get; set; }

    public virtual ICollection<TemplateElements> TemplateElements { get; set; } = new List<TemplateElements>();
}
