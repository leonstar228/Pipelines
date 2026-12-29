using Microsoft.AspNetCore.Mvc;
using Pipelines.Dtos;
using Pipelines.Models;
using Pipelines.Services;

namespace Pipelines.Controllers;

public class HomeController(IncidentService service, RequestLog log) : Controller
{
    [HttpGet]
    public IActionResult Index([FromQuery] IncidentFilterDto filter) => View(service.GetAll(filter));

    [HttpGet]
    public IActionResult Create() => View(new CreateIncidentDto());

    [HttpPost]
    public IActionResult Create(CreateIncidentDto dto)
    {
        if (!Catalog.Categories.Contains(dto.Category))
            ModelState.TryAddModelError(nameof(dto.Category), "Виберіть категорію зі списку.");
        if (!Catalog.Priorities.ContainsKey(dto.Priority))
            ModelState.TryAddModelError(nameof(dto.Priority), "Виберіть пріоритет зі списку.");
        if (!ModelState.IsValid) return View(dto);
        var id = service.CreateIncident(dto);
        TempData["Message"] = $"Інцидент #{id:D4} створено.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Details(int id)
    {
        var incident = service.GetDetails(id);
        return incident == null ? NotFound() : View(new DetailsPage(incident, service.Employees));
    }

    [HttpPost]
    public IActionResult AssignIncident(AssignIncidentDto dto) =>
        Apply(dto.Id, () => service.AssignIncident(dto), "Виконавця призначено.");

    [HttpPost]
    public IActionResult UpdateStatus(UpdateStatusDto dto) =>
        Apply(dto.Id, () => service.UpdateIncident(dto), "Статус оновлено.");

    [HttpPost]
    public IActionResult CloseIncident(CloseIncidentDto dto) =>
        Apply(dto.Id, () => service.CloseIncident(dto), "Інцидент закрито.");

    private IActionResult Apply(int id, Func<ChangeResult> change, string message)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return InvalidDetails(id);
        }
        switch (change())
        {
            case ChangeResult.Missing:
                return NotFound();
            case ChangeResult.Closed:
                Response.StatusCode = StatusCodes.Status409Conflict;
                ModelState.AddModelError("", "Інцидент уже закрито. Змінити його неможливо.");
                return InvalidDetails(id);
            case ChangeResult.UnknownEmployee:
                Response.StatusCode = StatusCodes.Status400BadRequest;
                ModelState.AddModelError("", "Виберіть працівника з довідника.");
                return InvalidDetails(id);
            default:
                TempData["Message"] = message;
                return RedirectToAction(nameof(Details), new { id });
        }
    }

    private IActionResult InvalidDetails(int id)
    {
        var incident = service.GetDetails(id);
        return incident == null ? NotFound() : View(nameof(Details), new DetailsPage(incident, service.Employees));
    }

    [HttpGet]
    public IActionResult Employees() => View(service.GetEmployees());

    [HttpPost]
    public IActionResult AddEmployee(EmployeeDto dto)
    {
        if (ModelState.IsValid && service.AddEmployee(dto.Name))
        {
            TempData["Message"] = "Працівника додано.";
            return RedirectToAction(nameof(Employees));
        }
        if (ModelState.IsValid) ModelState.AddModelError("", "Перевірте ім’я. Можливо, працівник уже є в списку.");
        return View(nameof(Employees), service.GetEmployees());
    }

    [HttpGet]
    public async Task<IActionResult> Logs() => View(await log.ReadTodayAsync());

    [IgnoreAntiforgeryToken]
    public IActionResult Error()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View();
    }
}
