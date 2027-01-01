using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Access.Queries.ListZones;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

/// <summary>What the pages that add and edit a camera share.</summary>
public abstract class CameraFormModel(ISender sender) : PageModel
{
    protected ISender Sender { get; } = sender;

    public IReadOnlyList<ZoneDto> Zones { get; private set; } = [];

    [BindProperty]
    public CameraInput Input { get; set; } = new();

    /// <summary>Whether the camera is being added: it has no source to keep.</summary>
    public abstract bool IsNew { get; }

    public virtual MapPickerModel MapPicker => MapPickerFor([]);

    protected MapPickerModel MapPickerFor(IEnumerable<(double? Latitude, double? Longitude)> others) => MapPickerModel.For(
        "Input_Latitude",
        "Input_Longitude",
        CoordinateInput.TryParse(Input.Latitude, out var lat) ? lat : null,
        CoordinateInput.TryParse(Input.Longitude, out var lon) ? lon : null,
        others);

    protected async Task LoadZonesAsync(CancellationToken cancellationToken)
    {
        if (User.IsAccessControl())
        {
            Zones = await Sender.Send(new ListZonesQuery(), cancellationToken);
        }
    }

    /// <summary>Reads the position and builds the address. Problems are added to the model state.</summary>
    protected (string? Address, double? Latitude, double? Longitude) ReadInput()
    {
        var validPosition = CoordinateInput.TryParse(Input.Latitude, out var latitude)
            & CoordinateInput.TryParse(Input.Longitude, out var longitude);
        if (!validPosition)
        {
            ModelState.AddModelError(string.Empty, "The position on the map is not valid. Pick it again.");
        }

        // A network camera gets its URL from the separate fields; the others have one address.
        var address = string.IsNullOrWhiteSpace(Input.Address) ? null : Input.Address;
        if (Input.Kind is CameraKind.Rtsp or CameraKind.HttpStream
            && !CameraSourceInput.TryBuildUrl(Input.Kind, Input.Host, Input.Port, Input.Path, Input.UserName, Input.Password, out address, out var sourceError))
        {
            ModelState.AddModelError(string.Empty, IsNew && string.IsNullOrWhiteSpace(Input.Host) ? "Enter the IP address of the camera." : sourceError!);
        }
        else if (IsNew && address is null)
        {
            var network = Input.Kind is CameraKind.Rtsp or CameraKind.HttpStream;
            ModelState.AddModelError(string.Empty, network ? "Enter the IP address of the camera." : "Enter the device number or the file path.");
        }

        return (address, latitude, longitude);
    }
}
