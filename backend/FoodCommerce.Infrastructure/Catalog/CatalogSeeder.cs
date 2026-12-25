using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using FoodCommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Catalog;

/// <summary>Development/sample catalogue data. Skipped when any category already exists.</summary>
public sealed partial class CatalogSeeder(ApplicationDbContext db, TimeProvider timeProvider, ILogger<CatalogSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(cancellationToken))
        {
            LogSkipped(logger);
            return;
        }

        var now = timeProvider.GetUtcNow();
        var gst = new TaxClass
        {
            Code = "GST5",
            Name = "GST 5%",
            HsnCode = "2106",
            RatePercent = 5m,
            PricesIncludeTax = true,
            IsActive = true,
        };
        db.TaxClasses.Add(gst);

        var pickles = Top("Pickles", "pickles", "Traditional South Indian pickles", 1);
        var snacks = Top("Snacks", "snacks", "Crunchy evening snacks", 2);
        var podis = Top("Podis", "podis", "Freshly ground spice powders", 3);
        var sweets = Top("Sweets", "sweets", "Festive sweets and treats", 4);
        var traditional = Top("Traditional Foods", "traditional-foods", "Rice mixes, papads and more", 5);
        var andhra = Top("Andhra Flavours", "andhra-flavours", "Fiery pickles and podis from Andhra", 6);
        var tamil = Top("Tamil Heritage", "tamil-heritage", "Chettinad spices and heritage recipes", 7);

        db.Categories.AddRange(pickles, snacks, podis, sweets, traditional, andhra, tamil);

        var mango = Child(pickles, "Mango Pickles", "mango-pickles", 1);
        var lemon = Child(pickles, "Lemon Pickles", "lemon-pickles", 2);
        var garlic = Child(pickles, "Garlic Pickles", "garlic-pickles", 3);
        var mixed = Child(pickles, "Mixed Pickles", "mixed-pickles", 4);
        var murukku = Child(snacks, "Murukku", "murukku", 1);
        var mixture = Child(snacks, "Mixture", "mixture", 2);
        var gunpowder = Child(podis, "Gunpowder Podi", "gunpowder-podi", 1);
        var sambarPodi = Child(podis, "Sambar Podi", "sambar-podi", 2);
        var laddu = Child(sweets, "Laddu", "laddu", 1);
        var halwa = Child(sweets, "Halwa", "halwa", 2);
        var riceMixes = Child(traditional, "Rice Mixes", "rice-mixes", 1);
        var papad = Child(traditional, "Papad", "papad", 2);

        db.Categories.AddRange(mango, lemon, garlic, mixed, murukku, mixture, gunpowder, sambarPodi, laddu, halwa, riceMixes, papad);

        var ingredients = Attr("ingredients", "Ingredients", AttributeDataType.LongText, "Composition", 1);
        var spice = Attr("spice_level", "Spice level", AttributeDataType.SingleSelect, "Taste", 2, "[\"Mild\",\"Medium\",\"Hot\",\"Extra hot\"]");
        var shelf = Attr("shelf_life", "Shelf life", AttributeDataType.Text, "Storage", 3, unit: "days");
        var storage = Attr("storage_instructions", "Storage", AttributeDataType.LongText, "Storage", 4);
        var veg = Attr("veg_non_veg", "Food type", AttributeDataType.SingleSelect, "Diet", 5, "[\"Vegetarian\",\"Non-vegetarian\"]");
        var allergens = Attr("allergens", "Allergens", AttributeDataType.Text, "Safety", 6);
        db.AttributeDefinitions.AddRange(ingredients, spice, shelf, storage, veg, allergens);

        var products = new List<Product>
        {
            Product("Avakaya Mango Pickle", "avakaya-mango-pickle", mango, pickles, "Stone-ground raw mango with mustard and red chilli.", true, true, false, gst, now.AddDays(-120), 249, 299, null),
            Product("Sweet Mango Pickle", "sweet-mango-pickle", mango, pickles, "Jaggery-kissed mango pickle for mild palates.", false, false, true, gst, now.AddDays(-10), 219, 249, null),
            Product("Tender Mango Thokku", "tender-mango-thokku", mango, pickles, "Chunky thokku with gingelly oil.", false, true, false, gst, now.AddDays(-45), 279, 329, 249),
            Product("Andhra Lemon Pickle", "andhra-lemon-pickle", lemon, pickles, "Sun-cured lemons with green chillies.", true, false, false, gst, now.AddDays(-90), 199, 229, null),
            Product("Nimmakaya Urgent Lemon", "nimmakaya-lemon-pickle", lemon, pickles, "Classic yellow lemon pickle.", false, false, false, gst, now.AddDays(-60), 189, 219, null),
            Product("Garlic Pickle Extra Hot", "garlic-pickle-extra-hot", garlic, pickles, "Slow-fried garlic in chilli oil.", true, false, true, gst, now.AddDays(-75), 269, 319, 239),
            Product("Mixed Vegetable Pickle", "mixed-vegetable-pickle", mixed, pickles, "Carrot, cauliflower and lime in mustard masala.", false, true, false, gst, now.AddDays(-30), 229, 269, null),
            Product("Gongura Pickle", "gongura-pickle", andhra, andhra, "Tangy sorrel leaves with fiery Andhra masala.", true, true, true, gst, now.AddDays(-15), 299, 349, null),
            Product("Chicken Pickle Andhra Style", "chicken-pickle-andhra", andhra, andhra, "Spiced boneless chicken pickle.", false, false, false, gst, now.AddDays(-55), 449, 499, 399),
            Product("Chettinad Chicken Podi", "chettinad-chicken-podi", tamil, tamil, "Roasted spices from Chettinad kitchens.", true, false, false, gst, now.AddDays(-40), 189, 219, null),
            Product("Rice Flour Murukku", "rice-flour-murukku", murukku, snacks, "Crisp spirals fried in groundnut oil.", true, true, false, gst, now.AddDays(-80), 149, 179, null),
            Product("Butter Murukku", "butter-murukku", murukku, snacks, "Melting butter murukku sticks.", false, false, true, gst, now.AddDays(-20), 169, 199, 149),
            Product("Kara Boondi Mixture", "kara-boondi-mixture", mixture, snacks, "Peanuts, curry leaves and spice.", false, true, false, gst, now.AddDays(-25), 159, 189, null),
            Product("Ribbon Pakoda", "ribbon-pakoda", mixture, snacks, "Crunchy tea-time ribbon pakoda.", false, false, false, gst, now.AddDays(-50), 139, 169, null, quantityOnHand: 0),
            Product("Idli Gunpowder Podi", "idli-gunpowder-podi", gunpowder, podis, "Sesame, urad dal and dry chilli blend.", true, true, true, gst, now.AddDays(-100), 129, 159, null),
            Product("Curry Leaf Podi", "curry-leaf-podi", gunpowder, podis, "Fragrant curry leaf and lentil podi.", false, false, true, gst, now.AddDays(-12), 119, 149, 99),
            Product("Sambar Powder", "sambar-powder", sambarPodi, podis, "Coriander-forward sambar masala.", true, false, false, gst, now.AddDays(-70), 149, 179, null),
            Product("Rasam Powder", "rasam-powder", sambarPodi, podis, "Pepper and cumin rasam blend.", false, false, false, gst, now.AddDays(-65), 139, 169, null),
            Product("Besan Laddu", "besan-laddu", laddu, sweets, "Ghee-roasted gram flour laddu.", true, true, false, gst, now.AddDays(-35), 249, 299, null),
            Product("Coconut Burfi", "coconut-burfi", laddu, sweets, "Milk and fresh coconut burfi.", false, false, true, gst, now.AddDays(-8), 279, 329, 259),
            Product("Carrot Halwa Jar", "carrot-halwa-jar", halwa, sweets, "Slow-cooked gajar halwa.", false, true, false, gst, now.AddDays(-22), 349, 399, null),
            Product("Wheat Halwa", "wheat-halwa", halwa, sweets, "Tirunelveli-style wheat halwa.", false, false, false, gst, now.AddDays(-48), 329, 379, 299),
            Product("Pulihora Mix", "pulihora-mix", riceMixes, traditional, "Tamarind rice instant mix.", true, false, true, gst, now.AddDays(-18), 179, 209, null),
            Product("Lemon Rice Mix", "lemon-rice-mix", riceMixes, traditional, "Tangy lemon rice powder mix.", false, false, false, gst, now.AddDays(-33), 169, 199, null),
            Product("Appalam Papad", "appalam-papad", papad, traditional, "Hand-rolled urad dal papads.", false, true, false, gst, now.AddDays(-28), 99, 129, null),
            Product("Rice Papad", "rice-papad", papad, traditional, "Light rice flour papads.", false, false, false, gst, now.AddDays(-42), 89, 109, 79),
            Product("Tomato Pickle", "tomato-pickle", mixed, pickles, "Ripe tomato pickle with curry leaves.", false, false, true, gst, now.AddDays(-5), 209, 249, null),
        };

        foreach (var product in products)
        {
            AttachFoodAttributes(product, ingredients, spice, shelf, storage, veg, allergens);
            db.Products.Add(product);
        }

        var ribbonPakoda = products.First(p => p.Slug == "ribbon-pakoda");
        foreach (var variant in ribbonPakoda.Variants)
        {
            if (variant.Inventory is not null)
            {
                variant.Inventory.QuantityOnHand = 0;
            }
        }

        EnrichAvakayaVariants(products[0], now);

        db.Banners.AddRange(
            Banner(BannerPlacement.HomeHero, "Taste of Andhra", "Small-batch pickles and podis", "Shop pickles", "/products?category=pickles", CatalogMedia.HeroBanner(1), 1, now),
            Banner(BannerPlacement.HomeHero, "Festive Snack Box", "Murukku and mixture combos", "Explore snacks", "/products?category=snacks", CatalogMedia.HeroBanner(2), 2, now),
            Banner(BannerPlacement.HomeHero, "Heritage Sweets", "Hand-rolled laddu and halwa", "Order sweets", "/products?category=sweets", CatalogMedia.HeroBanner(3), 3, now),
            Banner(BannerPlacement.HomePromo, "Free shipping over ₹999", "Pan-India delivery on large orders", "View offers", "/products?sort=price_asc", CatalogMedia.PromoBanner(1), 1, now),
            Banner(BannerPlacement.HomePromo, "New arrivals", "Fresh batches every week", "See what's new", "/products?sort=newest", CatalogMedia.PromoBanner(2), 2, now));

        await db.SaveChangesAsync(cancellationToken);
        LogSeeded(logger, products.Count);
    }

    /// <summary>Rewrites legacy remote media URLs to committed <c>/images/catalog</c> paths (development refresh).</summary>
    public async Task RefreshMediaAsync(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.Where(c => c.ImageUrl != null).ToListAsync(cancellationToken);
        foreach (var category in categories)
        {
            if (IsRemoteMedia(category.ImageUrl))
            {
                category.ImageUrl = CatalogMedia.Category(category.Slug);
            }
        }

        var images = await db.ProductImages.Include(i => i.Product).ToListAsync(cancellationToken);
        foreach (var image in images)
        {
            if (IsRemoteMedia(image.Url))
            {
                image.Url = CatalogMedia.Product(image.Product.Slug);
            }
        }

        var banners = await db.Banners.ToListAsync(cancellationToken);
        foreach (var banner in banners)
        {
            if (IsRemoteMedia(banner.DesktopImageUrl))
            {
                var path = banner.Placement == BannerPlacement.HomePromo
                    ? CatalogMedia.PromoBanner(banner.DisplayOrder)
                    : CatalogMedia.HeroBanner(banner.DisplayOrder);
                banner.DesktopImageUrl = path;
                banner.MobileImageUrl = path;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        LogMediaRefreshed(logger);
    }

    private static bool IsRemoteMedia(string? url) =>
        url is not null && (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

    private static Category Top(string name, string slug, string description, int order) => new()
    {
        Name = name,
        Slug = slug,
        Description = description,
        ImageUrl = CatalogMedia.Category(slug),
        DisplayOrder = order,
        IsVisible = true,
        IsActive = true,
        ShowInNavigation = true,
    };

    private static Category Child(Category parent, string name, string slug, int order) => new()
    {
        ParentCategory = parent,
        Name = name,
        Slug = slug,
        DisplayOrder = order,
        IsVisible = true,
        IsActive = true,
        ShowInNavigation = true,
    };

    private Product Product(
        string name,
        string slug,
        Category subcategory,
        Category category,
        string shortDescription,
        bool bestseller,
        bool newArrival,
        bool featured,
        TaxClass tax,
        DateTimeOffset publishedAt,
        decimal selling,
        decimal basePrice,
        decimal? discount,
        int quantityOnHand = 48)
    {
        var created = timeProvider.GetUtcNow();
        var product = new Product
        {
            Name = name,
            Slug = slug,
            ShortDescription = shortDescription,
            Description = $"{shortDescription} Crafted in small batches without artificial preservatives.",
            Category = category,
            Subcategory = subcategory,
            TaxClass = tax,
            Status = ProductStatus.Published,
            PublishedAtUtc = publishedAt,
            IsBestseller = bestseller,
            IsNewArrival = newArrival,
            IsFeatured = featured,
            SeoKeywords = $"{name}, pickle, south indian, jaadi",
            CreatedAtUtc = created,
        };

        var variant = new ProductVariant
        {
            Product = product,
            Sku = $"JP-{TruncateSkuStem(slug)}",
            Name = "500 g jar",
            NetWeightGrams = 500,
            PackageSize = "500 g glass jar",
            BasePrice = basePrice,
            SellingPrice = selling,
            DiscountPrice = discount,
            Currency = "INR",
            IsDefault = true,
            IsActive = true,
            DisplayOrder = 1,
            CreatedAtUtc = created,
        };
        variant.Inventory = new Inventory
        {
            Variant = variant,
            QuantityOnHand = quantityOnHand,
            QuantityReserved = 0,
            TrackInventory = true,
            UpdatedAtUtc = created,
        };
        product.Variants.Add(variant);
        product.Images.Add(new ProductImage
        {
            Product = product,
            Url = CatalogMedia.Product(slug),
            AltText = name,
            Width = 800,
            Height = 800,
            DisplayOrder = 1,
            IsPrimary = true,
            CreatedAtUtc = created,
        });

        return product;
    }

    private static Banner Banner(
        BannerPlacement placement,
        string title,
        string subtitle,
        string cta,
        string link,
        string image,
        int order,
        DateTimeOffset now) => new()
    {
        Placement = placement,
        Title = title,
        Subtitle = subtitle,
        CallToActionText = cta,
        LinkUrl = link,
        DesktopImageUrl = image,
        MobileImageUrl = image,
        AltText = title,
        DisplayOrder = order,
        IsActive = true,
        StartsAtUtc = now.AddDays(-30),
        CreatedAtUtc = now,
    };

    private static AttributeDefinition Attr(
        string code,
        string name,
        AttributeDataType type,
        string group,
        int order,
        string? allowedValuesJson = null,
        string? unit = null) => new()
    {
        Code = code,
        Name = name,
        Group = group,
        DataType = type,
        AllowedValuesJson = allowedValuesJson,
        Unit = unit,
        DisplayOrder = order,
        IsVisibleOnProductPage = true,
        IsActive = true,
    };

    private static void AttachFoodAttributes(
        Product product,
        AttributeDefinition ingredients,
        AttributeDefinition spice,
        AttributeDefinition shelf,
        AttributeDefinition storage,
        AttributeDefinition veg,
        AttributeDefinition allergens)
    {
        var isNonVeg = product.Name.Contains("Chicken", StringComparison.OrdinalIgnoreCase);
        product.Attributes.Add(new ProductAttribute { AttributeDefinition = ingredients, Value = "Mustard, red chilli, salt, gingelly oil, fenugreek" });
        product.Attributes.Add(new ProductAttribute { AttributeDefinition = spice, Value = isNonVeg ? "Hot" : "Medium" });
        product.Attributes.Add(new ProductAttribute { AttributeDefinition = shelf, Value = "180" });
        product.Attributes.Add(new ProductAttribute { AttributeDefinition = storage, Value = "Store in a cool, dry place. Refrigerate after opening." });
        product.Attributes.Add(new ProductAttribute { AttributeDefinition = veg, Value = isNonVeg ? "Non-vegetarian" : "Vegetarian" });
        product.Attributes.Add(new ProductAttribute { AttributeDefinition = allergens, Value = "Contains mustard" });
    }

    private static void EnrichAvakayaVariants(Product product, DateTimeOffset now)
    {
        var defaultVariant = product.Variants[0];
        defaultVariant.Name = "500 g jar";
        defaultVariant.PackageSize = "500 g glass jar";
        defaultVariant.NetWeightGrams = 500;
        defaultVariant.Sku = "JP-AVAKAYA-500";
        defaultVariant.SellingPrice = 249;
        defaultVariant.BasePrice = 299;

        var small = new ProductVariant
        {
            Product = product,
            Sku = "JP-AVAKAYA-250",
            Name = "250 g pouch",
            PackageSize = "250 g pouch",
            NetWeightGrams = 250,
            BasePrice = 179,
            SellingPrice = 149,
            Currency = "INR",
            IsDefault = false,
            IsActive = true,
            DisplayOrder = 0,
            CreatedAtUtc = now,
        };
        small.Inventory = new Inventory
        {
            Variant = small,
            QuantityOnHand = 36,
            LowStockThreshold = 5,
            TrackInventory = true,
            UpdatedAtUtc = now,
        };
        product.Variants.Add(small);

        var large = new ProductVariant
        {
            Product = product,
            Sku = "JP-AVAKAYA-1KG",
            Name = "1 kg pet jar",
            PackageSize = "1 kg pet jar",
            NetWeightGrams = 1000,
            BasePrice = 499,
            SellingPrice = 429,
            DiscountPrice = 399,
            Currency = "INR",
            IsDefault = false,
            IsActive = true,
            DisplayOrder = 2,
            CreatedAtUtc = now,
        };
        large.Inventory = new Inventory
        {
            Variant = large,
            QuantityOnHand = 18,
            LowStockThreshold = 4,
            TrackInventory = true,
            UpdatedAtUtc = now,
        };
        product.Variants.Add(large);
    }

    private static string TruncateSkuStem(string slug)
    {
        var stem = slug.Replace("-", "", StringComparison.Ordinal).ToUpperInvariant();
        return stem.Length <= 16 ? stem : stem[..16];
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Catalog seed skipped: categories already exist")]
    private static partial void LogSkipped(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Catalog seed complete with {ProductCount} products")]
    private static partial void LogSeeded(ILogger logger, int productCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Catalog media URLs refreshed to local assets")]
    private static partial void LogMediaRefreshed(ILogger logger);
}