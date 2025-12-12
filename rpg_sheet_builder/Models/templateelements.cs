using System;
using System.Collections.Generic;

namespace TEST_rpg_sheet_maker.Models;

public partial class TemplateElements
{
    public int Id { get; set; }

    public int TemplateId { get; set; }

    public int ElementTypeId { get; set; }

    public int? X { get; set; }

    public int? Y { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public string? Properties { get; set; }

    public virtual ElementTypes ElementType { get; set; } = null!;

    public virtual Templates Template { get; set; } = null!;
}
