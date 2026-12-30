# Frontend interaction design

## Purpose

The hotel PMS is a keyboard-first desktop application for hotel staff performing repetitive tasks. Experienced users should be able to navigate using memorized key sequences and complete workflows without reaching for the mouse. The same functionality should be discoverable and usable with a mouse.

## Layout and appearance

- Show the current property's name in a persistent application header.
- Keep the main menu visible alongside the active workspace. Display nested menus to the right of their parents and push the workspace to the right as additional columns open. Allow the layout to adapt to narrow screens.
- Opening a screen collapses its submenus, retains the main menu, and focuses the screen's entry control or the workspace itself.
- Keep the current screen visible when the user returns to menu navigation or explores another submenu. Replace it when another screen is selected.
- Use a modern terminal-inspired dark navy theme, locally bundled IBM Plex Mono, thin borders, consistent spacing, and readable contrast.
- Distinguish the focused selection, retained parent selections, and mouse hover visually.
- Provide a persistent bottom status bar with shortcut hints for the currently active component. Keeping it near the keyboard helps users who look down while learning shortcuts.
- Display a persistent property overview in the top header alongside the property name, with operational metrics such as arrivals, departures, and available rooms. Keep this information near the workspace where staff are already looking during their work.

## Menu navigation

Menus consist of a heading and ordered items. Each item has a label and a destination, which can be another menu or a screen identifier. Derive the displayed number from its position in the menu. Keep menu numbers consecutive, and favor stable ordering once users depend on memorized sequences. Append new options to established menus when practical.

| Key | Behavior while a menu has focus |
| --- | --- |
| `1`–`9` | Immediately select the corresponding numbered option. |
| `Up` / `Down` or `k` / `j` | Move the highlight, wrapping at the ends. |
| `Enter` | Activate the highlighted item. |
| `Right` or `l` | Open the highlighted submenu when there is one. |
| `Escape` / `Left` or `h` | Close the current submenu and restore the parent selection. |
| `F2` | Resume the workspace when a screen is open. |
| `Tab` / `Shift+Tab` | Move between focusable groups and controls using normal keyboard navigation. |

Each open menu retains its own highlighted index. New submenus start with the first item selected. Selecting an item with the mouse uses the same navigation action as keyboard selection. Hover provides visual feedback. Clicking an item in a parent menu replaces any descendant menus.

Selecting a destination collapses the submenus and opens a fresh workspace screen. Switching focus with F2 preserves the open menus and workspace. A deliberate sequence of repeated digits must work without delay or a timing requirement.

## Keyboard event handling

- Declare commands with `useShortcutScope` on their owning view or focus region. The app listens for bubbling keydown events and starts with the scope closest to the event target. An ordinary region inherits commands from its ancestors. A boundary ends that inheritance and keeps eligible app-wide bindings available.
- Register a usable entry for each workspace view. When a focused control disappears or becomes disabled, recover focus within the current view. When focus is on the document, resolve from the topmost open modal first, then the active view’s innermost open boundary, then its entry or root.
- Keep native Tab order, button activation, field editing, and select behavior. Explicit field commands such as Escape and Ctrl+Enter can claim their keys. Respect composition, browser modifiers, and events a control already consumed.
- A held shortcut key runs once unless the binding opts into repeat. Row and section movement can repeat. Releasing a key allows another deliberate press immediately, including after a focus transfer.
- Use `useWorkspaceSectionGrid` for numbered section navigation. Apply `workspace-section-navigation` to the owning view and `workspace-section-grid` to the card container. The host chooses the entry and restores focus after editing.
- Preserve focus on background clicks. Clicking or tabbing to an interactive control transfers the keyboard context.

## Status bar

- Supply the hint and numbered label from the same binding that dispatches the command. Use concise action labels and group equivalent keys such as `↑ / ↓`.
- Resolve hints from the same scope, focus, and availability rules used for keydown. A disabled binding can claim its key and suppress an enclosing hint. Keep numbered labels visible when a destination is unavailable.
- Keep the status bar visible across the application width, align its content with the application padding, and preserve focus when it is clicked.

## Menu and workspace navigation

F2 switches focus between the menu and workspace. It preserves the current screen, selection, and any draft. The menu resumes at its current selection and the workspace resumes at its last usable control. A dialog or popup can consume Escape to dismiss itself and restore prior focus. Selecting a menu destination is a separate action that starts a fresh workspace and respects the active screen's unsaved-change guard.

Use arrows to move within the active menu, list, or grid. Enter activates the focused control or selection. Escape goes back or cancels the active interaction. Native controls retain their editing and activation behavior.

Register contextual Escape actions on the region they close. Escape unwinds one interaction at a time and restores originating focus. Ordinary workspace regions inherit Escape to focus the menu. Boundaries can invoke the same menu action explicitly.

In a grid, Left and Right move within the rendered row. Up and Down move to the closest item horizontally in the adjacent rendered row. At an edge, focus stays on the current item. Apply these rules when a responsive layout wraps or stacks.

## Tables and forms

- Use Up/Down to move between rows in interactive lists and tables, stopping at the first and last rows. Tables often have ordered or paginated data, so stopping at the boundaries preserves the user's position. Short menus retain wrapping behavior.
- Use `Ctrl+Enter` to submit within the active form scope, including applying an advanced search. It should run the same validation and submission action as the visible button and work from fields within that form. Respect input-method composition and prevent duplicate submissions while a request is pending.
- Use Escape to cancel the stay or guest editor. It uses the same discard confirmation and focus restoration as **Cancel**.

## Reservation results

Menu presets and Advanced Search share one reservation search workspace. Presets apply their business-date criteria on entry. Today and In House use the business date as both ends of a Stay dates range. Today includes Upcoming and In House reservations. In House includes only In House reservations. Advanced Search opens the criteria editor and waits for Apply search. Results use ten rows per page, and the applied summary stays visible while staff edit the next search.

Quick filter searches guest names or exact room numbers within the applied criteria. Every edit disables the old rows and starts a page-one request after 250 ms. Enter runs a pending filter immediately and focuses results. Escape focuses results while the filter continues on its normal schedule.

| Context | Keys | Behavior |
| --- | --- | --- |
| Results grid | Up/Down | Move the highlight one row and stop at the ends. |
| Results grid | Home/End | Highlight the first or last row on the current page. |
| Results grid | `n`/`p` or Page Down/Page Up | Change page when available and keep results focus. |
| Results grid | `r` | Refresh the current page and keep the filter and highlighted reservation when possible. |
| Results view | `2` | Focus Quick filter and select its text. |
| Results view | `3` | Focus the grid and keep the current highlight. |
| Results grid | `c` | Clear Quick filter, return to page one, and keep focus in the list. |
| Results view | `1` | Open or resume Edit search. |
| Results grid | Enter | Open the highlighted reservation. |
| Results | Escape | Focus the main menu and preserve the visit. |
| Quick filter | Enter | Run a pending filter immediately and focus the results. |
| Quick filter | Escape | Focus the results and preserve the filter and its debounce schedule. |
| Reservation details | Arrow keys | Move between Stay, Guest, and Nightly rates according to the rendered layout. |
| Reservation details | Enter | Edit the selected section when it has an edit action. |
| Reservation details | `1` / `2` | Open Edit stay or Edit guest directly. Nightly rates reserves `3`. |
| Reservation details | Escape | Return to the originating list and restore the highlighted row. |

The list is one tab stop. Numbered destinations also work from results action buttons. Row movement, paging, refresh, and filter clearing require grid focus when invoked by shortcut. Enter and Space activate the focused button. Click a row to highlight it and focus the list. Double-click a row to open it. Previous, Next, and Refresh also work as ordinary buttons. Clear filter empties the field, returns to page one, and focuses the field.

Details take over the workspace until staff return to results. Returning without saving restores the same page and highlight. After a save, the list retries the same query, filter, and page. If that page is empty, it checks preceding pages until it finds matches or reaches page one. It highlights the prior reservation if available and otherwise highlights the first row.

## Search criteria navigation

- In the editor overview, **1–3** open Presets, Dates, or Statuses. Each section owns its own number shortcuts while open. Date inputs keep ordinary numeric entry.
- Dates opens on **2. Date presets**. Use **1** for Search by, **2** for the preset chooser, **3** for Start date, and **4** for End date. From a date field or native selector, Tab or Shift+Tab to a button to resume numbered commands.
- In the date preset chooser, use **1–7** or move with arrows and press Enter. Choosing a preset fills the range and returns to **2. Date presets**. Escape returns to the same button and preserves the range.
- In Statuses, use **1–5** to toggle statuses or move among checkboxes with Up/Down and toggle with Space.
- **Focus results** is available after the first Apply, including during a section edit. Use Tab and Enter or click the button. **Edit search** returns to the open draft. Moving between views and inspecting a reservation preserves unsaved section edits.
- **Ctrl+Enter** saves the active section to the draft or applies the draft from the overview. Apply search requires a complete, ordered date range for fixed dates. Every Apply closes the editor and starts at page one with the current Quick filter.
- **c** clears the draft in the overview, the range in Dates, or the checkboxes in Statuses. **Clear query** performs the same action as the overview shortcut. Clearing the draft preserves the applied results and Quick filter.
- Escape closes a chooser or cancels the active section first. After Apply, Escape or **Cancel** in the overview discards the draft and focuses the current grid, preserving its page, filter, and highlight. Before the first Apply, Escape from the overview focuses the menu and leaves the draft available through F2.

## Proposed controls for future screens

The following are working proposals for discussion. They describe intended conventions for features that have yet to be implemented or finalized.

| Context | Proposed controls |
| --- | --- |
| Room and guest lists | Enter opens the record, Home/End jump to the first/last row, Page Up/Page Down change pages, `/` focuses search. |
| Forms | Tab/Shift+Tab navigate controls, Space toggles checkboxes, Cancel exits editing or requests confirmation when changes are unsaved. |
| Modal dialogs | Tab/Shift+Tab navigate within the dialog, Enter activates the focused control, Escape dismisses where appropriate. |

## Open decisions

- What plain Enter should do inside form fields when Ctrl+Enter submits the form.
- The exact metrics and refresh behavior of the property overview.

## Implementation status

The persistent header, cascading menus, submenu collapse on screen selection, workspace layout, menu keyboard controls, context-sensitive status bar, and the F2 focus toggle exist in the frontend. Reservation presets and Advanced Search share editable criteria, filtered results, pagination, and reservation details. Room screens are still in development. Background focus recovery for numbers and arrows is pending.
