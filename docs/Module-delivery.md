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

- Dispatch is **manual**: an admin chooses the driver from `/Admin/Orders` after the order reaches
  `ReadyForPickup`. The customer pages never assign a driver automatically.
- `/Admin/Orders` is a work queue: cancelled orders and orders that are both delivered and paid are
  hidden. A delivered cash order whose payment is still pending remains visible so its cash payment
  can be recorded.
- `IDeliveryService.AssignDriverAsync(orderId, driverId)` creates the `DELIVERY` row with status
  `Assigned`. It only accepts an order that is `ReadyForPickup` and has no delivery yet, and only a
  driver with no active delivery (`Pending`, `Assigned`, `PickedUp`, or `InTransit`).
- The admin order page shows every driver, marks busy drivers in the dropdown, and reports the
  outcome (already assigned, wrong status, or driver busy) through the normal success/error alerts.
  Assigning a driver reloads the page and scrolls to that order.
- The customer tracking page polls `/Order/TrackingState/{id}` and reloads when an admin assigns a
  driver or the delivery state changes, so an open page does not stay stale.
- `/Order` is the customer's delivery dashboard. It shows the full order timeline
  (`Pending` → `Confirmed` → `Preparing` → `ReadyForPickup` → `OutForDelivery` → `Delivered`),
  the assigned rider's name, phone, vehicle and pickup time, and filters for `Delivered` and
  `Cancelled` orders. It replaces the old `My Order` navigation entry.
- `/Order/History` remains the paginated history of every order and is linked from the dashboard.
- `/Order/Track/{id}` shows the rider's simulated live route on Google Maps. The kitchen is fixed at
  `3.215437178919853, 101.72818902077735`; the destination comes from the delivery address. The page
  draws the route and animates the rider marker, using recorded `TRACKING_LOCATION` points when
  available and a straight fallback otherwise.
- The tracking animation is a visual demo only. Setting an order to `OutForDelivery` in the admin
  page immediately marks the order and delivery `Delivered`, records `delivered_time`, and frees the
  driver. It does not depend on the customer opening the tracking map. Driver availability is derived
  from active delivery statuses, not a stored flag.
- The map needs `Google:ApiKey`; without it the page shows a configuration message instead of a map.

## Driver management (implemented)

- `/Admin/Drivers` lists the delivery fleet with pagination and a name/phone/vehicle search. Each card
  shows availability, phone, completed deliveries and total deliveries. Fleet availability is derived
  from active delivery statuses, not a stored flag, so it always matches the dispatch screen.
- `/Admin/DriverEdit/{id?}` adds or edits a driver. Name, phone and vehicle number are validated
  server-side; the vehicle number is stored uppercase. A phone number can belong to only one driver
  (formatting is ignored, so `+60 12-345 6789` and `+60123456789` collide), and editing a driver
  keeps their own number valid. Editing a busy driver's contact details is allowed and does not
  affect their current delivery.
- `POST /Admin/DeleteDriver` removes a driver only when no `DELIVERY` row references them. Seeded and
  historical drivers keep their delivery history (`DELIVERY -> DRIVER` is `Restrict`), so the delete
  button is disabled with an explanation on every card that has deliveries.
- The admin dashboard and `/Admin/Orders` link to the driver list, and `/Admin/Orders` still assigns
  the chosen driver from the dispatch dropdown.
