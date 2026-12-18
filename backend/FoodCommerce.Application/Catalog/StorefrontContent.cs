namespace FoodCommerce.Application.Catalog;

/// <summary>Curated homepage copy until an admin CMS ships in Phase 3.</summary>
public static class StorefrontContent
{
    public static BrandStoryDto BrandStory { get; } = new(
        Eyebrow: "Our story",
        Heading: "Small batches from home kitchens, bottled with care",
        Body: "Jaadi Pickles started in a family kitchen in Andhra Pradesh — stone-ground podis, sun-dried mangoes, "
            + "and spice blends measured by memory, not machines. Every jar is crafted in limited runs so flavour stays "
            + "honest and ingredients stay traceable.",
        ImageUrl: "https://images.unsplash.com/photo-1596797038530-2c107229654b?auto=format&fit=crop&w=960&q=80",
        ImageAlt: "Assorted spice powders in wooden bowls");

    public static IReadOnlyList<TestimonialDto> Testimonials { get; } =
    [
        new("The mango pickle tastes exactly like my grandmother's — bright, tangy, and not swimming in oil.", "Ananya R.", "Hyderabad"),
        new("Their gongura podi has replaced every store-bought chutney powder in our house.", "Karthik M.", "Bengaluru"),
        new("Ordered for a festival hamper; the packaging and freshness were restaurant-quality.", "Meera S.", "Chennai"),
    ];
}