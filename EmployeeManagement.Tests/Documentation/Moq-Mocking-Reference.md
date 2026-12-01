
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



## 10. Verification in Moq

Verification in Moq is used to check whether a mocked method was called during test execution.

While assertions check the output of a method, verification checks interactions between the class under test and its dependencies.

### 10.1 Why Do We Need Verification?

Consider an EmployeesController that depends on IEmployeeService.

When GetAll() is called, we expect the controller to invoke GetAllAsync() on the service.

Checking only the HTTP response does not guarantee that the service method was actually called.

Moq verification helps ensure that the expected dependency interactions take place.

### 10.2 Verify() Method

Verify() checks whether a particular method was invoked on a mock object.

Syntax:

```csharp
mock.Verify(
    s => s.GetAllAsync(),
    Times.Once
);
```

Explanation:

- Verify() checks the method invocation.
- s => s.GetAllAsync() identifies the method.
- Times.Once specifies the expected invocation count.

### 10.3 Times.Once

Times.Once verifies that a method was called exactly one time.

Example:

```csharp
[Fact]
public async Task GetAll_CallsServiceExactlyOnce()
{
    var mock = new Mock<IEmployeeService>();

    mock.Setup(s => s.GetAllAsync())
        .ReturnsAsync(new List<EmployeeDto>());

    var controller = new EmployeesController(
        mock.Object,
        CreateLogger()
    );

    await controller.GetAll();

    mock.Verify(
        s => s.GetAllAsync(),
        Times.Once
    );
}
```

This test verifies that GetAllAsync() is called exactly once when the controller's GetAll() method executes.

### 10.4 Times.Never

Times.Never verifies that a method was not called at all.

Example:

```csharp
[Fact]
public async Task GetById_Invalid_DoesNotCallDelete()
{
    var mock = new Mock<IEmployeeService>();

    mock.Setup(s => s.GetByIdAsync(999))
        .ReturnsAsync((EmployeeDto?)null);

    var controller = new EmployeesController(
        mock.Object,
        CreateLogger()
    );

    var result = await controller.GetById(999);

    Assert.IsType<NotFoundObjectResult>(result);

    mock.Verify(
        s => s.DeleteAsync(It.IsAny<int>()),
        Times.Never
    );
}
```

This test verifies that:

- The requested employee is not found.
- The controller returns NotFound.
- DeleteAsync() is never called.

### 10.5 Times.Exactly()

Times.Exactly(n) verifies that a method was called a specific number of times.

Example:

```csharp
[Fact]
public async Task GetAll_CallsServiceExactlyTwice()
{
    var mock = new Mock<IEmployeeService>();

    mock.Setup(s => s.GetAllAsync())
        .ReturnsAsync(new List<EmployeeDto>());

    var controller = new EmployeesController(
        mock.Object,
        CreateLogger()
    );

    await controller.GetAll();
    await controller.GetAll();

    mock.Verify(
        s => s.GetAllAsync(),
        Times.Exactly(2)
    );
}
```

This test verifies that GetAllAsync() was invoked exactly twice.

### 10.6 Common Verification Options

| Verification | Purpose |
|---|---|
| Times.Once | Method must be called exactly once |
| Times.Never | Method must not be called |
| Times.Exactly(n) | Method must be called exactly n times |
| Times.AtLeastOnce | Method must be called one or more times |
| Times.AtMost(n) | Method must not be called more than n times |
| Times.Between(min, max, Range.Inclusive) | Method must be called within the specified range |

### 10.7 Assertions vs Verification

| Assertions | Verification |
|---|---|
| Checks the result of an operation | Checks interactions with dependencies |
| Example: Assert.IsType<OkObjectResult>() | Example: mock.Verify(...) |
| Validates returned values | Validates method invocations |

### Key Takeaways

1. Verify() checks whether a mocked method was called.
2. Times.Once ensures exactly one invocation.
3. Times.Never ensures zero invocations.
4. Times.Exactly(n) checks a specific invocation count.
5. Verification is useful when dependency interaction is part of the expected behavior.
6. Verification is not required in every unit test; use it when the interaction matters.



## 11. Callback(), Argument Capture and VerifyNoOtherCalls()

### 11.1 Callback()

Callback() allows us to execute additional logic whenever a mocked method is invoked.

It is commonly used to capture method arguments and inspect the values passed by the application.

**Syntax:**

```csharp
mock.Setup(x => x.Method(It.IsAny<T>()))
    .Callback<T>(argument =>
    {
        // Additional logic
    });
```

### 11.2 Argument Capture

Argument capture allows us to store the actual object passed to a mocked dependency and verify its properties.

**Example – Capture Employee Details**

```csharp
[Fact]
public async Task Create_CapturesEmployeeDetails()
{
    // Arrange
    CreateEmployeeDto? capturedEmployee = null;

    var mock = new Mock<IEmployeeService>();

    mock.Setup(s => s.AddAsync(It.IsAny<CreateEmployeeDto>()))
        .Callback<CreateEmployeeDto>(
            dto => capturedEmployee = dto
        )
        .ReturnsAsync((CreateEmployeeDto dto) =>
            new EmployeeDto
            {
                Id = 10,
                Name = dto.Name
            });

    var controller = new EmployeesController(
        mock.Object,
        CreateLogger()
    );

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
```

**Execution Flow:**

1. Declare a variable to capture the employee DTO.
2. Configure the mocked AddAsync() method.
3. Callback() captures the actual DTO passed to AddAsync().
4. The controller invokes the service method.
5. Verify the captured employee details using assertions.

### 11.3 VerifyNoOtherCalls()

VerifyNoOtherCalls() checks whether any additional unverified method invocations occurred on the mock.

**Example:**

```csharp
[Fact]
public async Task GetAll_VerifiesNoUnexpectedCalls()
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

    mock.VerifyNoOtherCalls();
}
```

**How it works:**

1. The controller invokes GetAllAsync().
2. Verify() confirms that GetAllAsync() was called exactly once.
3. VerifyNoOtherCalls() checks for any other unverified invocations.
4. If an unexpected or unverified invocation exists, Moq throws a MockException.

**Important Points:**

- Verify expected method calls before using VerifyNoOtherCalls().
- Setup() alone does not count as a method invocation.
- Use VerifyNoOtherCalls() when all interactions with a mock are known and expected.
- It makes tests stricter, so use it carefully.

### 11.4 Key Takeaways

| Concept | Purpose |
|---|---|
| Callback() | Executes additional logic when a mocked method is called |
| Argument Capture | Captures and inspects actual method arguments |
| VerifyNoOtherCalls() | Detects unexpected or unverified mock invocations |

### Topics Covered

- Callback()
- Callback<T>()
- Argument Capture
- VerifyNoOtherCalls()



## 12. Strict Mocking and Exception Scenarios

### 12.1 MockBehavior

Moq provides different mock behaviors to control how unconfigured method calls are handled.

| Mock Behavior | Description |
|---|---|
| MockBehavior.Loose | Unconfigured method calls return default values |
| MockBehavior.Strict | Unconfigured method calls throw MockException |

By default, Moq uses MockBehavior.Loose.

### 12.2 Creating a Strict Mock

**Syntax:**

```csharp
var mock = new Mock<IEmployeeService>(MockBehavior.Strict);
```

A strict mock requires every invoked method to have an explicit setup.

If an unconfigured method is called, Moq throws a MockException.

### 12.3 Practical Example – Strict Mock

```csharp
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
```

**Explanation:**

1. Create a mock using MockBehavior.Strict.
2. Configure GetAllAsync().
3. Invoke the controller action.
4. The configured method executes successfully.
5. Any other unconfigured method invocation throws MockException.

### 12.4 Exception Scenarios with Strict Mock

Strict mocks can also be configured to throw specific exceptions.

**Example – Service Throws ArgumentException**

```csharp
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
```

This test verifies that the service exception is handled by the controller and converted into a BadRequest response.

### 12.5 When Should We Use Strict Mocking?

- When unexpected dependency calls must be detected.
- When all expected interactions are known.
- When testing important service interactions.
- When strict control over mock behavior is required.

**Important Considerations:**

- Every invoked method must have a matching setup.
- Strict mocks throw MockException for unconfigured calls.
- Use strict mocking selectively because excessive strictness can make tests brittle.
- Loose mocking is generally more flexible for tests where all interactions do not need to be specified.

### 12.6 Key Takeaways

| Concept | Purpose |
|---|---|
| MockBehavior.Loose | Allows unconfigured calls with default return values |
| MockBehavior.Strict | Throws an exception for unconfigured calls |
| ThrowsAsync() | Simulates exceptions from asynchronous methods |
| MockException | Exception raised by Moq for unexpected strict-mock calls |
| VerifyNoOtherCalls() | Checks for unverified mock invocations |

### Topics Covered

- MockBehavior.Loose
- MockBehavior.Strict
- Strict Mock Creation
- Unexpected Method Calls
- Exception Scenarios
- MockException

