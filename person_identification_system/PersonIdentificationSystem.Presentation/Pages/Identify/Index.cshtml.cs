using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Common.Exceptions;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Application.Identification;
using PersonIdentificationSystem.Application.Identification.Commands.IdentifyPerson;

namespace PersonIdentificationSystem.Presentation.Pages.Identify;

public sealed class IndexModel(ISender sender) : PageModel
{
    public IdentificationResultDto? Result { get; private set; }

    public string? ErrorMessage { get; private set; }

    public void OnGet()
    {
    }

    public async Task OnPostAsync(IFormFile? photo, CancellationToken cancellationToken)
    {
        if (photo is null || photo.Length == 0)
        {
            ErrorMessage = "Choose a photo to identify.";
            return;
        }

        try
        {
            await using var stream = photo.OpenReadStream();
            Result = await sender.Send(new IdentifyPersonCommand(stream), cancellationToken);
        }
        catch (RecognitionUnavailableException)
        {
            ErrorMessage = "The recognition service is not answering. Try again in a moment.";
        }
        catch (FaceNotDetectedException)
        {
            ErrorMessage = "No face could be detected in that photo. Try a clearer, front-facing shot.";
        }
    }
}
