using FoodOrder.Data;
using FoodOrder.Models;
using FoodOrder.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FoodOrder.Services;

public interface IMenuService
{
    Task<MenuPageViewModel> GetMenuAsync(int? categoryId, string? keyword,
        decimal? minPrice, decimal? maxPrice, string? sort, int page, int pageSize);
    Task<ProductDetailViewModel?> GetDetailAsync(int productId);
    Task<ProductComparisonViewModel> GetComparisonAsync(int[] productIds);
}

public class MenuService : IMenuService
{
    private readonly FoodOrderContext _db;

    public MenuService(FoodOrderContext db)
    {
        _db = db;
    }

    public async Task<MenuPageViewModel> GetMenuAsync(int? categoryId, string? keyword,
        decimal? minPrice, decimal? maxPrice, string? sort, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            (minPrice, maxPrice) = (maxPrice, minPrice);

        var query = _db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Category != null && p.Category.IsActive);

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(p => p.ProductName.Contains(k));
        }

        if (minPrice.HasValue)
            query = query.Where(p => (p.SalePrice ?? p.Price) >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => (p.SalePrice ?? p.Price) <= maxPrice.Value);

        int total = await query.CountAsync();

        var bestSellerIds = await _db.OrderDetails.AsNoTracking()
            .Where(d => d.ItemStatus != ItemStatus.Cancelled
                && d.Product.IsActive && d.Product.Category.IsActive)
            .GroupBy(d => d.ProductId)
            .OrderByDescending(g => g.Sum(d => d.Quantity))
            .Take(10)
            .Select(g => g.Key)
            .ToListAsync();

        var ordered = sort switch
        {
            "price-asc" => query.OrderBy(p => p.SalePrice ?? p.Price).ThenBy(p => p.ProductName),
            "price-desc" => query.OrderByDescending(p => p.SalePrice ?? p.Price).ThenBy(p => p.ProductName),
            "best" => query
                .OrderByDescending(p => _db.OrderDetails
                    .Where(d => d.ProductId == p.ProductId && d.ItemStatus != ItemStatus.Cancelled)
                    .Sum(d => (int?)d.Quantity) ?? 0)
                .ThenBy(p => p.ProductName),
            _ => query.OrderBy(p => p.ProductName)
        };

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new MenuItemViewModel
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Composition = p.Composition,
                Calories = p.Calories,
                Price = p.Price,
                SalePrice = p.SalePrice,
                SpiceLevel = p.SpiceLevel,
                IsSoldOut = !p.IsAvailable || (p.Stock != null && p.Stock <= 0),
                SoldCount = _db.OrderDetails
                    .Where(d => d.ProductId == p.ProductId && d.ItemStatus != ItemStatus.Cancelled)
                    .Sum(d => (int?)d.Quantity) ?? 0,
                ImageUrl = p.ProductImages
                    .OrderByDescending(t => t.IsMain)
                    .Select(t => t.ImageUrl)
                    .FirstOrDefault()
            })
            .ToListAsync();

        var bestSet = bestSellerIds.ToHashSet();
        foreach (var item in items)
            item.IsBestSeller = bestSet.Contains(item.ProductId);

        var categories = await _db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryChipViewModel
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName
            })
            .ToListAsync();

        return new MenuPageViewModel
        {
            CategoryId = categoryId,
            Keyword = keyword,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Sort = sort,
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            Categories = categories,
            Items = items
        };
    }

    public async Task<ProductComparisonViewModel> GetComparisonAsync(int[] productIds)
    {
        var ids = productIds.Distinct().Take(3).ToArray();
        if (ids.Length == 0) return new ProductComparisonViewModel();

        var products = await _db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.ProductId) && p.IsActive)
            .Select(p => new ComparisonItemViewModel
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Composition = p.Composition,
                Calories = p.Calories,
                Price = p.Price,
                SalePrice = p.SalePrice,
                SpiceLevel = p.SpiceLevel,
                IsSoldOut = !p.IsAvailable || (p.Stock != null && p.Stock <= 0),
                ImageUrl = p.ProductImages
                    .OrderByDescending(t => t.IsMain)
                    .Select(t => t.ImageUrl)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return new ProductComparisonViewModel
        {
            Products = ids
                .Select(id => products.FirstOrDefault(p => p.ProductId == id))
                .Where(p => p != null)
                .Select(p => p!)
                .ToList()
        };
    }

    public async Task<ProductDetailViewModel?> GetDetailAsync(int productId)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.ProductImages)
            .Include(p => p.ProductOptions)
            .FirstOrDefaultAsync(p => p.ProductId == productId && p.IsActive && p.Category.IsActive);

        if (product == null) return null;

        var reviewStats = await _db.Reviews.AsNoTracking()
            .Where(r => r.ProductId == productId)
            .GroupBy(r => r.ProductId)
            .Select(g => new { Count = g.Count(), Avg = g.Average(r => (double)r.Rating) })
            .FirstOrDefaultAsync();

        var reviews = await _db.Reviews.AsNoTracking()
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(10)
            .Select(r => new ProductReviewViewModel
            {
                CustomerName = r.CustomerName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return new ProductDetailViewModel
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            Description = product.Description,
            Composition = product.Composition,
            Price = product.Price,
            SalePrice = product.SalePrice,
            SpiceLevel = product.SpiceLevel,
            Calories = product.Calories,
            IsSoldOut = !product.IsAvailable || (product.Stock != null && product.Stock <= 0),
            ImageUrl = product.ProductImages
                .OrderByDescending(i => i.IsMain)
                .Select(i => i.ImageUrl)
                .FirstOrDefault(),
            ReviewCount = reviewStats?.Count ?? 0,
            AverageRating = reviewStats?.Avg,
            Groups = product.ProductOptions
                .GroupBy(o => o.OptionName)
                .OrderBy(g => g.Key)
                .Select(g => new OptionGroupViewModel
                {
                    Name = g.Key,
                    Choices = g.OrderBy(o => o.ExtraPrice).ThenBy(o => o.OptionValue)
                        .Select(o => new OptionChoiceViewModel
                        {
                            ProductOptionId = o.ProductOptionId,
                            Value = o.OptionValue,
                            ExtraPrice = o.ExtraPrice
                        }).ToList()
                }).ToList(),
            Reviews = reviews
        };
    }
}