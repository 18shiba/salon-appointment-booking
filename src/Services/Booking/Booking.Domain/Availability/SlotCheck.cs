namespace Booking.Domain.Availability;

/// <summary>Why a start time can or can't be booked. Checked in this order.</summary>
public enum SlotCheck
{
    Available,
    NotOnSlotBoundary,
    InPast,
    BeyondHorizon,
    OutsideWorkingHours,
    OverlapsTimeOff,
    SlotTaken,
}
