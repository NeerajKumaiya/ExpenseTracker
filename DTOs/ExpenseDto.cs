using System.ComponentModel.DataAnnotations;

namespace ExpenseTracker.API.DTOs;

public class ExpenseDto
{
    [Required]
    [Range(1, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(100)]
    
    public string Category { get; set; }

    [StringLength(255)]
    public string Note { get; set; }

    [Required]
    public DateTime Date { get; set; }
}
public class LoginDto
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}
public class CreateUserDto
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string Role { get; set; } = "user";
}