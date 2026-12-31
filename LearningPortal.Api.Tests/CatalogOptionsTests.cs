using System.ComponentModel.DataAnnotations;

// Catalog:PageSize, which broke the API in Section 27, is validated when the app starts.
public class CatalogOptionsTests
{
    [Fact]
    public void A_page_size_of_twenty_is_valid()
    {
        Assert.Empty(Validate(new CatalogOptions { PageSize = 20 }));
    }

    [Fact]
    public void A_missing_page_size_is_invalid()
    {
        Assert.Single(Validate(new CatalogOptions()));
    }

    private static List<ValidationResult> Validate(CatalogOptions options)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);
        return results;
    }
}
