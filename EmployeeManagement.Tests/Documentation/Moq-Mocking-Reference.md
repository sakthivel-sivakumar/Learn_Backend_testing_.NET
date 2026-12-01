
# Moq – Mocking Reference

## 1. Introduction to Mocking

Mocking is a unit testing technique used to simulate the behavior of dependencies.

In Employee Management API, the EmployeesController depends on IEmployeeService.

Normally, the service communicates with the database. However, while testing the controller, we don't want to involve the actual service or database.

Moq allows us to create a simulated implementation of IEmployeeService.

### Why do we need mocking?

- To isolate the class being tested.
- To avoid database dependencies in unit tests.
- To control the behavior of dependencies.
- To simulate successful and failed responses.
- To make unit tests predictable.

## 2. Creating a Mock Object

Moq provides the Mock<T> class to create mock objects.

### Syntax

```csharp
var mock = new Mock<IEmployeeService>();
```

Here:

- Mock<T> creates a simulated implementation.
- IEmployeeService is the dependency being mocked.
- mock.Object provides the simulated implementation.

### Passing the Mock to the Controller

```csharp
var controller = new EmployeesController(
    mock.Object,
    CreateLogger()
);
```

The controller receives the mock service instead of the real EmployeeService.

## 3. Setup() Method

Setup() defines the behavior of a mocked method when it is called with matching arguments.

### Syntax

```csharp
mock.Setup(s => s.GetByIdAsync(1));
```

This configures the mock for a call to GetByIdAsync with employee ID 1.

### Setup() with ReturnsAsync()

```csharp
mock.Setup(s => s.GetByIdAsync(1))
    .ReturnsAsync(new EmployeeDto
    {
        Id = 1,
        Name = "Sakthi"
    });
```

Explanation:

- Setup() identifies the method call.
- GetByIdAsync(1) specifies the expected argument.
- ReturnsAsync() specifies the simulated asynchronous response.

When the controller requests employee ID 1, the mock returns the configured EmployeeDto.

## 4. Returns() vs ReturnsAsync()

Moq provides different methods depending on the return type of the mocked method.

### Returns()

Used for methods that return a synchronous value.

Example:

```csharp
mock.Setup(s => s.GetEmployeeCount())
    .Returns(10);
```

### ReturnsAsync()

Used for methods that return Task<T>.

Example:

```csharp
mock.Setup(s => s.GetByIdAsync(1))
    .ReturnsAsync(new EmployeeDto
    {
        Id = 1,
        Name = "Sakthi"
    });
```

| Method | Purpose |
|---|---|
| Returns() | Returns a synchronous value |
| ReturnsAsync() | Returns an asynchronous Task<T> result |

## 5. ThrowsAsync() Method

ThrowsAsync() configures a mocked asynchronous method to throw an exception.

This is useful when testing error-handling scenarios.

### Example

```csharp
mock.Setup(s => s.GetByIdAsync(1))
    .ThrowsAsync(
        new ArgumentException("Id must be positive")
    );
```

When GetByIdAsync(1) is called, the mock throws the configured exception.

The controller can catch this exception and return an appropriate HTTP response.

## 6. Practical Examples from EmployeeControllerTests

### Example 1 – Successful GetById

```csharp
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

    var controller = new EmployeesController(
        mock.Object,
        CreateLogger()
    );

    var result = await controller.GetById(1);

    var okResult = Assert.IsType<OkObjectResult>(result);

    Assert.Equal(
        "Sakthi",
        ((EmployeeDto)okResult.Value!).Name
    );
}
```

### Example 2 – Simulating an Exception

```csharp
[Fact]
public async Task GetById_Negative_ReturnsBadRequest()
{
    var mock = new Mock<IEmployeeService>();

    mock.Setup(s => s.GetByIdAsync(It.Is<int>(id => id <= 0)))
        .ThrowsAsync(
            new ArgumentException("Id must be positive")
        );

    var controller = new EmployeesController(
        mock.Object,
        CreateLogger()
    );

    var result = await controller.GetById(-1);

    Assert.IsType<BadRequestObjectResult>(result);
}
```

## 7. Key Takeaways

1. Mocking simulates dependencies during unit testing.
2. Mock<T> creates a mock object.
3. mock.Object provides the simulated dependency.
4. Setup() defines expected method behavior.
5. Returns() provides synchronous return values.
6. ReturnsAsync() provides asynchronous return values.
7. ThrowsAsync() simulates asynchronous exceptions.
8. Mocking helps test a controller independently of the actual service and database.

## 8. Topics Covered

- Mock Objects
- Mock<T>
- mock.Object
- Setup()
- Returns()
- ReturnsAsync()
- ThrowsAsync()



## 9. Argument Matchers in Moq

Argument matchers allow us to configure mock behavior based on method arguments.

### 9.1 It.IsAny<T>()

It.IsAny<T>() matches any argument of the specified type.

Example:

```csharp
mock.Setup(s => s.GetByIdAsync(It.IsAny<int>()))
    .ReturnsAsync((EmployeeDto?)null);
```

This setup matches any integer ID.

### 9.2 It.Is<T>()

It.Is<T>() matches arguments that satisfy a specified condition.

Example:

```csharp
mock.Setup(s => s.GetByIdAsync(It.Is<int>(id => id <= 0)))
    .ThrowsAsync(new ArgumentException("Id must be positive"));
```

This setup matches IDs less than or equal to zero.

### 9.3 Using the Matched Argument

```csharp
mock.Setup(s => s.GetByIdAsync(It.Is<int>(id => id > 0)))
    .ReturnsAsync((int id) => new EmployeeDto
    {
        Id = id,
        Name = "Sakthi"
    });
```

The matched ID is used to generate the response dynamically.

### 9.4 Practical Test

```csharp
[Fact]
public async Task GetById_PositiveId_ReturnsExpectedEmployee()
{
    var mock = new Mock<IEmployeeService>();

    mock.Setup(s => s.GetByIdAsync(It.Is<int>(id => id > 0)))
        .ReturnsAsync((int id) => new EmployeeDto
        {
            Id = id,
            Name = "Sakthi"
        });

    var controller = new EmployeesController(mock.Object, CreateLogger());

    var result = await controller.GetById(25);

    var okResult = Assert.IsType<OkObjectResult>(result);
    var employee = Assert.IsType<EmployeeDto>(okResult.Value);

    Assert.Equal(25, employee.Id);
}
```

### 9.5 Difference

| Method | Purpose |
|---|---|
| It.IsAny<T>() | Matches any argument of type T |
| It.Is<T>() | Matches arguments satisfying a condition |

### Key Takeaways

- Use It.IsAny<T>() when the exact argument does not matter.
- Use It.Is<T>() when matching requires a condition.
- Matched arguments can be used to generate dynamic mock responses.
