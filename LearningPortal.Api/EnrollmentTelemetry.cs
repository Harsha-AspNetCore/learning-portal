using System.Diagnostics;

// The starting point for our own spans, as a Meter is for our own metrics.
// StartActivity returns null when nobody listens, so the OpenTelemetry setup names this source with AddSource.
public static class EnrollmentTelemetry
{
    public static readonly ActivitySource Source = new("LearningPortal.Enrollments");
}
