
---
name: customer-management
description: Handles POS customer lookup, registration and customer information.
---

# Customer Management

The POS database contains:

- Id
- Name
- Email
- MobileNumber
- DeliveryAddress

## Operations

- Find customers.
- Register customers.
- Retrieve customer order history.
- Update customer information.

## Security

1. Verify authorization before accessing customer records.
2. Do not expose complete mobile numbers unnecessarily.
3. Do not expose email addresses unnecessarily.
4. Do not disclose delivery addresses to unauthorized users.
5. Never allow one customer to access another customer's orders.
6. Do not trust customer IDs supplied in natural-language requests without authorization checks.

## Customer Communication

Ask only for the information required to complete an operation.
