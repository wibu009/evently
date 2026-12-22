# Order Fulfillment Saga — Ticketing Module

## Overview

Selling tickets is a distributed transaction across three concerns that must never drift apart:

1. **Inventory** — `ticket_types.available_quantity` must not oversell and must not leak stock.
2. **Money** — a payment must exist for every confirmed order and every order must have exactly one definitive outcome.
3. **Tickets** — customers must only receive tickets for orders that were actually paid.

The Ticketing module implements this as an **orchestrated saga**: `OrderFulfillmentSaga`, a MassTransit state machine stored
in the `ticketing` schema. It reacts to facts (order created, payment succeeded, deadline reached, cancellation requested)
and asks for the next step. Every step is idempotent, so a message that arrives twice is harmless.

```
                    ┌── PaymentAttemptFailed (stay, count attempts)
 OrderCreated ─► AwaitingPayment ──PaymentSucceeded──► Paid ──TicketsIssued──► Fulfilled
                    │                                   │                        │
         Deadline / Cancel                         Cancel                     Cancel
                    ▼                                   ▼                        ▼
                Releasing ──Released──► Expired | Canceled          Refunding ──Refunded──► Refunded
```

Money that arrives after the seats went back on sale is refunded automatically.

## The happy path

```
Checkout (POST /orders)
  └─ CreateOrderCommandHandler  [one database transaction, row locks]
       ├─ reserve stock, create the order (Pending, with a payment deadline)
       └─ commit; events leave through the outbox
Customer pays on the gateway
  └─ Payments service confirms with the provider → PaymentSucceeded
       └─ saga: order Paid → issue the tickets → Fulfilled
```

A free order skips the payment and goes straight to Paid.

## Timeout and compensations

What happens when the happy path breaks:

| Trigger                                  | Order state | Compensation steps                                                        |
|------------------------------------------|-------------|---------------------------------------------------------------------------|
| Gateway declines a payment               | `Pending`   | none: the customer may try again until the deadline                       |
| Customer abandons checkout (deadline)    | `Expired`   | payment marked `Failed` + release inventory + customer notice             |
| Customer cancels a **pending** order     | `Canceled`  | release inventory + customer notice                                       |
| Customer cancels a **paid** order        | `Refunded`  | gateway refund + archive issued tickets + release inventory + notice      |

The **timeout** of the saga is enforced by `ProcessOrderExpirationsJob` (Quartz). Every
`Ticketing:Orders:ExpirationIntervalInSeconds` it finds orders with
`status = Pending AND payment_due_utc < now()` and tells the saga that the deadline
was reached. The step is idempotent and therefore safe to race against a late payment result.

Inventory release (`TicketType.Restock`) is guarded in the domain: it cannot push
`available_quantity` above the original capacity, which makes double-restock bugs impossible.

## Refunds

* `RefundOrderCommand` (used by canceling a paid order) refunds the remaining balance of the
  order's payment; a full refund flips the order to `Refunded`, which fans out to
  ticket archival (`ArchiveOrderTicketsCommand`) and restock.
* `RefundPaymentCommand` (`PUT payments/{id}/refund`, needs a recent sign-in) supports partial refunds;
  only a fully refunded payment transitions the order.
* `RefundPaymentsForEventCommand` (event-cancellation saga) also transitions fully refunded
  orders to `Refunded`, so event cancellations no longer leave orders stuck in `Pending`.

The gateway refund runs asynchronously in the Payments service, with an idempotency key so that a retry never refunds twice.

## Payment gateways

Payments live in their own service (`Evently.Payments.Api`), the only holder of gateway credentials. Ticketing asks it for a
checkout through an authenticated internal API and learns the result from integration events.

* **Stripe**: the customer confirms the PaymentIntent in the browser with Stripe.js. Webhooks are verified and treated as a
  hint: the state is read again from Stripe. Requests carry an idempotency key, so a retry never charges or refunds twice.
* **PayOS**: for organizers who connect their own account; some refunds are recorded by hand.
* **Fake**: the default in Development, with Approve and Decline buttons. It is refused in every other environment.

Configuration: `Payments:*` in the Payments service, see the README.

## Promo codes

Promo codes are created by organizers (`POST organizations/{id}/promo-codes`) as percentage or fixed-amount discounts
with optional redemption limits and validity windows. Checkout applies the code
(`POST /orders` with a promo code); the discount is validated against the code's currency and
validity, and the pending payment is created for the **net** amount. Redemptions are only
counted when the order is **paid** (`RedeemPromoCodeCommand` via the outbox), so abandoned
checkouts never burn a limited code.

## Waiting list

Customers join the waiting list of a sold out ticket type (`PUT waiting-lists/{id}/join`).
Whenever the fulfillment saga releases inventory back into a ticket type
(`TicketTypeRestockedDomainEvent` — canceled, expired, or refunded orders), the earliest
waiting customers are notified in FIFO order (`NotifyWaitingListCommand`).

## Invariants enforced by the design

* A customer can never receive tickets for an unpaid order (issuance is triggered by `OrderPaidDomainEvent` only).
* Stock can never go negative (pessimistic lock + domain guard) and never exceed capacity after restock.
* Every pending order has a bounded lifetime (`PaymentDueUtc`), so abandoned checkouts cannot lock inventory forever.
* Every saga step is an idempotent handler (outbox-consumer table) — replaying messages is safe.
* Every order ends in exactly one terminal state: `Paid`, `Canceled`, `Expired`, or `Refunded`.

## Configuration (`Ticketing:Orders`)

| Key                          | Default | Meaning                                        |
|------------------------------|---------|------------------------------------------------|
| `PaymentTimeoutMinutes`      | 15      | How long a pending order holds inventory       |
| `ExpirationIntervalInSeconds`| 60      | Sweep interval of the expiration job           |
| `ExpirationBatchSize`        | 100     | Max stale orders expired per sweep             |
