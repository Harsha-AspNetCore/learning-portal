// The allowed file types and sizes, and the safe blob names.
public class CourseFileRulesTests
{
    [Theory]
    [InlineData("welcome-video.mp4", "video/mp4")]
    [InlineData("course-outline.pdf", "application/pdf")]
    [InlineData("exercises.zip", "application/zip")]
    public void Videos_pdfs_and_zips_are_allowed(string fileName, string contentType)
    {
        Assert.Null(CourseFileRules.Validate(new UploadRequest(fileName, contentType, 300_000_000)));
    }

    [Fact]
    public void Other_file_types_are_rejected()
    {
        Assert.NotNull(CourseFileRules.Validate(new UploadRequest("setup.exe", "application/octet-stream", 1_000)));
    }

    [Fact]
    public void A_file_above_two_gigabytes_is_rejected()
    {
        Assert.NotNull(CourseFileRules.Validate(new UploadRequest("lesson.mp4", "video/mp4", CourseFileRules.MaxBytes + 1)));
    }

    [Fact]
    public void A_safe_name_keeps_only_letters_digits_dots_and_dashes()
    {
        Assert.Equal("week-1-intro-final.mp4", CourseFileRules.SafeName("Week 1 Intro (final).MP4"));
    }

    [Fact]
    public void A_safe_name_drops_any_folder()
    {
        Assert.Equal("outline.pdf", CourseFileRules.SafeName(@"..\..\outline.pdf"));
    }
}
