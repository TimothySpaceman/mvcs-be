namespace Lib.Modules.Transfers.DTOs;

public interface IUploadRecord
{
    public long UploadLength { get; }
    public string TusMetadata { get; }
}
