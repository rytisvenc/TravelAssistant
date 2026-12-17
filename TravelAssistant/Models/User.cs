namespace TravelAssistant.Models;

public sealed record PasswordHash(int Version, string Algorithm, int Iterations, string Salt, string Hash);

public sealed record User(Guid Id, string Username, UserRole Role, PasswordHash Password);

// Sesijoje laikomi tik naudotojo duomenys, be slaptažodžio maišos.
public sealed record UserSession(Guid Id, string Username, UserRole Role);
