// The seat rule that the function app applies to each Pending enrollment.
// The Functions project compiles this same file.
public static class SeatRules
{
    // Confirmed while the course still has a free seat, otherwise Waitlisted.
    public static EnrollmentStatus Decide(int seats, int confirmedSeats)
    {
        if (confirmedSeats < seats)
        {
            return EnrollmentStatus.Confirmed;
        }

        return EnrollmentStatus.Waitlisted;
    }
}
