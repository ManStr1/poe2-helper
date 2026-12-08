using PoeHelper.Application.Ports;

namespace PoeHelper.Infrastructure.Time;

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
