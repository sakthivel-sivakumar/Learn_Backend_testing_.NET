
using EmployeeManagement.API.Controllers;
using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeManagement.Tests;

public class EmployeeControllerTests
{
    private ILogger<EmployeesController> CreateLogger() =>
        new LoggerFactory().CreateLogger<EmployeesController>();

    [Fact]
    public async Task GetAll_ReturnsOk()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetAllAsync())
            .ReturnsAsync(new List<EmployeeDto>
            {
                new() { Id = 1, Name = "Sakthi" }
            });

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.GetAll();

        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Single((List<EmployeeDto>)okResult.Value!);

        mock.Verify(s => s.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetById_Valid_ReturnsOk()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetByIdAsync(1))
            .ReturnsAsync(new EmployeeDto
            {
                Id = 1,
                Name = "Sakthi"
            });

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.GetById(1);

        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal("Sakthi", ((EmployeeDto)okResult.Value!).Name);
    }

    [Fact]
    public async Task GetById_Invalid_ReturnsNotFound()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync((EmployeeDto?)null);

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.GetById(999);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task GetById_Negative_ReturnsBadRequest()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetByIdAsync(It.Is<int>(id => id <= 0)))
            .ThrowsAsync(new ArgumentException("Id must be positive"));

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.GetById(-1);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Create_Valid_ReturnsCreated()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.AddAsync(It.IsAny<CreateEmployeeDto>()))
            .ReturnsAsync((CreateEmployeeDto dto) => new EmployeeDto
            {
                Id = 10,
                Name = dto.Name
            });

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.Create(new CreateEmployeeDto
        {
            Name = "New",
            Email = "new@test.com",
            Salary = 40000,
            Department = "IT"
        });

        var createdResult = Assert.IsType<CreatedAtActionResult>(result);

        Assert.Equal(10, ((EmployeeDto)createdResult.Value!).Id);
    }

    [Fact]
    public async Task Create_Duplicate_ReturnsConflict()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.AddAsync(It.IsAny<CreateEmployeeDto>()))
            .ThrowsAsync(new InvalidOperationException("Duplicate"));

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.Create(new CreateEmployeeDto
        {
            Name = "A",
            Email = "a@test.com",
            Salary = 1000,
            Department = "IT"
        });

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Delete_Valid_ReturnsNoContent()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.DeleteAsync(1))
            .ReturnsAsync(true);

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.Delete(1);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_Invalid_ReturnsNotFound()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.DeleteAsync(It.IsAny<int>()))
            .ReturnsAsync(false);

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.Delete(999);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Update_Valid_ReturnsOk()
    {
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.UpdateAsync(1, It.IsAny<UpdateEmployeeDto>()))
            .ReturnsAsync(new EmployeeDto
            {
                Id = 1,
                Name = "Updated"
            });

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var result = await controller.Update(1, new UpdateEmployeeDto
        {
            Name = "Updated",
            Email = "u@test.com",
            Salary = 1000,
            Department = "IT"
        });

        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal("Updated", ((EmployeeDto)okResult.Value!).Name);
    }

    [Fact]
    public async Task GetById_PositiveId_ReturnsExpectedEmployee()
    {
        // Arrange
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetByIdAsync(It.Is<int>(id => id > 0)))
            .ReturnsAsync((int id) => new EmployeeDto
            {
                Id = id,
                Name = "Sakthi"
            });

        var controller = new EmployeesController(mock.Object, CreateLogger());

        // Act
        var result = await controller.GetById(25);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var employee = Assert.IsType<EmployeeDto>(okResult.Value);

        Assert.Equal(25, employee.Id);
    }

    [Fact]
    public async Task GetAll_CallsServiceExactlyOnce()
    {
        // Arrange
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetAllAsync())
            .ReturnsAsync(new List<EmployeeDto>());

        var controller = new EmployeesController(
            mock.Object,
            CreateLogger()
        );

        // Act
        await controller.GetAll();

        // Assert
        mock.Verify(
            s => s.GetAllAsync(),
            Times.Once
        );
    }

    [Fact]
    public async Task GetById_Invalid_DoesNotCallDelete()
    {
        // Arrange
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetByIdAsync(999))
            .ReturnsAsync((EmployeeDto?)null);

        var controller = new EmployeesController(
            mock.Object,
            CreateLogger()
        );

        // Act
        var result = await controller.GetById(999);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result);

        mock.Verify(
            s => s.DeleteAsync(It.IsAny<int>()),
            Times.Never
        );
    }

    [Fact]
    public async Task Create_CapturesEmployeeDetails()
    {
        // Arrange
        CreateEmployeeDto? capturedEmployee = null;

        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.AddAsync(It.IsAny<CreateEmployeeDto>()))
            .Callback<CreateEmployeeDto>(dto => capturedEmployee = dto)
            .ReturnsAsync((CreateEmployeeDto dto) => new EmployeeDto
            {
                Id = 10,
                Name = dto.Name
            });

        var controller = new EmployeesController(mock.Object, CreateLogger());

        var request = new CreateEmployeeDto
        {
            Name = "Sakthi",
            Email = "sakthi@test.com",
            Salary = 40000,
            Department = "IT"
        };

        // Act
        await controller.Create(request);

        // Assert
        Assert.NotNull(capturedEmployee);
        Assert.Equal("Sakthi", capturedEmployee.Name);
        Assert.Equal("IT", capturedEmployee.Department);
    }

    [Fact]
    public async Task GetAll_VerifiesNoUnexpectedCalls()
    {
        // Arrange
        var mock = new Mock<IEmployeeService>();

        mock.Setup(s => s.GetAllAsync())
            .ReturnsAsync(new List<EmployeeDto>());

        var controller = new EmployeesController(mock.Object, CreateLogger());

        // Act
        await controller.GetAll();

        // Assert
        mock.Verify(s => s.GetAllAsync(), Times.Once);

        mock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAll_WithStrictMock_ReturnsOk()
    {
        // Arrange
        var mock = new Mock<IEmployeeService>(MockBehavior.Strict);

        mock.Setup(s => s.GetAllAsync())
            .ReturnsAsync(new List<EmployeeDto>());

        var controller = new EmployeesController(
            mock.Object,
            CreateLogger()
        );

        // Act
        var result = await controller.GetAll();

        // Assert
        Assert.IsType<OkObjectResult>(result);

        mock.Verify(s => s.GetAllAsync(), Times.Once);
        mock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetById_ServiceThrowsException_ReturnsBadRequest()
    {
        // Arrange
        var mock = new Mock<IEmployeeService>(MockBehavior.Strict);

        mock.Setup(s => s.GetByIdAsync(-1))
            .ThrowsAsync(
                new ArgumentException("Id must be positive")
            );

        var controller = new EmployeesController(
            mock.Object,
            CreateLogger()
        );

        // Act
        var result = await controller.GetById(-1);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);

        mock.Verify(s => s.GetByIdAsync(-1), Times.Once);
        mock.VerifyNoOtherCalls();
    }
}
