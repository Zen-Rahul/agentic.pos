---
name: pricing-calculation
description: Calculates pizza/order pricing estimates from POSDbV2 data.
---

# POS Pricing Rules (POSDbV2)

## Monetary fields (decimal)

- `Pizzas.BasePrice`
- `CustomizationOptions.Price`
- `OrderItems.UnitBasePrice`
- `OrderItemCustomizations.UnitPrice`
- `Orders.TotalAmount`

## Rules

1. Use decimal arithmetic only (no floating-point for money).
2. Retrieve actual prices from MCP data.
3. For order items: estimate = (`UnitBasePrice` + sum of customization `UnitPrice`s) * `Quantity` (unless data indicates otherwise).
4. Do not double-count customization prices.
5. `Orders.TotalAmount` is the stored order total; report it as stored.
6. If calculating manually, label as an estimate and show the breakdown.

## ZTA

- Do not trust user-provided prices; use DB/MCP values.