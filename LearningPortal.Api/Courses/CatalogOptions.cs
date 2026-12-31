using System.ComponentModel.DataAnnotations;

// The Catalog settings section. The app validates it when it starts.
public class CatalogOptions
{
    // How many courses one page of the catalog shows.
    [Range(1, 100, ErrorMessage = "Catalog:PageSize must be between 1 and 100.")]
    public int PageSize { get; set; }
}
