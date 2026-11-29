using System.Globalization;
using HydrantManager.Application.Common.Concurrency;
using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Mappings;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.ValueObjects;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Hydrants.Commands;

public sealed class UpdateHydrantCommandHandler(
    IApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUser,
    IConcurrencyNotificationService concurrencyNotificationService,
    HydrantMapper mapper)
    : ICommandHandler<UpdateHydrantCommand, Result<HydrantDto>>
{
    public async ValueTask<Result<HydrantDto>> Handle(
        UpdateHydrantCommand command,
        CancellationToken cancellationToken)
    {
        var hydrant = await dbContext.Hydrants
            .FirstOrDefaultAsync(h => h.Id == command.Id, cancellationToken);

        if (hydrant is null)
        {
            return Result.Failure<HydrantDto>(
                Error.NotFound("Hydrant.NotFound", $"Hydrant '{command.Id}' was not found."));
        }

        var currentVersionBase64 = hydrant.RowVersion is { Length: > 0 }
            ? Convert.ToBase64String(hydrant.RowVersion)
            : string.Empty;

        var incomingNumber = HydrantNumber.Create(command.Number);
        if (incomingNumber.IsFailure)
        {
            return Result.Failure<HydrantDto>(incomingNumber.Error);
        }

        var incomingLocation = GeoLocation.Create(command.Latitude, command.Longitude);
        if (incomingLocation.IsFailure)
        {
            return Result.Failure<HydrantDto>(incomingLocation.Error);
        }

        var targetNumber = incomingNumber.Value;
        var targetType = command.Type;
        var targetStatus = command.Status;
        var targetLatitude = incomingLocation.Value.Latitude;
        var targetLongitude = incomingLocation.Value.Longitude;
        var targetDiameter = command.NominalDiameterMm;
        var targetFlowRate = command.FlowRateLitersPerMin;
        var targetStreet = command.Street?.Trim();
        var targetHint = command.LocationHint?.Trim();
        var targetNotes = command.Notes?.Trim();

        var versionMismatch = !string.IsNullOrEmpty(currentVersionBase64)
            && !string.Equals(currentVersionBase64, command.ExpectedRowVersion, StringComparison.Ordinal);

        if (versionMismatch && !command.ForceOverwrite)
        {
            var mergeOutcome = TryResolveThreeWayMerge(command, hydrant, currentVersionBase64);
            if (mergeOutcome.Conflict is not null)
            {
                return Result.Failure<HydrantDto>(Error.Concurrency(
                    "Hydrant.ConcurrencyConflict",
                    "The hydrant was modified by another user. Please review and merge the conflicting fields.",
                    mergeOutcome.Conflict));
            }

            var mergedNumber = HydrantNumber.Create(mergeOutcome.Number);
            if (mergedNumber.IsFailure)
            {
                return Result.Failure<HydrantDto>(mergedNumber.Error);
            }

            targetNumber = mergedNumber.Value;
            targetType = mergeOutcome.Type;
            targetStatus = mergeOutcome.Status;
            targetLatitude = mergeOutcome.Latitude;
            targetLongitude = mergeOutcome.Longitude;
            targetDiameter = mergeOutcome.NominalDiameterMm;
            targetFlowRate = mergeOutcome.FlowRateLitersPerMin;
            targetStreet = mergeOutcome.Street;
            targetHint = mergeOutcome.LocationHint;
            targetNotes = mergeOutcome.Notes;
        }

        var duplicateNumber = await dbContext.Hydrants
            .AsNoTracking()
            .AnyAsync(h => h.Id != hydrant.Id && h.Number == targetNumber, cancellationToken);

        if (duplicateNumber)
        {
            return Result.Failure<HydrantDto>(Error.Conflict(
                "Hydrant.DuplicateNumber",
                $"Another hydrant with number '{targetNumber.Value}' already exists."));
        }

        var targetLocationResult = GeoLocation.Create(targetLatitude, targetLongitude);
        if (targetLocationResult.IsFailure)
        {
            return Result.Failure<HydrantDto>(targetLocationResult.Error);
        }

        var updateResult = hydrant.UpdateDetails(
            targetNumber,
            targetType,
            targetStatus,
            targetLocationResult.Value,
            targetDiameter,
            targetFlowRate,
            targetStreet,
            targetHint,
            targetNotes,
            dateTimeProvider.UtcNow);

        if (updateResult.IsFailure)
        {
            return Result.Failure<HydrantDto>(updateResult.Error);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            var latestRowVersion = hydrant.RowVersion is { Length: > 0 }
                ? Convert.ToBase64String(hydrant.RowVersion)
                : string.Empty;

            return Result.Failure<HydrantDto>(Error.Concurrency(
                "Hydrant.ConcurrencyConflict",
                "The hydrant was modified concurrently while saving. Please reload and merge.",
                new ConcurrencyConflict(hydrant.Id, latestRowVersion, [])));
        }

        await concurrencyNotificationService.NotifyHydrantUpdatedAsync(
            hydrant.Id,
            currentUser.UserName ?? "Unknown",
            cancellationToken);

        return Result.Success(mapper.ToDto(hydrant));
    }

    private static ThreeWayHydrantMergeResult TryResolveThreeWayMerge(
        UpdateHydrantCommand command,
        Hydrant dbHydrant,
        string currentVersionBase64)
    {
        if (command.BaseSnapshot is null)
        {
            var directConflicts = new List<FieldConflict>();
            AddIfDifferent(directConflicts, nameof(command.Number), command.Number.Trim().ToUpperInvariant(), dbHydrant.Number.Value);
            AddIfDifferent(directConflicts, nameof(command.Type), command.Type.ToString(), dbHydrant.Type.ToString());
            AddIfDifferent(directConflicts, nameof(command.Status), command.Status.ToString(), dbHydrant.Status.ToString());
            AddIfDifferent(
                directConflicts,
                nameof(command.Latitude),
                decimal.Round(command.Latitude, 6).ToString(CultureInfo.InvariantCulture),
                dbHydrant.Location.Latitude.ToString(CultureInfo.InvariantCulture));
            AddIfDifferent(
                directConflicts,
                nameof(command.Longitude),
                decimal.Round(command.Longitude, 6).ToString(CultureInfo.InvariantCulture),
                dbHydrant.Location.Longitude.ToString(CultureInfo.InvariantCulture));
            AddIfDifferent(directConflicts, nameof(command.Street), command.Street?.Trim(), dbHydrant.Street);
            AddIfDifferent(directConflicts, nameof(command.LocationHint), command.LocationHint?.Trim(), dbHydrant.LocationHint);
            AddIfDifferent(directConflicts, nameof(command.Notes), command.Notes?.Trim(), dbHydrant.Notes);

            return new ThreeWayHydrantMergeResult(
                new ConcurrencyConflict(dbHydrant.Id, currentVersionBase64, directConflicts),
                dbHydrant.Number.Value,
                dbHydrant.Type,
                dbHydrant.Status,
                dbHydrant.Location.Latitude,
                dbHydrant.Location.Longitude,
                dbHydrant.NominalDiameterMm,
                dbHydrant.FlowRateLitersPerMin,
                dbHydrant.Street,
                dbHydrant.LocationHint,
                dbHydrant.Notes);
        }

        var b = command.BaseSnapshot;
        var conflicts = new List<FieldConflict>();

        var numberRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<string>(
            nameof(command.Number),
            b.Number.Trim().ToUpperInvariant(),
            command.Number.Trim().ToUpperInvariant(),
            dbHydrant.Number.Value));
        if (numberRes.Conflict is { } numberConflict) conflicts.Add(numberConflict);

        var typeRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<HydrantType>(
            nameof(command.Type), b.Type, command.Type, dbHydrant.Type));
        if (typeRes.Conflict is { } typeConflict) conflicts.Add(typeConflict);

        var statusRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<HydrantStatus>(
            nameof(command.Status), b.Status, command.Status, dbHydrant.Status));
        if (statusRes.Conflict is { } statusConflict) conflicts.Add(statusConflict);

        var latRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<decimal>(
            nameof(command.Latitude), decimal.Round(b.Latitude, 6), decimal.Round(command.Latitude, 6), dbHydrant.Location.Latitude));
        if (latRes.Conflict is { } latConflict) conflicts.Add(latConflict);

        var lonRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<decimal>(
            nameof(command.Longitude), decimal.Round(b.Longitude, 6), decimal.Round(command.Longitude, 6), dbHydrant.Location.Longitude));
        if (lonRes.Conflict is { } lonConflict) conflicts.Add(lonConflict);

        var diamRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<int?>(
            nameof(command.NominalDiameterMm), b.NominalDiameterMm, command.NominalDiameterMm, dbHydrant.NominalDiameterMm));
        if (diamRes.Conflict is { } diamConflict) conflicts.Add(diamConflict);

        var flowRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<int?>(
            nameof(command.FlowRateLitersPerMin), b.FlowRateLitersPerMin, command.FlowRateLitersPerMin, dbHydrant.FlowRateLitersPerMin));
        if (flowRes.Conflict is { } flowConflict) conflicts.Add(flowConflict);

        var streetRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<string?>(
            nameof(command.Street), b.Street?.Trim(), command.Street?.Trim(), dbHydrant.Street));
        if (streetRes.Conflict is { } streetConflict) conflicts.Add(streetConflict);

        var hintRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<string?>(
            nameof(command.LocationHint), b.LocationHint?.Trim(), command.LocationHint?.Trim(), dbHydrant.LocationHint));
        if (hintRes.Conflict is { } hintConflict) conflicts.Add(hintConflict);

        var notesRes = ThreeWayMergeDetector.Resolve(new ThreeWayFieldInput<string?>(
            nameof(command.Notes), b.Notes?.Trim(), command.Notes?.Trim(), dbHydrant.Notes));
        if (notesRes.Conflict is { } notesConflict) conflicts.Add(notesConflict);

        var conflictPayload = conflicts.Count > 0
            ? new ConcurrencyConflict(dbHydrant.Id, currentVersionBase64, conflicts)
            : null;

        return new ThreeWayHydrantMergeResult(
            conflictPayload,
            numberRes.ResolvedValue,
            typeRes.ResolvedValue,
            statusRes.ResolvedValue,
            latRes.ResolvedValue,
            lonRes.ResolvedValue,
            diamRes.ResolvedValue,
            flowRes.ResolvedValue,
            streetRes.ResolvedValue,
            hintRes.ResolvedValue,
            notesRes.ResolvedValue);
    }

    private static void AddIfDifferent(List<FieldConflict> list, string fieldName, string? incoming, string? dbValue)
    {
        if (!string.Equals(incoming, dbValue, StringComparison.Ordinal))
        {
            list.Add(new FieldConflict(fieldName, null, incoming, dbValue));
        }
    }

    private sealed record ThreeWayHydrantMergeResult(
        ConcurrencyConflict? Conflict,
        string Number,
        HydrantType Type,
        HydrantStatus Status,
        decimal Latitude,
        decimal Longitude,
        int? NominalDiameterMm,
        int? FlowRateLitersPerMin,
        string? Street,
        string? LocationHint,
        string? Notes);
}
