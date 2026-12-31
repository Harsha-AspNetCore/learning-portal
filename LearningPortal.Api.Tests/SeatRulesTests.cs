// The free seats and the waitlist.
public class SeatRulesTests
{
    [Fact]
    public void A_course_with_free_seats_confirms()
    {
        Assert.Equal(EnrollmentStatus.Confirmed, SeatRules.Decide(seats: 200, confirmedSeats: 12));
    }

    [Fact]
    public void The_last_free_seat_confirms()
    {
        Assert.Equal(EnrollmentStatus.Confirmed, SeatRules.Decide(seats: 200, confirmedSeats: 199));
    }

    [Fact]
    public void A_full_course_waitlists()
    {
        Assert.Equal(EnrollmentStatus.Waitlisted, SeatRules.Decide(seats: 200, confirmedSeats: 200));
    }

    [Fact]
    public void A_course_with_no_seats_waitlists()
    {
        Assert.Equal(EnrollmentStatus.Waitlisted, SeatRules.Decide(seats: 0, confirmedSeats: 0));
    }
}
