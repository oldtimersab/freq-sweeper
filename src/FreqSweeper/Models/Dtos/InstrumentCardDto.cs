using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Dtos;

/// <summary>
/// View model for a single instrument card in the Instrument view.
/// Carries everything the card renders, including the permission flags that
/// drive the role-gated action buttons (hidden, not disabled, for users
/// without permission).
/// </summary>
public sealed record InstrumentCardDto
{
  public required Guid Id { get; init; }

  /// <summary>
  /// Card title, e.g. "RTB22 · #1" (instrument type + friendly name).
  /// </summary>
  public required string Title { get; init; }

  /// <summary>
  /// Monospace connection line, e.g. "Ethernet · 192.168.1.42:5025" or
  /// "USB · port 3".
  /// </summary>
  public required string ConnectionLine { get; init; }

  /// <summary>
  /// Optional second monospace line, e.g. "MAC A4:B1:C2:D3:E4:F5" or
  /// "SN RTB22-2024-0091".
  /// </summary>
  public string? IdentifierLine { get; init; }

  public required InstrumentStatus Status { get; init; }

  // ---- Busy only -------------------------------------------------------

  /// <summary>
  /// User name of the user holding the active session.
  /// </summary>
  public string? ActiveSessionUserName { get; init; }

  /// <summary>
  /// Human-readable operation label, e.g. "frequency sweep".
  /// </summary>
  public string? ActiveOperationLabel { get; init; }

  /// <summary>
  /// Progress of the active session in percent (0–100).
  /// </summary>
  public int ProgressPercentage { get; init; }

  // ---- Offline only ----------------------------------------------------

  /// <summary>
  /// Local time when the instrument was last reachable.
  /// </summary>
  public DateTime? LastOnlineAtLocal { get; init; }

  // ---- Permissions (role-gated buttons) --------------------------------

  /// <summary>
  /// May open a session on this instrument (all authenticated users for
  /// admin-configured instruments). False renders "Starta session" as the
  /// dashed disabled button (offline case in the mockup).
  /// </summary>
  public bool CanStartSession { get; init; }

  /// <summary>
  /// May abort the active session (session owner or admin). Controls the
  /// "Avbryt" button on busy cards.
  /// </summary>
  public bool CanAbortSession { get; init; }

  /// <summary>
  /// May manage the instrument configuration (admin). Controls the
  /// "Redigera" and "Radera" buttons, which are hidden entirely when false.
  /// </summary>
  public bool CanManage { get; init; }
}
