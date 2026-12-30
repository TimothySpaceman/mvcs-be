namespace Lib.Modules.Transfers.DTOs;

public record CompletedUploadDto(IReadOnlyDictionary<string, string> Metadata);
