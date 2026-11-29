using HydrantManager.Domain.Enums;

namespace HydrantManager.Application.Features.Hydrants.Dtos;

public sealed record HydrantMapPointDto(
    Guid Id,
    string Number,
    HydrantType Type,
    HydrantStatus Status,
    decimal Latitude,
    decimal Longitude,
    string? Street,
    string? LocationHint,
    bool AssignedToCurrentUserToday);
