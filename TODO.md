# Roadmap

## Backlog

- [ ] Implement night audit to mark remaining arrivals for the business date as no-shows and advance the property's business date when the audit completes.
- [ ] Display the business date and operational metrics in the top property header, including arrivals, departures, and available rooms.
- [ ] Implement check-in, checkout, and room assignment workflows.
- [ ] Build room screens for all rooms, dirty rooms, clean rooms, and out-of-order rooms.

## To Do

- [ ] Add the bottom status bar with context-sensitive keyboard shortcuts. This should be derived from info passed by screens
- [ ] Add a property business date and expose it through the property API. Use it as "today" for operational queries.
- [ ] Add a property time-zone setting for displaying local times and determining the UTC offset. Decide whether to store a fixed offset or a named time zone. A named time zone supports daylight saving changes.
- [ ] Build reservation screens using shared results and predefined queries for check-ins, checkouts, and in-house guests.
- [ ] Add keyboard row selection, pagination, and record navigation to reservation results.
- [ ] Build the advanced reservation search form with its own query state.

## In Progress

- [ ] Clicking on menus should put keyboard focus in that window

## Review

## Done

- [x] Build numbered, cascading menus with keyboard and mouse navigation.
- [x] Add the persistent property header and workspace layout.
- [x] Refactor workspace screen rendering into a switch statement.
- [x] Preserve keyboard control after background clicks.

## Design Notes

- [Domain model](notes/domain.md)
- [Frontend interaction design](frontend/docs/interaction-design.md)
