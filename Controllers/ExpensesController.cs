using Microsoft.AspNetCore.Mvc;
using ExpenseTracker.API.Data;
using ExpenseTracker.API.Models;
using Microsoft.EntityFrameworkCore;
using ExpenseTracker.API.DTOs;
using ExpenseTracker.API.Common;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ExpenseTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]   // ← ALL endpoints now require login
public class ExpensesController : ControllerBase
{
    private readonly AppDbContext _db;
    
    public ExpensesController(AppDbContext db)
    {
        _db = db;
    }

    // Helper: get current user's ID from JWT
    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var uid = GetUserId();
        var expenses = await _db.Expenses
            .Where(e => e.UserId == uid)
            .OrderByDescending(e => e.Date)
            .ToListAsync();
        return Ok(expenses);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ExpenseDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var expense = new Expense
        {
            UserId = GetUserId(),   // ← auto-assigned from token
            Amount = dto.Amount,
            Category = dto.Category,
            Note = dto.Note,
            Date = dto.Date
        };

        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();
        return Ok(expense);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ExpenseDto dto)
    {
        var uid = GetUserId();
        var expense = await _db.Expenses
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == uid);

        if (expense == null) return NotFound();

        expense.Amount = dto.Amount;
        expense.Category = dto.Category;
        expense.Note = dto.Note;
        expense.Date = dto.Date;

        await _db.SaveChangesAsync();
        return Ok(expense);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var uid = GetUserId();
        var expense = await _db.Expenses
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == uid);

        if (expense == null) return NotFound();

        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync();
        return Ok("Deleted");
    }

    [HttpGet("total")]
    public async Task<IActionResult> GetTotal()
    {
        var uid = GetUserId();
        var total = await _db.Expenses
            .Where(e => e.UserId == uid)
            .SumAsync(e => e.Amount);
        return Ok(total);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var uid = GetUserId();
        var summary = await _db.Expenses
            .Where(e => e.UserId == uid)
            .GroupBy(e => e.Category)
            .Select(g => new { category = g.Key, total = g.Sum(e => e.Amount) })
            .ToListAsync();

        return Ok(new ApiResponse<object> { Success = true, Data = summary });
    }

    [HttpGet("by-month")]
    public async Task<IActionResult> GetByMonth(int year, int month)
    {
        var uid = GetUserId();
        var data = await _db.Expenses
            .Where(e => e.UserId == uid && e.Date.Year == year && e.Date.Month == month)
            .ToListAsync();

        return Ok(new ApiResponse<object> { Success = true, Data = data });
    }
    

  //  [HttpPost("auto-category")]
// public async Task<IActionResult> AutoCategory([FromBody] string text)
// {
//     //var category = await _aiService.GetCategory(text);

//     return Ok(category);
// }
}