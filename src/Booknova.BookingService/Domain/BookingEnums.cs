namespace Booknova.BookingService.Domain;

public enum BookingStatus
{
    Pending,
    Confirmed,
    Cancelled,
    Completed,
    NoShow,
    InProgress
}

public enum PaymentStatus
{
    NotRequired,
    Pending,
    Received
}

public enum BookingSource
{
    ClientPortal,
    EmployeeDirect,
    ManagerDirect
}

public enum PackageReservationStatus
{
    Reserved,
    Consumed,
    Released
}
