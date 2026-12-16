namespace AsisyaVault_API.DTOs;

public record BulkImportResponseDto(
    int InsertedCount,
    int SkippedCount,
    long ElapsedMilliseconds,
    IReadOnlyList<string> Errors
);
