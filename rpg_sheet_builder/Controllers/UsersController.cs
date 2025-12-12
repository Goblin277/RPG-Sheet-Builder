using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TEST_rpg_sheet_maker.Models;

namespace TEST_rpg_sheet_maker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Users>>> GetAll()
    {
        return await _context.Users
            .Include(u => u.Templates)
            .Include(u => u.CharacterSheets)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Users>> GetById(int id)
    {
        var user = await _context.Users
            .Include(u => u.Templates)
            .Include(u => u.CharacterSheets)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return NotFound();

        return user;
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return NotFound();

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
