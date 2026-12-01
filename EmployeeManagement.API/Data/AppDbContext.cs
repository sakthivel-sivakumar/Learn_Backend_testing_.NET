using Microsoft.EntityFrameworkCore;
using EmployeeManagement.API.Models;
namespace EmployeeManagement.API.Data;
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<User> Users => Set<User>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Employee>().HasIndex(e => e.Email).IsUnique();
        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Username = "admin", PasswordHash = "admin123", Role = "Admin" },
            new User { Id = 2, Username = "user", PasswordHash = "user123", Role = "User" }
        );
        modelBuilder.Entity<Employee>().HasData(
            new Employee { Id = 1, Name = "Sakthi", Email = "sakthi@test.com", Salary = 50000, Department = "IT" },
            new Employee { Id = 2, Name = "Priya", Email = "priya@test.com", Salary = 60000, Department = "HR" }
        );
    }
}
