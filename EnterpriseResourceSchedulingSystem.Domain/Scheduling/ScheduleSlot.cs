namespace EnterpriseResourceSchedulingSystem.Domain.Scheduling;

public sealed class ScheduleSlot(
    Guid id,
    ScheduleSlotStatus status,
    DateTime startsAtUtc,
    DateTime endsAtUtc,
    int capacity,
    IEnumerable<SlotBooking> activeBookings,
    int? capacityLimit)
{
    private readonly Dictionary<Guid, SlotBooking> activeBookingsById = activeBookings.ToDictionary(booking => booking.Id);

    public Guid Id { get; } = id;
    public ScheduleSlotStatus Status { get; private set; } = status;
    public DateTime StartsAtUtc { get; private set; } = startsAtUtc;
    public DateTime EndsAtUtc { get; private set; } = endsAtUtc;
    public int Capacity { get; private set; } = capacity;
    public int BookedCount => activeBookingsById.Count;
    public int? CapacityLimit { get; } = capacityLimit;

    public static bool TryResolveInitialCapacity(int? requestedCapacity, int capacityLimit, out int capacity)
    {
        capacity = requestedCapacity ?? capacityLimit;
        return capacity > 0 && capacity <= capacityLimit;
    }

    public bool TryIncreaseCapacity(int newCapacity, DateTime utcNow)
    {
        if (!IsOpenAndUpcoming(utcNow) || newCapacity <= Capacity || CapacityLimit is not { } limit || newCapacity > limit)
            return false;

        Capacity = newCapacity;
        return true;
    }

    public SlotBooking? Book(Guid userId, DateTime utcNow)
    {
        if (!IsOpenAndUpcoming(utcNow) || BookedCount >= Capacity ||
            activeBookingsById.Values.Any(booking => booking.UserId == userId))
            return null;

        var booking = new SlotBooking(Guid.CreateVersion7(), userId);
        activeBookingsById.Add(booking.Id, booking);
        return booking;
    }

    public bool TryCancelBooking(Guid bookingId)
        => AllowsCancellation() && activeBookingsById.Remove(bookingId);

    public bool TryCancel()
    {
        if (!AllowsCancellation()) return false;

        Status = ScheduleSlotStatus.Cancelled;
        activeBookingsById.Clear();
        return true;
    }

    public bool TryReschedule(DateTime newStartUtc, DateTime newEndUtc, DateTime utcNow)
    {
        if (!IsOpenAndUpcoming(utcNow) || BookedCount != 0 ||
            newStartUtc <= utcNow || newEndUtc <= newStartUtc)
            return false;

        StartsAtUtc = newStartUtc;
        EndsAtUtc = newEndUtc;
        return true;
    }

    private bool AllowsCancellation()
        => Status is ScheduleSlotStatus.Open or ScheduleSlotStatus.Closed;

    private bool IsOpenAndUpcoming(DateTime utcNow)
        => Status == ScheduleSlotStatus.Open && StartsAtUtc > utcNow;
}
