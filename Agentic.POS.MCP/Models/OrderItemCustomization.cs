namespace Agentic.POS.MCP.Models;

public partial class OrderItemCustomization
{
    public int OrderItemId { get; set; }

    public int CustomizationOptionId { get; set; }

    public decimal UnitPrice { get; set; }

    public virtual OrderItem OrderItem { get; set; } = null!;

    public virtual CustomizationOption CustomizationOption { get; set; } = null!;
}
