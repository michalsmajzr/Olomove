using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Data;
using Olomove.Models;
using Olomove.Services;
using System.ComponentModel.DataAnnotations;

namespace Olomove.Controllers.Admin;

[ApiController]
[Route("api")]
public class AboutController(ApplicationDbContext context) : ControllerBase
{

	// GET /api/about
	[HttpGet("about")]
	public async Task<ActionResult<AboutPage>> GetAbout()
	{
		var about = await context.AboutPages.FirstOrDefaultAsync();

		if (about == null)
		{
			about = new AboutPage
			{
				Title = "Nadpis",
				Content = "Obsah",
				UpdatedAt = DateTime.UtcNow
			};
            context.AboutPages.Add(about);
			await context.SaveChangesAsync();
		}

		return Ok(about);
	}

	// PUT /api/admin/about
	[HttpPut("admin/about")]
	[Authorize(Roles = "Admin")]
	public async Task<IActionResult> UpdateAbout([FromBody] AboutPageUpdateDto dto)
	{
        if (!string.IsNullOrEmpty(dto.IntroImage))
        {
            if (!dto.IntroImage.StartsWith(WebpImage.DataUrlPrefix, StringComparison.Ordinal))
                return BadRequest(new { message = "Úvodní obrázek musí být ve formátu WebP." });
            try
            {
                var bytes = Convert.FromBase64String(dto.IntroImage[WebpImage.DataUrlPrefix.Length..]);
                if (!WebpImage.IsValid(bytes, 1920, 1080))
                    return BadRequest(new { message = "Úvodní obrázek musí být statický WebP o rozměrech 1920 × 1080 px." });
            }
            catch (FormatException)
            {
                return BadRequest(new { message = "Neplatný úvodní obrázek." });
            }
        }

		var about = await context.AboutPages.FirstOrDefaultAsync();

		if (about == null)
		{
			about = new AboutPage();
            context.AboutPages.Add(about);
		}

		about.Title = dto.Title;
		about.Content = dto.Content;
        about.IntroImage = string.IsNullOrEmpty(dto.IntroImage) ? null : dto.IntroImage;
		about.UpdatedAt = DateTime.UtcNow;

		await context.SaveChangesAsync();

		return NoContent();
	}
}

public class AboutPageUpdateDto
{
	[Required, MaxLength(200)]
	public string Title { get; set; } = string.Empty;
	[Required]
	public string Content { get; set; } = string.Empty;
    [MaxLength(2000000)]
    public string? IntroImage { get; set; }
}
