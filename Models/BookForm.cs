using System.ComponentModel.DataAnnotations;
using BookLibrary.Services;

namespace BookLibrary.Models;

// Form model for adding and editing books in the admin area.
// Kept separate from Book so a form post cannot set fields like Id or Translations.
public class BookForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = Validation.Required), StringLength(200, ErrorMessage = Validation.MaxLength), Display(Name = "Title")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = Validation.Required), StringLength(200, ErrorMessage = Validation.MaxLength), Display(Name = "Author")]
    public string Author { get; set; } = "";

    [Required(ErrorMessage = Validation.Required), StringLength(100, ErrorMessage = Validation.MaxLength), Display(Name = "Nationality")]
    public string Nationality { get; set; } = "";

    [StringLength(4000, ErrorMessage = Validation.MaxLength), Display(Name = "Summary")]
    public string? Summary { get; set; }

    [Display(Name = "Year first published")]
    [Range(1, 2100, ErrorMessage = "Enter a year between 1 and 2100, or leave it empty.")]
    public int? Year { get; set; }

    [Display(Name = "Original language")]
    [StringLength(60, ErrorMessage = Validation.MaxLength)]
    public string? Language { get; set; }

    [Display(Name = "Hidden (only admins can see this book)")]
    public bool Hidden { get; set; }

    [Display(Name = "Cover image (.png, .jpg, .webp)")]
    public IFormFile? Cover { get; set; }

    [Display(Name = "English PDF")]
    public IFormFile? Pdf { get; set; }

    [Display(Name = "Bulgarian translation PDF")]
    public IFormFile? BulgarianPdf { get; set; }

    [Display(Name = "Remove current cover")]
    public bool RemoveCover { get; set; }

    [Display(Name = "Remove current English PDF")]
    public bool RemovePdf { get; set; }

    [Display(Name = "Remove current Bulgarian PDF")]
    public bool RemoveBulgarianPdf { get; set; }

    // Shown on the edit page only; never read back from the post.
    public string? CurrentCoverUrl { get; set; }
    public string? CurrentPdf { get; set; }
    public string? CurrentBulgarianPdf { get; set; }
}
