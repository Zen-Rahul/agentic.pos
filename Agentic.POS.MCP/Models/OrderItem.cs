namespace Agentic.POS.MCP.Models;

public partial class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int PizzaId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitBasePrice { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual Pizza Pizza { get; set; } = null!;

    public virtual ICollection<OrderItemCustomization> OrderItemCustomizations { get; set; } = new List<OrderItemCustomization>();
}
