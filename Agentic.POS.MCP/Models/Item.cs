using System;
using System.Collections.Generic;

namespace Agentic.POS.MCP.Models;

public partial class Item
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public int Type { get; set; }

    public int Size { get; set; }

    public decimal Price { get; set; }
}
