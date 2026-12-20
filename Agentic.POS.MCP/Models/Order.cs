using System;
using System.Collections.Generic;

namespace Agentic.POS.MCP.Models;

public partial class Order
{
    public int Id { get; set; }

    public decimal Value { get; set; }

    public int UserId { get; set; }

    public virtual ICollection<Pizza> Pizzas { get; set; } = new List<Pizza>();

    public virtual User User { get; set; } = null!;
}
