using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Access.Commands.CreateZone;
using PersonIdentificationSystem.Application.Access.Commands.DeleteZone;
using PersonIdentificationSystem.Application.Access.Queries.ListZones;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Presentation.Pages.Zones;

public sealed class IndexModel(ISender sender) : PageModel
{
    [BindProperty]
    public NewZoneInput NewZone { get; set; } = new();

    public IReadOnlyList<ZoneDto> Zones { get; private set; } = [];

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public Task OnGetAsync(CancellationToken cancellationToken) => LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await sender.Send(new CreateZoneCommand(NewZone.Name, NewZone.Kind, NewZone.ParentZoneId), cancellationToken);
                SuccessMessage = $"\"{NewZone.Name.Trim()}\" was added.";
                return RedirectToPage();
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await sender.Send(new DeleteZoneCommand(id), cancellationToken);
            SuccessMessage = "Zone removed.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }

        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken cancellationToken) =>
        Zones = await sender.Send(new ListZonesQuery(), cancellationToken);

    public sealed class NewZoneInput
    {
        [Required, StringLength(Zone.MaxName)]
        public string Name { get; set; } = string.Empty;

        public ZoneKind Kind { get; set; } = ZoneKind.Building;

        [Display(Name = "Part of")]
        public Guid? ParentZoneId { get; set; }
    }
}
