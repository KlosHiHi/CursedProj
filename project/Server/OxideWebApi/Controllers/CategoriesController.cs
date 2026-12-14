using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OxideClassLibrary.DTOs;
using OxideClassLibrary.Extensions;
using OxideClassLibrary.Models;
using OxideWebApi.Contexts;

[Route("api/[controller]")]
[ApiController]
public class CategoriesController(OxideDbContext context) : ControllerBase
{
    private readonly OxideDbContext _context = context;

    // GET: api/Category
    //[Authorize]
    [HttpGet("userId={userId}")]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories(Guid? userId)
    {
        var user = await _context.Users
            .Include(u => u.Categories)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user is null)
            return NotFound();

        var categories = user.Categories;
        return Ok(categories.ToDtos());
    }

    // GET: api/Category/5
    //[Authorize]
    [HttpGet("categoryid={categoryid}")]
    public async Task<ActionResult<CategoryDto>> GetCategory(Guid? categoryid)
    {
        var category = await _context.Categories.FindAsync(categoryid);

        return category is null
            ? NotFound()
            : Ok(category.ToDto());
    }

    // PUT: api/Category/5
    //[Authorize]
    [HttpPut("categoryId={categoryid}")]
    public async Task<IActionResult> PutCategory(Guid? categoryId, CategoryDto CategoryDto)
    {
        if (categoryId != CategoryDto.CategoryId)
            return BadRequest();

        var category = await _context.Categories.FirstOrDefaultAsync(c => c.CategoryId == categoryId);

        if (category is null)
            return NotFound();

        category.Name = CategoryDto.Name;
        category.IconName = CategoryDto.IconName;

        _context.Entry(category).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!CategoryExists(categoryId))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
    }

    // POST: api/Category
    //[Authorize]
    [HttpPost("userId={userId}")]
    public async Task<ActionResult<Category>> PostCategory(Guid? userId, CategoryInsert categoryInsert)
    {
        var user = await _context.Users
            .Include(u => u.Categories)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user is null)
            return NotFound();

        var category = new Category
        {
            CategoryId = Guid.NewGuid(),
            Name = categoryInsert.Name,
            IconName = categoryInsert.IconName,
        };

        await _context.Categories.AddAsync(category);
        user.Categories.Add(category);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCategory), new { categoryid = category.CategoryId }, category);
    }

    // DELETE: api/Category/5
    //[Authorize]
    [HttpDelete("userId={userId}&categoryid={categoryid}")]
    public async Task<IActionResult> DeleteCategory(Guid? userId, Guid? categoryId)
    {
        var category = await _context.Categories.FindAsync(categoryId);

        if (category is null)
            return NotFound();

        var user = await _context.Users
            .Include(u => u.Categories)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user is null)
            return NotFound();

        var notes = _context.Notes
            .Where(n => n.CategoryId == categoryId);

        foreach (var note in notes)
            note.CategoryId = null;

        user.Categories.Remove(category);
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool CategoryExists(Guid? categoryid)
    {
        return _context.Categories.Any(e => e.CategoryId == categoryid);
    }
}
