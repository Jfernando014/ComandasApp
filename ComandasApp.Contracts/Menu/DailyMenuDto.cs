namespace ComandasApp.Contracts.Menu
{
    public class MenuCategoryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = "restaurant";
        public int DisplayOrder { get; set; }
        public bool IsRequired { get; set; }
        public bool AllowsMultiple { get; set; }
        public bool UsesDailyBasePrice { get; set; }
        public bool IsActive { get; set; }
    }

    public class ProductDto
    {
        public Guid Id { get; set; }
        public Guid? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = "restaurant_menu";
        public decimal Price { get; set; }
        public decimal EffectivePrice { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class DailyMenuItemDto
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = "restaurant_menu";
        public Guid? CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryIcon { get; set; } = "restaurant";
        public decimal ExtraPrice { get; set; }
        public decimal EffectivePrice { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class DailyMenuSectionDto
    {
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryIcon { get; set; } = "restaurant";
        public int DisplayOrder { get; set; }
        public bool IsRequired { get; set; }
        public bool AllowsMultiple { get; set; }
        public bool UsesDailyBasePrice { get; set; }
        public List<DailyMenuItemDto> Items { get; set; } = new();
    }

    public class DailyMenuDto
    {
        public Guid Id { get; set; }
        public DateOnly Date { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public string? Notes { get; set; }
        public string? SourceText { get; set; }
        public bool IsPublished { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<DailyMenuSectionDto> Sections { get; set; } = new();
    }

    public class WhatsAppImportResultDto
    {
        public DailyMenuDto DailyMenu { get; set; } = new();
        public int ImportedItemsCount { get; set; }
        public int CreatedProductsCount { get; set; }
        public decimal? DetectedBasePrice { get; set; }
        public List<string> Warnings { get; set; } = new();
    }

    public class WhatsAppMenuMessageDto
    {
        public DateOnly Date { get; set; }
        public string Message { get; set; } = string.Empty;
        public int AvailableItemsCount { get; set; }
    }
}
