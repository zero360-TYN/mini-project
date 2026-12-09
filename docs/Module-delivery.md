Module: Delivery & address Management

This module allows users to manage and save their delivery addresses while supporting real-time delivery updates.
Users can enter, edit, and store their delivery addresses for a convenient ordering experience.
The system can also track the delivery status and location of their orders.
The system integrates GPS and Google Maps API to provide real-time order tracking.
Users can view the delivery driver's current location on the map and monitor the delivery progress until the order arrives at their specified address.

## Address book (implemented)

- The navigation location pill is rendered by `LocationPillViewComponent` and opens a SweetAlert2 picker (`wwwroot/js/address-book.js`).
- The picker lists the signed-in customer's saved addresses, remembers the chosen address in the `HonkaiDeliveryAddressId` cookie, and links to the add/edit page and the full address book.
- `/Address` lists saved addresses with pagination, set-default, "deliver here", edit, and delete actions. `ORDERS -> ADDRESS` is `Restrict`, so an address used by a past order cannot be deleted.
- `/Address/Edit/{id?}` creates or edits an address. The recipient, phone, street, postcode, city, state, and default flag are validated server-side.
- The edit page embeds Google Maps (`Google:ApiKey`) with a draggable marker, Places search, reverse geocoding, and "use my current location". Latitude/longitude are stored in `ADDRESS` and checked against the rough bounds of Malaysia on the server.
- Checkout defaults to the address chosen in the navigation picker, falling back to the marked default address.

## Delivery dispatch and live order status (implemented)

- `IDeliveryService` handles dispatch. A driver is **available** when they have no `DELIVERY` row in
  `Pending`, `Assigned`, `PickedUp`, or `InTransit`; the lowest available driver id is assigned.
- `AssignDriverForOrderAsync` creates the `DELIVERY` row with status `Assigned` for a
  `ReadyForPickup` order that has no delivery yet. It is idempotent, and when every driver is busy
  the order stays unassigned and the customer sees "finding an available rider".
- `/Order` is the customer's delivery dashboard. It shows the full order timeline
  (`Pending` → `Confirmed` → `Preparing` → `ReadyForPickup` → `OutForDelivery` → `Delivered`),
  the assigned rider's name, phone, vehicle and pickup time, and filters for `Delivered` and
  `Cancelled` orders. It replaces the old `My Order` navigation entry.
- `/Order/History` remains the paginated history of every order and is linked from the dashboard.
- The dashboard and order detail page reconcile dispatch before reading orders, so a ready order
  without a delivery is assigned a rider as soon as it is viewed. Future order-status transitions
  should call `IDeliveryService.AssignDriverForOrderAsync` when moving an order to `ReadyForPickup`.
