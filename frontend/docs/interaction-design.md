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
| `Up` / `Down` | Move the highlight, wrapping at the ends. |
| `Enter` / `Right` | Activate the highlighted item. |
| `Left` / `Escape` | Close the current submenu and restore the parent selection. |
| `Tab` / `Shift+Tab` | Move between focusable groups and controls using normal keyboard navigation. |

Each open menu retains its own highlighted index. New submenus start with the first item selected. Selecting an item with the mouse uses the same navigation action as keyboard selection. Hover provides visual feedback. Clicking an item in a parent menu replaces any descendant menus.

After a destination screen opens, all submenus collapse. Escape from the screen focuses the main menu. This provides a predictable starting point for memorized sequences. For example, `Escape`, `2`, `2` navigates from a screen to Dirty Rooms using the current menu order. A deliberate sequence of repeated digits must work without delay or a timing requirement.

## Keyboard event handling

- Components own their local keyboard behavior. `MainMenu` handles menu navigation, tables handle row navigation, and forms and dialogs handle their respective controls.
- `App` owns the active screen, shared focus coordination, and fallback Escape handling.
- `Workspace` focuses the active screen's registered entry control on selection. Each screen chooses that control. If the control mounts later, focus moves to it only while the workspace itself still has focus.
- Handle keyboard events at the component that owns the interaction. When a component consumes an event, call `preventDefault()`. A fallback handler for the same event should respect `event.defaultPrevented`.
- Synchronize DOM focus with the active selection. Keep focus indicators visible and restore focus deliberately after navigation, especially when a focused element is removed.
- Scope single-key shortcuts to their relevant component. Preserve ordinary typing, text editing, browser shortcuts, and input-method composition when editing fields. Avoid repeated activation from a held number or Enter key.
- In components with arrow-key navigation, use `normalizeNavigationKey` to support plain lowercase `h`, `j`, `k`, and `l` as aliases for `Left`, `Down`, `Up`, and `Right` respectively. Apply the aliases within the component's navigation context, preserving ordinary typing and modified shortcuts.
- Clicking a non-interactive background must preserve the last active component's keyboard context, including menu or workspace selection. Subsequent shortcuts should work without an extra click or Escape press. Intentional interaction with another component transfers the active context normally.

## Status bar

- Adding, changing, or removing a keyboard shortcut requires updating its status bar hint in the same change, except for Vim arrow-key aliases (`h`, `j`, `k`, `l`), which use the existing arrow-key hints. Shortcut implementations are complete when their behavior and displayed hints agree.
- The component that owns the keyboard interaction must declare its hints using `useShortcuts(ref, shortcuts)` from [`shortcut-context.ts`](../src/features/status-bar/shortcut-context.ts). Attach the ref to the element containing the relevant focusable controls.
- Derive the hints from the same interaction state that governs keyboard handling. Update them when the available actions or their meanings change, including changes between browsing, searching, editing, and dialogs.
- The closest registered region containing keyboard focus determines the entire set of displayed hints. Include any parent or application-wide shortcuts that still apply in that region, such as Escape with the appropriate action label.
- Advertise implemented shortcuts that are available in the current context. Use concise action labels and group equivalent keys, such as `↑ / ↓` for navigation.
- Keep the status bar visible across the full application width, align its content with the application padding, and preserve keyboard focus when it is clicked.
- When verifying keyboard changes, check the displayed hints during focus transfers, state transitions, and return to the previous context.

## Escape and workflow navigation

Escape is the universal back key. The most local interaction gets the first opportunity to handle it. The following order describes the intended behavior as features are added.

1. Dismiss an open dialog or popup and restore the prior focus.
2. Exit editing or return to the previous step of the current workflow. Protect unsaved changes from accidental loss.
3. Return from record details to the list or screen that opened them, preserving the workflow context where possible.
4. At the top level of a workspace screen, return focus to the main menu while keeping the screen visible.
5. Within menu navigation, close the current submenu and restore its parent selection.
6. At the root main menu, Escape has no further action. Repeated Escape presses eventually return the user to the root menu and keep them there.

## Tables and forms

- Use Up/Down to move between rows in interactive lists and tables, stopping at the first and last rows. Tables often have ordered or paginated data, so stopping at the boundaries preserves the user's position. Short menus retain wrapping behavior.
- Use `Ctrl+Enter` as the application-wide shortcut for submitting the active form, including applying an advanced search. It should run the same validation and submission action as the visible button and work from fields within that form. Respect input-method composition and prevent duplicate submissions while a request is pending.

## Reservation results

Check-ins, Checkouts, and In House share a paginated results list. The filter searches by guest name or exact room number within the current screen. Applying a filter resets to page one. A new page highlights its first reservation and an empty page has no highlighted row.

| Context | Keys | Behavior |
| --- | --- | --- |
| Results | Up/Down or `k`/`j` | Move the highlight one row and stop at the ends. |
| Results | Home/End | Highlight the first or last row on the current page. |
| Results | `n`/`p` or Page Down/Page Up | Change page when available and keep results focus. |
| Results | `r` | Refresh the current page and keep the filter and highlighted reservation when possible. |
| Results | `/` | Focus the filter and select the current text. |
| Results | `c` | Clear the filter, return to page one, and keep focus in the list. |
| Filter | Enter | Return to the results and highlight the first match when available. |
| Filter | Escape | Return to the results with the current filter text. |
| Results | Escape | Return to the main menu and keep the current results on screen. |

The list is one tab stop. Click a row to highlight it and focus the list. Previous, Next, and Refresh also work as ordinary buttons. If a refreshed page is empty, Refresh moves backward to the nearest page with matches or stops at page one. Clear filter empties the field, returns to page one, and focuses the field.

## Proposed controls for future screens

The following are working proposals for discussion. They describe intended conventions for features that have yet to be implemented or finalized.

| Context | Proposed controls |
| --- | --- |
| Reservation results | Enter opens the highlighted record. |
| Room and guest lists | Enter opens the record, Home/End jump to the first/last row, Page Up/Page Down change pages, `/` focuses search. |
| Forms | Tab/Shift+Tab navigate controls, Space toggles checkboxes, Escape exits editing or requests confirmation when changes are unsaved. |
| Modal dialogs | Tab/Shift+Tab navigate within the dialog, Enter activates the focused control, Escape dismisses where appropriate. |

## Open decisions

- The implementation of background focus recovery, including whether to restore the last focused control immediately or remember the active region until the next keypress.
- What plain Enter should do inside form fields when Ctrl+Enter submits the form.
- The exact metrics and refresh behavior of the property overview.

## Implementation status

The persistent header, cascading menus, submenu collapse on screen selection, workspace layout, menu keyboard controls, context-sensitive status bar, and fallback Escape focus recovery exist in the frontend. Check-ins, Checkouts, and In House support filtering, row selection, and pagination. Advanced Search, record opening, and room screens are still in development. Background focus recovery for numbers and arrows is pending.
