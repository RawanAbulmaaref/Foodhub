using FoodHub.Data;
using FoodHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodHub.Controllers;

public class ReviewsController : Controller
{
    private readonly AppDbContext _db;

    public ReviewsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind(nameof(Review.Rating), nameof(Review.Comment), nameof(Review.CustomerName), nameof(Review.RestaurantId))] Review review)
    {
        var restaurant = await _db.Restaurants.AsNoTracking().FirstOrDefaultAsync(r => r.Id == review.RestaurantId);
        if (restaurant is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            var message = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "Please check the review form.";

            TempData["Error"] = message;
            return RedirectToAction("Details", "Restaurants", new { slug = restaurant.Slug });
        }

        review.CustomerName = review.CustomerName.Trim();
        review.Comment = string.IsNullOrWhiteSpace(review.Comment) ? null : review.Comment.Trim();
        review.CreatedAt = DateTime.UtcNow;

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thanks! Your review was added.";
        return RedirectToAction("Details", "Restaurants", new { slug = restaurant.Slug });
    }
}
