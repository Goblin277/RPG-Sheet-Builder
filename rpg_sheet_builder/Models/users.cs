using System;
using System.Collections.Generic;

namespace TEST_rpg_sheet_maker.Models;

public partial class Users
{
    public int Id { get; set; }

    public string Username { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<CharacterSheets> CharacterSheets { get; set; } = new List<CharacterSheets>();

    public virtual ICollection<Templates> Templates { get; set; } = new List<Templates>();
}
