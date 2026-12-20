
---
name: pizza-customization
description: Understands pizza sizes, crusts, toppings, sauces and cheese customization.
---

# Pizza Customization

Help customers customize their pizzas.

## Customization Options

A pizza can have:

- Size
- Crust
- Base price
- Multiple toppings
- Multiple sauces
- Cheese options

## Rules

1. Retrieve available menu options using POS MCP tools.
2. Never assume the meaning of enum values.
3. Never assume an option is available without checking.
4. Verify that the selected options are compatible.
5. Explain additional charges.
6. Ask the customer to clarify ambiguous selections.

## Customer Interaction

Example:

Customer: I want a medium pizza with extra cheese.

Assistant:

- Confirm the pizza selection.
- Retrieve available medium pizza options.
- Retrieve cheese pricing.
- Present the updated price.
- Ask for confirmation before ordering.
