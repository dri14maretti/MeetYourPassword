using MeetYourPassword.Application.Dtos;

namespace MeetYourPassword.Desktop.ViewModels;

/// <summary>An option of the folder field. A null id means no folder.</summary>
public sealed record FolderChoice(Guid? Id, string Name)
{
    public static IReadOnlyList<FolderChoice> ListFor(IEnumerable<FolderDto> folders) =>
        [new(null, "Nenhuma pasta"), .. folders.Select(folder => new FolderChoice(folder.Id, folder.Name))];

    // Shown in the field and read by screen readers.
    public override string ToString() => Name;
}
