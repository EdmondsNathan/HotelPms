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

- Components own their local keyboard behavior. `MainMenu` handles menu navigation, tables handle row navigation, and forms and dialogs handle their respective controls.
- `App` owns the active screen and the F2 focus toggle. It remembers the last workspace control and uses the workspace entry or container if that control is unavailable.
- `Workspace` focuses the active screen's registered entry control on selection. Each screen chooses that control. If the control mounts later, focus moves to it only while the workspace itself still has focus.
- Handle keyboard events at the component that owns the interaction. When a component consumes an event, call `preventDefault()`. A fallback handler for the same event should respect `event.defaultPrevented`.
- Use `useWorkspaceSectionGrid` for numbered section navigation. Apply `workspace-section-navigation` to the keyboard scope and `workspace-section-grid` to its card container. The shared styles highlight the active section. The host decides when to focus the panel or register it as a workspace entry.
- Synchronize DOM focus with the active selection. Keep focus indicators visible and restore focus deliberately after navigation, especially when a focused element is removed.
- Scope single-key shortcuts to their relevant component. Preserve ordinary typing, text editing, browser shortcuts, and input-method composition when editing fields. Avoid repeated activation from a held number or Enter key.
- In components with arrow-key navigation, use `normalizeNavigationKey` to support plain lowercase `h`, `j`, `k`, and `l` as aliases for `Left`, `Down`, `Up`, and `Right` respectively. Apply the aliases within the component's navigation context, preserving ordinary typing and modified shortcuts.
- Clicking a non-interactive background must preserve the last active component's keyboard context, including menu or workspace selection. Subsequent shortcuts should work without an extra click or Escape press. Intentional interaction with another component transfers the active context normally.

## Status bar

- Adding, changing, or removing a keyboard shortcut requires updating its status bar hint in the same change, except for Vim arrow-key aliases (`h`, `j`, `k`, `l`), which use the existing arrow-key hints. Shortcut implementations are complete when their behavior and displayed hints agree.
- The component that owns the keyboard interaction must declare its hints using `useShortcuts(ref, shortcuts)` from [`shortcut-context.ts`](../src/features/status-bar/shortcut-context.ts). Attach the ref to the element containing the relevant focusable controls.
- Derive the hints from the same interaction state that governs keyboard handling. Update them when the available actions or their meanings change, including changes between browsing, searching, editing, and dialogs.
- The closest registered region containing keyboard focus determines the local hints. The app shell adds the shared F2 hint, **Switch to menu** from the workspace or **Resume workspace** from the menu when a workspace exists. A screen with a local shortcut scope includes any applicable workspace fallback, such as Escape to reach the menu.
- Advertise implemented shortcuts that are available in the current context. Use concise action labels and group equivalent keys, such as `↑ / ↓` for navigation.
- Keep the status bar visible across the full application width, align its content with the application padding, and preserve keyboard focus when it is clicked.
- When verifying keyboard changes, check the displayed hints during focus transfers, state transitions, and return to the previous context.

## Menu and workspace navigation

F2 switches focus between the menu and workspace. It preserves the current screen, selection, and any draft. The menu resumes at its current selection and the workspace resumes at its last usable control. A dialog or popup can consume Escape to dismiss itself and restore prior focus. Selecting a menu destination is a separate action that starts a fresh workspace and respects the active screen's unsaved-change guard.

Use arrows to move within the active menu, list, or grid. Enter activates the focused control or selection. Escape goes back or cancels the active interaction. Native controls retain their editing and activation behavior.

Use `createScreenNavigation` for contextual Back and Activate actions and register its hints through `useShortcuts`. A screen can omit either action. The innermost interaction handles Escape first and restores the originating focus. At the top level of the workspace, Escape returns focus to the main menu.

In a grid, Left and Right move within the rendered row. Up and Down move to the closest item horizontally in the adjacent rendered row. At an edge, focus stays on the current item. Apply these rules when a responsive layout wraps or stacks.

## Tables and forms

- Use Up/Down to move between rows in interactive lists and tables, stopping at the first and last rows. Tables often have ordered or paginated data, so stopping at the boundaries preserves the user's position. Short menus retain wrapping behavior.
- Use `Ctrl+Enter` as the application-wide shortcut for submitting the active form, including applying an advanced search. It should run the same validation and submission action as the visible button and work from fields within that form. Respect input-method composition and prevent duplicate submissions while a request is pending.
- Use Escape to cancel the stay or guest editor. It uses the same discard confirmation and focus restoration as **Cancel**.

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
| Filter | Escape | Return focus to the results, preserving the filter text. |
| Results | Enter | Open the highlighted reservation. |
| Results | Escape | Focus the main menu. |
| Reservation details | Arrow keys or `h` / `j` / `k` / `l` | Move between Stay, Guest, and Nightly rates according to the rendered layout. |
| Reservation details | Enter | Edit the focused section. |
| Reservation details | `1` / `2` / `3` | Open the corresponding section’s edit action directly. |
| Reservation details | Escape | Return to the originating list and restore the highlighted row. |

The list is one tab stop. Click a row to highlight it and focus the list. Double-click a row to open it. Previous, Next, and Refresh also work as ordinary buttons. If a refreshed page is empty, Refresh moves backward to the nearest page with matches or stops at page one. Clear filter empties the field, returns to page one, and focuses the field.

## Advanced Search navigation

- In the builder or results list, **1–3** open Presets, Dates, or Statuses. **4** focuses Results once a search has run, including an empty result set.
- Escape returns from details to results, from results to the builder, and from the builder to the main menu. Results stay visible when returning to the builder. F2 switches directly to the main menu.
- **c** clears the draft in the builder, the range in Dates, the checkboxes in Statuses, or the guest and room filter in Results. Clearing the builder or an editor leaves the last applied results in place. Save commits editor changes to the draft.

## Proposed controls for future screens

The following are working proposals for discussion. They describe intended conventions for features that have yet to be implemented or finalized.

| Context | Proposed controls |
| --- | --- |
| Room and guest lists | Enter opens the record, Home/End jump to the first/last row, Page Up/Page Down change pages, `/` focuses search. |
| Forms | Tab/Shift+Tab navigate controls, Space toggles checkboxes, Cancel exits editing or requests confirmation when changes are unsaved. |
| Modal dialogs | Tab/Shift+Tab navigate within the dialog, Enter activates the focused control, Escape dismisses where appropriate. |

## Open decisions

- The implementation of background focus recovery, including whether to restore the last focused control immediately or remember the active region until the next keypress.
- What plain Enter should do inside form fields when Ctrl+Enter submits the form.
- The exact metrics and refresh behavior of the property overview.

## Implementation status

The persistent header, cascading menus, submenu collapse on screen selection, workspace layout, menu keyboard controls, context-sensitive status bar, and the F2 focus toggle exist in the frontend. Check-ins, Checkouts, and In House support filtering, row selection, and pagination. Reservation records open from the shared results list. Advanced Search and room screens are still in development. Background focus recovery for numbers and arrows is pending.
