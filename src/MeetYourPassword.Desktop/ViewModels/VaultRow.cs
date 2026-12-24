using CommunityToolkit.Mvvm.ComponentModel;
using MeetYourPassword.Application.Dtos;

namespace MeetYourPassword.Desktop.ViewModels;

/// <summary>A line of the password list: a folder or a password.</summary>
public abstract partial class VaultRow : ObservableObject
{
    /// <summary>Whether dropping the dragged password now would put it here. Only folders are marked.</summary>
    [ObservableProperty]
    public partial bool IsDropTarget { get; set; }

    public abstract Guid Id { get; }

    public abstract string Name { get; }

    /// <summary>What a screen reader says.</summary>
    public abstract string AccessibleName { get; }
}

public sealed partial class EntryRow(PasswordEntryDto entry) : VaultRow
{
    [ObservableProperty]
    public partial bool IsDragged { get; set; }

    public PasswordEntryDto Entry { get; } = entry;

    public override Guid Id => Entry.Id;

    public override string Name => Entry.Description;

    public override string AccessibleName => Entry.Description;

    public bool IsInFolder => Entry.FolderId is not null;
}

/// <param name="entries">The passwords to show in the folder. A search can leave some out.</param>
public sealed partial class FolderRow(FolderDto folder, IReadOnlyList<PasswordEntryDto> entries, bool isExpanded) : VaultRow
{
    public FolderDto Folder { get; } = folder;

    public IReadOnlyList<PasswordEntryDto> Entries { get; } = entries;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    public partial bool IsExpanded { get; set; } = isExpanded;

    public override Guid Id => Folder.Id;

    public override string Name => Folder.Name;

    public override string AccessibleName =>
        $"Pasta {Folder.Name}, {CountText(Entries.Count)}, {(IsExpanded ? "aberta" : "fechada")}";

    public static string CountText(int count) => count switch
    {
        0 => "nenhuma senha",
        1 => "1 senha",
        _ => $"{count} senhas",
    };
}
