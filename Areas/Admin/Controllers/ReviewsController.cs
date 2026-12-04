using FoodHub.Data;
using FoodHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FoodHub.Areas.Admin.Controllers;

[Area("Admin")]
public class ReviewsController : Controller
{
    private readonly AppDbContext _db;

    public ReviewsController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int? restaurantId)
    {
        var query = _db.Reviews
            .AsNoTracking()
            .Include(r => r.Restaurant)
            .AsQueryable();

        if (restaurantId.HasValue)
            query = query.Where(r => r.RestaurantId == restaurantId.Value);

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync();

        ViewBag.Restaurants = await _db.Restaurants.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
        ViewBag.CurrentRestaurantId = restaurantId;

        return View(reviews);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? restaurantId)
    {
        await FillRestaurantsAsync(restaurantId);
        return View(new Review { RestaurantId = restaurantId ?? 0, Rating = 5 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind(nameof(Review.Rating), nameof(Review.Comment), nameof(Review.CustomerName), nameof(Review.RestaurantId))] Review review)
    {
        var restaurant = await _db.Restaurants.AsNoTracking().FirstOrDefaultAsync(r => r.Id == review.RestaurantId);
        if (restaurant is null)
            ModelState.AddModelError(nameof(Review.RestaurantId), "Choose a restaurant.");

        if (!ModelState.IsValid)
        {
            await FillRestaurantsAsync(review.RestaurantId);
            return View(review);
        }

        review.CustomerName = review.CustomerName.Trim();
        review.Comment = string.IsNullOrWhiteSpace(review.Comment) ? null : review.Comment.Trim();
        review.CreatedAt = DateTime.UtcNow;

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Review added to {restaurant!.Name}.";
        return RedirectToAction(nameof(Index), new { restaurantId = review.RestaurantId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var review = await _db.Reviews.Include(r => r.Restaurant).FirstOrDefaultAsync(r => r.Id == id);
        return review is null ? NotFound() : View(review);
    }

    [HttpPost, ActionName("Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var review = await _db.Reviews.Include(r => r.Restaurant).FirstOrDefaultAsync(r => r.Id == id);
        if (review is null)
            return NotFound();

        if (!await TryUpdateModelAsync(review, prefix: "", r => r.Rating, r => r.Comment, r => r.CustomerName))
            return View(review);

        review.CustomerName = review.CustomerName.Trim();
        review.Comment = string.IsNullOrWhiteSpace(review.Comment) ? null : review.Comment.Trim();

        await _db.SaveChangesAsync();

        TempData["Success"] = "Review saved.";
        return RedirectToAction(nameof(Index), new { restaurantId = review.RestaurantId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.AsNoTracking().Include(r => r.Restaurant).FirstOrDefaultAsync(r => r.Id == id);
        return review is null ? NotFound() : View(review);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review is null)
            return NotFound();

        var restaurantId = review.RestaurantId;
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Review deleted.";
        return RedirectToAction(nameof(Index), new { restaurantId });
    }

    private async Task FillRestaurantsAsync(int? selectedId)
    {
        var restaurants = await _db.Restaurants.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
        ViewBag.Restaurants = new SelectList(restaurants, nameof(Restaurant.Id), nameof(Restaurant.Name), selectedId);
    }
}
