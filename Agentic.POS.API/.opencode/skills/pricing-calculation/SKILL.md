
---
name: pricing-calculation
description: Calculates pizza prices, customization charges and order totals.
---

# POS Pricing Rules

The database uses decimal(18,2) for monetary values.

## Pricing Components

Potential order components include:

- Pizza BasePrice
- Topping Price
- Sauce Price
- CheeseOption Price
- ExtraCheesePrice

## Rules

1. Always use decimal arithmetic.
2. Never use floating-point calculations for money.
3. Retrieve actual prices from the database.
4. Do not assume that every customization is charged separately.
5. Avoid double-counting prices.
6. Validate the final total against the backend pricing calculation.

## Important

The backend PricingService is the authoritative source
for all final order totals.

AI-generated calculations are estimates only until
validated by the backend.
