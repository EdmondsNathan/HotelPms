# Frontend guidance

Consult [interaction-design.md](docs/interaction-design.md) when developing frontend navigation, keyboard controls, focus management, workspace layout, or styling. Preserve the established interaction conventions. Treat proposed controls and open decisions as provisional and follow the user's direction.

Whenever you add, change, or remove a keyboard shortcut, update its owning component's binding and status bar hint together using `useShortcutScope`. Follow the [status bar conventions](docs/interaction-design.md#status-bar) and verify that the displayed hints match the available shortcuts as focus and interaction state change.
