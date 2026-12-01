using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EmployeeManagement.API.Controllers;
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _service;
    private readonly ILogger<EmployeesController> _logger;
    public EmployeesController(IEmployeeService service, ILogger<EmployeesController> logger) { _service = service; _logger = logger; }
    [HttpGet] public async Task<IActionResult> GetAll() { var result = await _service.GetAllAsync(); return Ok(result); }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        try { var result = await _service.GetByIdAsync(id); if (result == null) return NotFound($"Employee with Id {id} not found"); return Ok(result); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try { var created = await _service.AddAsync(dto); return CreatedAtAction(nameof(GetById), new { id = created.Id }, created); }
        catch (InvalidOperationException ex) { return Conflict(ex.Message); }
        catch (ArgumentOutOfRangeException ex) { return BadRequest(ex.Message); }
        catch (Exception ex) { _logger.LogError(ex, "Error creating employee"); return StatusCode(500, "Internal server error"); }
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateEmployeeDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try { var updated = await _service.UpdateAsync(id, dto); if (updated == null) return NotFound($"Employee {id} not found"); return Ok(updated); }
        catch (InvalidOperationException ex) { return Conflict(ex.Message); }
        catch (Exception ex) { _logger.LogError(ex, "Error updating employee {Id}", id); return StatusCode(500, "Internal server error"); }
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteAsync(id);
        if (!deleted) return NotFound($"Employee {id} not found");
        return NoContent();
    }
}
