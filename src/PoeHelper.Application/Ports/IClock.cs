namespace PoeHelper.Application.Ports;

public interface IClock
{
    DateTime Now { get; }
}
