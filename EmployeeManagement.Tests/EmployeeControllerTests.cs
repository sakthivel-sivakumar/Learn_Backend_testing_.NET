using EmployeeManagement.API.Controllers;
using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
namespace EmployeeManagement.Tests;
public class EmployeeControllerTests
{
    private ILogger<EmployeesController> CreateLogger() => new LoggerFactory().CreateLogger<EmployeesController>();
    [Fact] public async Task GetAll_ReturnsOk() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.GetAllAsync()).ReturnsAsync(new List<EmployeeDto> { new() { Id = 1, Name = "Sakthi" } }); var c = new EmployeesController(mock.Object, CreateLogger()); var r = await c.GetAll(); var ok = Assert.IsType<OkObjectResult>(r); Assert.Single((List<EmployeeDto>)ok.Value!); mock.Verify(s => s.GetAllAsync(), Times.Once); }
    [Fact] public async Task GetById_Valid_ReturnsOk() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(new EmployeeDto { Id = 1, Name = "Sakthi" }); var c = new EmployeesController(mock.Object, CreateLogger()); var r = await c.GetById(1); var ok = Assert.IsType<OkObjectResult>(r); Assert.Equal("Sakthi", ((EmployeeDto)ok.Value!).Name); }
    [Fact] public async Task GetById_Invalid_ReturnsNotFound() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((EmployeeDto?)null); var c = new EmployeesController(mock.Object, CreateLogger()); Assert.IsType<NotFoundObjectResult>(await c.GetById(999)); }
    [Fact] public async Task GetById_Negative_ReturnsBadRequest() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.GetByIdAsync(It.Is<int>(id => id <= 0))).ThrowsAsync(new ArgumentException("Id must be positive")); var c = new EmployeesController(mock.Object, CreateLogger()); Assert.IsType<BadRequestObjectResult>(await c.GetById(-1)); }
    [Fact] public async Task Create_Valid_ReturnsCreated() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.AddAsync(It.IsAny<CreateEmployeeDto>())).ReturnsAsync((CreateEmployeeDto dto) => new EmployeeDto { Id = 10, Name = dto.Name }); var c = new EmployeesController(mock.Object, CreateLogger()); var r = await c.Create(new CreateEmployeeDto { Name = "New", Email = "new@test.com", Salary = 40000, Department = "IT" }); var created = Assert.IsType<CreatedAtActionResult>(r); Assert.Equal(10, ((EmployeeDto)created.Value!).Id); }
    [Fact] public async Task Create_Duplicate_ReturnsConflict() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.AddAsync(It.IsAny<CreateEmployeeDto>())).ThrowsAsync(new InvalidOperationException("Duplicate")); var c = new EmployeesController(mock.Object, CreateLogger()); Assert.IsType<ConflictObjectResult>(await c.Create(new CreateEmployeeDto { Name = "A", Email = "a@test.com", Salary = 1000, Department = "IT" })); }
    [Fact] public async Task Delete_Valid_ReturnsNoContent() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.DeleteAsync(1)).ReturnsAsync(true); var c = new EmployeesController(mock.Object, CreateLogger()); Assert.IsType<NoContentResult>(await c.Delete(1)); }
    [Fact] public async Task Delete_Invalid_ReturnsNotFound() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.DeleteAsync(It.IsAny<int>())).ReturnsAsync(false); var c = new EmployeesController(mock.Object, CreateLogger()); Assert.IsType<NotFoundObjectResult>(await c.Delete(999)); }
    [Fact] public async Task Update_Valid_ReturnsOk() { var mock = new Mock<IEmployeeService>(); mock.Setup(s => s.UpdateAsync(1, It.IsAny<UpdateEmployeeDto>())).ReturnsAsync(new EmployeeDto { Id = 1, Name = "Updated" }); var c = new EmployeesController(mock.Object, CreateLogger()); var r = await c.Update(1, new UpdateEmployeeDto { Name = "Updated", Email = "u@test.com", Salary = 1000, Department = "IT" }); var ok = Assert.IsType<OkObjectResult>(r); Assert.Equal("Updated", ((EmployeeDto)ok.Value!).Name); }
}
