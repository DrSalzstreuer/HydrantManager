using HydrantManager.Domain.Common;

namespace HydrantManager.Domain.Entities;

public sealed class InspectionPhoto : Entity
{
    private InspectionPhoto()
    {
    }

    internal InspectionPhoto(
        Guid id,
        Guid inspectionReportId,
        string storageKey,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        string? caption,
        DateTimeOffset capturedAtUtc) : base(id)
    {
        InspectionReportId = inspectionReportId;
        StorageKey = storageKey;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        FileSizeBytes = fileSizeBytes;
        Caption = caption;
        CapturedAtUtc = capturedAtUtc;
    }

    public Guid InspectionReportId { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public string? Caption { get; private set; }
    public DateTimeOffset CapturedAtUtc { get; private set; }
}
