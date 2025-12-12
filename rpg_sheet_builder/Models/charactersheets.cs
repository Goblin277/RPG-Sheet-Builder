using System;
using System.Collections.Generic;

namespace TEST_rpg_sheet_maker.Models;

public partial class CharacterSheets
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public int? TemplateId { get; set; }

    public int? OwnerId { get; set; }

    public string? Data { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual Users? Owner { get; set; }

    public virtual Templates? Template { get; set; }
}
