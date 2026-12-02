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

    /*
     * emp became employee.
     * Each condition and statement is on a separate line.
     * Logging and return statements are easier to read.
     */

    public async Task<EmployeeDto?> GetByIdAsync(int id)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "Id must be positive",
                nameof(id));
        }

        var employee = await _context.Employees.FindAsync(id);

        if (employee == null)
        {
            _logger.LogWarning(
                "Employee {Id} not found",
                id);

            return null;
        }

        return MapToDto(employee);
    }

    public async Task<EmployeeDto> AddAsync(CreateEmployeeDto dto)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));

        ValidateSalary(dto.Salary);

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

        var exists = await _context.Employees
            .AnyAsync(e => e.Email == normalizedEmail);

        if (exists) throw new InvalidOperationException($"Employee with email {dto.Email} already exists");

        var employee = new Employee();

        ApplyEmployeeDetails(
            employee,
            dto.Name,
            dto.Email,
            dto.Salary,
            dto.Department);

        _context.Employees.Add(employee);

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Employee {Id} created: {Name}",
            employee.Id,
            employee.Name);

        return MapToDto(employee);
    }
    public async Task<EmployeeDto?> UpdateAsync(int id, UpdateEmployeeDto dto)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "Id must be positive",
                nameof(id));
        }

        if (dto == null) throw new ArgumentNullException(nameof(dto));
        ValidateSalary(dto.Salary);

        var employee = await _context.Employees.FindAsync(id);

        if (employee == null)
        {
            return null;
        }

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

        var duplicate = await _context.Employees
            .AnyAsync(e => e.Email == normalizedEmail && e.Id != id);

        if (duplicate)
            throw new InvalidOperationException($"Email {dto.Email} already used");

        ApplyEmployeeDetails(
                        employee,
                        dto.Name,
                        dto.Email,
                        dto.Salary,
                        dto.Department);
        await _context.SaveChangesAsync();
        return MapToDto(employee);
    }
    public async Task<bool> DeleteAsync(int id)
    {
        if (id <= 0) throw new ArgumentException("Id must be positive", nameof(id));
        var employee = await _context.Employees.FindAsync(id);

        if (employee == null)
        {
            return false;
        }

        _context.Employees.Remove(employee);

        await _context.SaveChangesAsync();

        _logger.LogInformation("Employee {Id} deleted", id);

        return true;
    }

    private static void ApplyEmployeeDetails(
    Employee employee,
    string name,
    string email,
    decimal salary,
    string department)
    {
        employee.Name = name.Trim();
        employee.Email = email.Trim().ToLowerInvariant();
        employee.Salary = salary;
        employee.Department = department.Trim();
    }


    private void ValidateSalary(decimal salary)
    {
        if (salary < MinSalary || salary > MaxSalary) throw new ArgumentOutOfRangeException(nameof(salary), $"Salary must be between {MinSalary} and {MaxSalary}");
    }

    private static EmployeeDto MapToDto(Employee employee)
    {
        return new EmployeeDto
        {
            Id = employee.Id,
            Name = employee.Name,
            Email = employee.Email,
            Salary = employee.Salary,
            Department = employee.Department,
            CreatedAt = employee.CreatedAt
        };
    }
}

