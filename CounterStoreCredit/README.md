# Counter Store Credit

Allows same-visit trade-in credit when selling items to a counter customer whose remaining budget is below the negotiated price.

## How it works
- When you sell an item to a counter customer and their remaining cash budget is less than the negotiated value, the unpaid remainder is tracked as temporary **Store Credit** for that customer's current visit.
- When buying an item from that same customer during the same visit, `playerCash + storeCredit` is used for affordability checks, and **Store Credit** is spent before cash.
- **Reputation (no double-dip):** Normal trade reputation is awarded immediately on the sale. The extra `+1` free/underpaid-item reputation bonus is deferred until the customer leaves and is awarded only on whatever Store Credit remains unspent.
- Unused Store Credit expires when the customer leaves (it does not carry over to other customers or visits).
