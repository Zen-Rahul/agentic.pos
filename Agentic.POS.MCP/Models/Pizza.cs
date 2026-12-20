namespace Agentic.POS.MCP.Models;

public partial class Pizza
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public string Size { get; set; } = null!;

    public decimal BasePrice { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
