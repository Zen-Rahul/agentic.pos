using System;
using System.Collections.Generic;

namespace Agentic.POS.MCP.Models;

public partial class Pizza
{
    public int Id { get; set; }

    public int Size { get; set; }

    public int Crust { get; set; }

    public decimal BasePrice { get; set; }

    public int OrderId { get; set; }

    public virtual ICollection<CheeseOption> CheeseOptions { get; set; } = new List<CheeseOption>();

    public virtual Order Order { get; set; } = null!;

    public virtual ICollection<Sauce> Sauces { get; set; } = new List<Sauce>();

    public virtual ICollection<Topping> Toppings { get; set; } = new List<Topping>();
}
