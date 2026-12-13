namespace backend.Exceptions;

public sealed  class StockReservationNotFoundException : Exception
{
    public StockReservationNotFoundException(int reservationId)
        : base(
            $"Stock reservation with ID {reservationId} was not found.")
    {
    }
}