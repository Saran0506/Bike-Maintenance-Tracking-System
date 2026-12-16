namespace BikeMaintenance.DTOs;

public record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string? PhoneNumber
);

public record LoginRequest(
    string Email,
    string Password
);

public record AuthResponse(
    string Token,
    DateTime ExpiresAt,
    UserProfileResponse User
);

public record UserProfileResponse(
    string Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string? Specialization,
    IList<string> Roles,
    DateTime CreatedAt
);

public record UpdateProfileRequest(
    string FullName,
    string? PhoneNumber,
    string? Specialization
);

public record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    string Role,
    string? PhoneNumber,
    string? Specialization
);

public record UpdateUserRoleRequest(
    string Role
);
