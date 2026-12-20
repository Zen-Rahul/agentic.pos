using Agentic.POS.MCP.Data;
using Agentic.POS.MCP.Models;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;

namespace Agentic.POS.MCP.Tools;

[McpServerToolType]
public sealed class PosTools(
    IDbContextFactory<PosDbContext> dbFactory)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [McpServerTool]
    [Description("Get available menu items (pizzas and customization options) from the POS database.")]
    public async Task<object> GetMenu()
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var pizzas = await db.Pizzas
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Size)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Description,
                x.Size,
                x.BasePrice
            })
            .ToListAsync();

        var customizationOptions = await db.CustomizationOptions
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Category)
            .ThenBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Category,
                x.Name,
                x.Price
            })
            .ToListAsync();

        return new
        {
            Pizzas = pizzas,
            CustomizationOptions = customizationOptions
        };
    }

    [McpServerTool]
    [Description("Get an order by its ID, including items and customizations.")]
    public async Task<object?> GetOrderById(
        [Description("The order ID")] int orderId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.Orders
            .AsNoTracking()
            .Where(x => x.Id == orderId)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.AddressId,
                x.OrderStatus,
                x.OrderDate,
                x.TotalAmount,
                Address = new
                {
                    x.Address.Id,
                    x.Address.AddressLine1,
                    x.Address.City,
                    x.Address.PostalCode
                },
                Items = x.OrderItems.Select(i => new
                {
                    i.Id,
                    i.PizzaId,
                    PizzaName = i.Pizza.Name,
                    PizzaSize = i.Pizza.Size,
                    i.Quantity,
                    i.UnitBasePrice,
                    Customizations = i.OrderItemCustomizations.Select(c => new
                    {
                        c.CustomizationOptionId,
                        c.CustomizationOption.Category,
                        c.CustomizationOption.Name,
                        c.UnitPrice
                    })
                })
            })
            .FirstOrDefaultAsync();
    }

    [McpServerTool]
    [Description("Get all orders for a specific customer.")]
    public async Task<object> GetOrdersByUserId(
        [Description("The customer ID")] int userId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.Orders
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.OrderDate)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.AddressId,
                x.OrderStatus,
                x.OrderDate,
                x.TotalAmount
            })
            .ToListAsync();
    }

    [McpServerTool]
    [Description("Get a customer by ID.")]
    public async Task<object?> GetCustomerById(
        [Description("The customer ID")] int customerId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.Users
            .AsNoTracking()
            .Where(x => x.Id == customerId)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Email,
                x.MobileNumber,
                x.CreatedAt,
                Addresses = x.Addresses.Select(a => new
                {
                    a.Id,
                    a.AddressLine1,
                    a.City,
                    a.PostalCode,
                    a.IsDefault
                })
            })
            .FirstOrDefaultAsync();
    }

    [McpServerTool]
    [Description("Get customers, optionally filtered by name or email.")]
    public async Task<object> GetCustomers(
        [Description("Optional name or email search text")] string? search = null)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var query = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.Email.Contains(search));
        }

        return await query
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Email,
                x.MobileNumber,
                x.CreatedAt
            })
            .ToListAsync();
    }

    [McpServerTool]
    [Description("Get addresses for a customer (used before placing an order).")]
    public async Task<object> GetAddressesByUserId(
        [Description("The customer ID")] int userId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.Addresses
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.AddressLine1,
                x.City,
                x.PostalCode,
                x.IsDefault
            })
            .ToListAsync();
    }

    [McpServerTool]
    [Description("Create an order for a customer. Validates user/address/items and calculates totals from DB prices. itemsJson example: [{\"pizzaId\":1,\"quantity\":1,\"customizationOptionIds\":[2,3]}]")]
    public async Task<object> CreateOrder(
        [Description("The customer/user ID")] int userId,
        [Description("The delivery address ID (must belong to the user)")] int addressId,
        [Description("JSON array of items: [{\"pizzaId\":1,\"quantity\":1,\"customizationOptionIds\":[2,3]}]")] string itemsJson)
    {
        if (string.IsNullOrWhiteSpace(itemsJson))
            throw new ArgumentException("itemsJson is required.", nameof(itemsJson));

        var items = JsonSerializer.Deserialize<List<CreateOrderItemInput>>(itemsJson, JsonOptions);
        if (items is null || items.Count == 0)
            throw new ArgumentException("At least one order item is required.", nameof(itemsJson));

        if (items.Any(i => i.Quantity <= 0))
            throw new ArgumentException("Item quantity must be greater than zero.", nameof(itemsJson));

        await using var db = await dbFactory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync();

        var userExists = await db.Users.AsNoTracking().AnyAsync(x => x.Id == userId);
        if (!userExists)
            throw new ArgumentException($"User {userId} was not found.", nameof(userId));

        var address = await db.Addresses
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == addressId && x.UserId == userId);
        if (address is null)
            throw new ArgumentException($"Address {addressId} was not found for user {userId}.", nameof(addressId));

        var pizzaIds = items.Select(i => i.PizzaId).Distinct().ToList();
        var pizzas = await db.Pizzas
            .AsNoTracking()
            .Where(x => pizzaIds.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id);

        if (pizzas.Count != pizzaIds.Count)
            throw new ArgumentException("One or more pizzas are invalid or inactive.", nameof(itemsJson));

        var optionIds = items
            .SelectMany(i => i.CustomizationOptionIds ?? [])
            .Distinct()
            .ToList();

        var options = optionIds.Count == 0
            ? new Dictionary<int, CustomizationOption>()
            : await db.CustomizationOptions
                .AsNoTracking()
                .Where(x => optionIds.Contains(x.Id) && x.IsActive)
                .ToDictionaryAsync(x => x.Id);

        if (options.Count != optionIds.Count)
            throw new ArgumentException("One or more customization options are invalid or inactive.", nameof(itemsJson));

        var order = new Order
        {
            UserId = userId,
            AddressId = addressId,
            OrderStatus = "Pending",
            OrderDate = DateTime.UtcNow,
            TotalAmount = 0m
        };

        decimal total = 0m;

        foreach (var item in items)
        {
            var pizza = pizzas[item.PizzaId];
            var orderItem = new OrderItem
            {
                PizzaId = pizza.Id,
                Quantity = item.Quantity,
                UnitBasePrice = pizza.BasePrice
            };

            decimal customizationTotal = 0m;
            foreach (var optionId in (item.CustomizationOptionIds ?? []).Distinct())
            {
                var option = options[optionId];
                orderItem.OrderItemCustomizations.Add(new OrderItemCustomization
                {
                    CustomizationOptionId = option.Id,
                    UnitPrice = option.Price
                });
                customizationTotal += option.Price;
            }

            total += (pizza.BasePrice + customizationTotal) * item.Quantity;
            order.OrderItems.Add(orderItem);
        }

        order.TotalAmount = decimal.Round(total, 2, MidpointRounding.AwayFromZero);

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new
        {
            order.Id,
            order.UserId,
            order.AddressId,
            order.OrderStatus,
            order.OrderDate,
            order.TotalAmount,
            ItemCount = order.OrderItems.Count,
            Message = "Order created successfully."
        };
    }

    private sealed class CreateOrderItemInput
    {
        public int PizzaId { get; set; }
        public int Quantity { get; set; }
        public List<int>? CustomizationOptionIds { get; set; }
    }
}
