using System;
using System.Collections.Generic;

namespace Agentic.POS.MCP.Models;

public partial class CheeseOption
{
    public int Id { get; set; }

    public decimal ExtraCheesePrice { get; set; }

    public decimal Price { get; set; }

    public int PizzaId { get; set; }

    public virtual Pizza Pizza { get; set; } = null!;
}
