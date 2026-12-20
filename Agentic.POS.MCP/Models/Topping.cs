using System;
using System.Collections.Generic;

namespace Agentic.POS.MCP.Models;

public partial class Topping
{
    public int Id { get; set; }

    public int Type { get; set; }

    public int? PizzaId { get; set; }

    public decimal Price { get; set; }

    public virtual Pizza? Pizza { get; set; }
}
