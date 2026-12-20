
using Agentic.POS.MCP.Data;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace Agentic.POS.MCP.Tools;

[McpServerToolType]
public sealed class PosTools(
    IDbContextFactory<PosDbContext> dbFactory)
{
    [McpServerTool]
    [Description("Get all available menu items from the POS database.")]
    public async Task<object> GetMenu()
    {
        await using var db =
            await dbFactory.CreateDbContextAsync();

        var items = await db.Items
            .AsNoTracking()
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Type,
                x.Size,
                x.Price
            })
            .ToListAsync();

        return items;
    }

    [McpServerTool]
    [Description("Get an order by its ID, including its pizzas.")]
    public async Task<object?> GetOrderById(
        [Description("The order ID")] int orderId)
    {
        await using var db =
            await dbFactory.CreateDbContextAsync();

        var order = await db.Orders
            .AsNoTracking()
            .Where(x => x.Id == orderId)
            .Select(x => new
            {
                x.Id,
                x.Value,
                x.UserId,

                Pizzas = x.Pizzas.Select(p => new
                {
                    p.Id,
                    p.Size,
                    p.Crust,
                    p.BasePrice,

                    Toppings = p.Toppings.Select(t => new
                    {
                        t.Id,
                        t.Type,
                        t.Price
                    }),

                    Sauces = p.Sauces.Select(s => new
                    {
                        s.Id,
                        s.Type,
                        s.Price
                    }),

                    CheeseOptions = p.CheeseOptions.Select(c => new
                    {
                        c.Id,
                        c.Price,
                        c.ExtraCheesePrice
                    })
                })
            })
            .FirstOrDefaultAsync();

        return order;
    }

    [McpServerTool]
    [Description("Get all orders for a specific customer.")]
    public async Task<object> GetOrdersByUserId(
        [Description("The customer ID")] int userId)
    {
        await using var db =
            await dbFactory.CreateDbContextAsync();

        return await db.Orders
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new
            {
                x.Id,
                x.Value,
                x.UserId
            })
            .ToListAsync();
    }
}
