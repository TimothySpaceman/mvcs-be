namespace Lib.Shared.Identity;

public interface ICurrentUser
{
    public Guid Id { get; }
    public Guid? IdOrNull { get; }
}
