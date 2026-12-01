using System.ComponentModel.DataAnnotations;
namespace EmployeeManagement.API.DTOs;
public class CreateEmployeeDto
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2-100 chars")]
    public string Name { get; set; } = string.Empty;
    [Required]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;
    [Range(0, 1000000, ErrorMessage = "Salary must be 0-1000000")]
    public decimal Salary { get; set; }
    [Required]
    [StringLength(50)]
    public string Department { get; set; } = string.Empty;
}
