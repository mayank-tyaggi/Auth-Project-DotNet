using Auth.Common.Enums;

namespace Auth.Utilities.Models;

/// <summary>
/// Minimal data the JWT service needs to mint a token. Decouples Utilities
/// from any higher-layer model (entity / dto / bo).
/// </summary>
public record TokenSubject(int UserId, string UserName, string Email, UserRole Role);

public record TokenResult(string Token, DateTime ExpiresAt);
