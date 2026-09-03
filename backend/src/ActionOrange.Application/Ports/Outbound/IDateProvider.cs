namespace ActionOrange.Application.Ports.Outbound;

public interface IDateProvider
{
    DateOnly Today();

    DateTime AgoraUtc();
}
