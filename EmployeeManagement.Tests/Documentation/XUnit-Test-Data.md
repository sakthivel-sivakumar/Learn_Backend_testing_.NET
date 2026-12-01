\# xUnit Test Attributes and Data Sources



\## 1. \[Fact]

Used for a single test scenario with fixed inputs.



Example:

\[Fact]

public void GetEmployee\_ReturnsEmployee()

{

&#x20;   Assert.NotNull(employee);

}



\## 2. \[Theory]

Used when the same test logic needs to execute with different inputs.



\## 3. \[InlineData]

Provides test data directly through attributes.



\[Theory]

\[InlineData(-100)]

\[InlineData(2000000)]

public void ValidateSalary(decimal salary)

{

&#x20;   // Test logic

}



\## 4. \[MemberData]

Provides test data through a static property, field or method.



\[Theory]

\[MemberData(nameof(InvalidSalaries))]

public void ValidateSalary(decimal salary)

{

&#x20;   // Test logic

}



\## 5. \[ClassData]

Provides test data through a separate class implementing IEnumerable<object\[]>.



\[Theory]

\[ClassData(typeof(InvalidSalaryData))]

public void ValidateSalary(decimal salary)

{

&#x20;   // Test logic

}



\## Comparison



| Attribute | Purpose |

|---|---|

| Fact | Single fixed test scenario |

| Theory | Parameterized test |

| InlineData | Data directly in the attribute |

| MemberData | Data from a static member |

| ClassData | Data from a separate class |



\## Best Practices



\- Use Fact for independent test scenarios.

\- Use Theory for multiple inputs with common test logic.

\- Use InlineData for simple test data.

\- Use MemberData for reusable test data.

\- Use ClassData for complex or larger datasets.

\- Avoid duplicating tests unnecessarily.

