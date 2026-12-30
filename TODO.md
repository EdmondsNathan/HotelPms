# Roadmap

## Backlog

- [ ] Build room screens for all rooms, dirty rooms, clean rooms, and out-of-order rooms.
- [ ] Display the business date and operational metrics in the top property header, including arrivals, departures, and available rooms.
- [ ] Implement check-in, checkout, and room assignment workflows.
- [ ] Implement night audit to mark remaining arrivals for the business date as no-shows and advance the property's business date when the audit completes.
  - Reservation invariant after night audit is implemented: an Upcoming reservation's arrival date must be on or after its property's business date. Convert remaining Upcoming arrivals to No-Show before advancing the business date.
  - Night audit must also ensure that each reservation still In House has a scheduled checkout date on or after the new business date.
- [ ] MCP server

## To Do

- [ ] Standardize implementation of business rules. They should probably be extracted out from being tangled in application and domain
- [ ] Improve the keyboard shortcut status bar. Maybe create sections for universal shortcuts such as escape, be intentional about ordering
- [ ] Build the advanced reservation search form with its own query state.

## In Progress

- [ ] Add departing reservation status. Decide if this will be an actual status or if it will be calculated by in-house & date out == business date

## Review

## Done

- [x] Build reservation screens using shared results and predefined queries for check-ins, checkouts, and in-house guests.
- [x] Add keyboard row selection, pagination, and record navigation to reservation results.
- [x] Store a named IANA time zone per property and display the property-local time and UTC offset in the header.
- [x] Build numbered, cascading menus with keyboard and mouse navigation.
- [x] Add the persistent property header and workspace layout.
- [x] Refactor workspace screen rendering into a switch statement.
- [x] Preserve keyboard control after background clicks.
- [x] Clicking on menus should put keyboard focus in that window
- [x] Add the bottom status bar with context-sensitive keyboard shortcuts. This should be derived from info passed by screens
- [x] Add vim hjkl aliases for arrow key navigation. Do not include in shortcut hints as most users will not care for this feature(But I will! This is for me)
- [x] Add a property business date and expose it through the property API. Use it as "today" for operational queries.

## Design Notes

- [Frontend interaction design](frontend/docs/interaction-design.md)
