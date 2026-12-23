namespace MeetYourPassword.Application.Dtos;

/// <summary>A readable note about a key, not linked to any password.</summary>
public sealed record TipDto(Guid Id, string Description, string Text);
