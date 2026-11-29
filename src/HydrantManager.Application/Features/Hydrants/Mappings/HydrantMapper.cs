using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.ValueObjects;
using Riok.Mapperly.Abstractions;

namespace HydrantManager.Application.Features.Hydrants.Mappings;

[Mapper]
public partial class HydrantMapper
{
    [MapperIgnoreSource(nameof(Hydrant.CreatedBy))]
    [MapperIgnoreSource(nameof(Hydrant.UpdatedBy))]
    [MapperIgnoreSource(nameof(Hydrant.DomainEvents))]
    [MapProperty(nameof(Hydrant.Number), nameof(HydrantDto.Number))]
    [MapProperty(nameof(Hydrant.Location) + "." + nameof(GeoLocation.Latitude), nameof(HydrantDto.Latitude))]
    [MapProperty(nameof(Hydrant.Location) + "." + nameof(GeoLocation.Longitude), nameof(HydrantDto.Longitude))]
    [MapProperty(nameof(Hydrant.RowVersion), nameof(HydrantDto.RowVersion))]
    public partial HydrantDto ToDto(Hydrant hydrant);

    private static string MapNumber(HydrantNumber number) => number.Value;

    private static string MapRowVersion(byte[] rowVersion) =>
        rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : string.Empty;
}
