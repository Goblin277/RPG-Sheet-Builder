using System;
using System.Collections.Generic;

namespace TEST_rpg_sheet_maker.Models;

public partial class Templates
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public int? AuthorId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Users? Author { get; set; }

    public virtual ICollection<CharacterSheets> CharacterSheets { get; set; } = new List<CharacterSheets>();

    public virtual ICollection<TemplateElements> TemplateElements { get; set; } = new List<TemplateElements>();
}
