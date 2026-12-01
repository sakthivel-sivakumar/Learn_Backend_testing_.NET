using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using Microsoft.EntityFrameworkCore;
namespace EmployeeManagement.API.Services;
public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _context;
    private readonly ILogger<EmployeeService> _logger;
    private const decimal MaxSalary = 1000000;
    private const decimal MinSalary = 0;
    public EmployeeService(AppDbContext context, ILogger<EmployeeService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    public async Task<List<EmployeeDto>> GetAllAsync()
    {
        var employees = await _context.Employees.ToListAsync();
        return employees.Select(MapToDto).ToList();
    }
    public async Task<EmployeeDto?> GetByIdAsync(int id)
    {
        if (id <= 0) throw new ArgumentException("Id must be positive", nameof(id));
        var emp = await _context.Employees.FindAsync(id);
        if (emp == null) { _logger.LogWarning("Employee {Id} not found", id); return null; }
        return MapToDto(emp);
    }
    public async Task<EmployeeDto> AddAsync(CreateEmployeeDto dto)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        ValidateSalary(dto.Salary);
        var exists = await _context.Employees.AnyAsync(e => e.Email == dto.Email);
        if (exists) throw new InvalidOperationException($"Employee with email {dto.Email} already exists");
        var emp = new Employee { Name = dto.Name.Trim(), Email = dto.Email.Trim().ToLower(), Salary = dto.Salary, Department = dto.Department.Trim() };
        _context.Employees.Add(emp);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Employee {Id} created: {Name}", emp.Id, emp.Name);
        return MapToDto(emp);
    }
    public async Task<EmployeeDto?> UpdateAsync(int id, UpdateEmployeeDto dto)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        ValidateSalary(dto.Salary);
        var emp = await _context.Employees.FindAsync(id);
        if (emp == null) return null;
        var duplicate = await _context.Employees.AnyAsync(e => e.Email == dto.Email && e.Id != id);
        if (duplicate) throw new InvalidOperationException($"Email {dto.Email} already used");
        emp.Name = dto.Name.Trim(); emp.Email = dto.Email.Trim().ToLower(); emp.Salary = dto.Salary; emp.Department = dto.Department.Trim();
        await _context.SaveChangesAsync();
        return MapToDto(emp);
    }
    public async Task<bool> DeleteAsync(int id)
    {
        if (id <= 0) throw new ArgumentException("Id must be positive", nameof(id));
        var emp = await _context.Employees.FindAsync(id);
        if (emp == null) return false;
        _context.Employees.Remove(emp);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Employee {Id} deleted", id);
        return true;
    }
    private void ValidateSalary(decimal salary)
    {
        if (salary < MinSalary || salary > MaxSalary) throw new ArgumentOutOfRangeException(nameof(salary), $"Salary must be between {MinSalary} and {MaxSalary}");
    }
    private static EmployeeDto MapToDto(Employee e) => new() { Id = e.Id, Name = e.Name, Email = e.Email, Salary = e.Salary, Department = e.Department, CreatedAt = e.CreatedAt };
}
