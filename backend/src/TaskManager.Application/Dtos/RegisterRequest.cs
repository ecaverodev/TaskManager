namespace TaskManager.Application.Dtos;

public sealed record RegisterRequest(string Email, string FullName, string Password);
