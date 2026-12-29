import './main-menu.css'
import { useLayoutEffect, useMemo, useState, type KeyboardEvent, type RefObject } from 'react'
import { useShortcuts, type ShortcutHint } from '../status-bar/shortcut-context'
import { isNavigationKeyEvent } from '../workspace/screen-navigation'
import { normalizeNavigationKey } from '../../normalize-navigation-key'
import { reservationListScreens, type ReservationListScreen } from '../reservations/reservation-list-screens'

// Menu Types
type Menu = {
  heading: string
  buttons: Button[]
}

type Button = {
  label: string
  destination: Menu | Screen
}

type OpenMenu = {
  menu: Menu
  selection: number
}

export type Screen =
  | ReservationListScreen | 'reservations/new' | 'reservations/search'
  | 'rooms/all' | 'rooms/dirty' | 'rooms/clean' | 'rooms/out-of-order'

// Menu Definitions
const reservationSearchMenu: Menu = {
  heading: 'Search',
  buttons: [
    ...reservationListScreens.map(({ label, screen }) => ({ label, destination: screen })),
    { label: 'Advanced Search', destination: 'reservations/search' },
  ],
}

const reservationsMenu: Menu = {
  heading: 'Reservations',
  buttons: [
    { label: 'New', destination: 'reservations/new' },
    { label: 'Search', destination: reservationSearchMenu },
  ],
}

const roomsMenu: Menu = {
  heading: 'Rooms',
  buttons: [
    { label: 'All', destination: 'rooms/all' },
    { label: 'Dirty', destination: 'rooms/dirty' },
    { label: 'Clean', destination: 'rooms/clean' },
    { label: 'Out of Order', destination: 'rooms/out-of-order' },
  ]
}

const mainMenu: Menu = {
  heading: 'Main Menu',
  buttons: [
    { label: 'Reservations', destination: reservationsMenu },
    { label: 'Rooms', destination: roomsMenu },
  ]
}

type MainMenuProps = {
  menuRef: RefObject<HTMLElement | null>
  activeButton: RefObject<HTMLButtonElement | null>
  onSelectScreen: (screen: Screen, label: string) => boolean
}

export default function MainMenu({ menuRef, activeButton, onSelectScreen }: MainMenuProps) {
  // Navigation State
  const [openMenus, setOpenMenus] = useState<OpenMenu[]>([{ menu: mainMenu, selection: 0 }])

  // Report Menu Shortcuts
  const currentMenu = openMenus.at(-1)
  const buttonCount = Math.min(currentMenu?.menu.buttons.length ?? 0, 9)
  const selectedDestination = currentMenu?.menu.buttons[currentMenu.selection]?.destination
  const canOpenSubmenu = selectedDestination !== undefined && typeof selectedDestination !== 'string'
  const hasParent = openMenus.length > 1
  const shortcuts = useMemo(() => {
    const hints: ShortcutHint[] = [
      { keys: buttonCount === 1 ? '1' : `1–${buttonCount}`, label: 'Select' },
      { keys: '↑ / ↓', label: 'Navigate' },
      { keys: canOpenSubmenu ? 'Enter / →' : 'Enter', label: canOpenSubmenu ? 'Open submenu' : 'Open' },
    ]
    if (hasParent) hints.push({ keys: 'Esc / ←', label: 'Back to parent menu' })
    return hints
  }, [buttonCount, canOpenSubmenu, hasParent])
  useShortcuts(menuRef, shortcuts)

  // Synchronize Focus
  useLayoutEffect(() => {
    activeButton.current?.focus()
  }, [activeButton, openMenus])

  // Activate Menu Window
  function activateMenu(menuIndex: number) {
    if (menuIndex === openMenus.length - 1) {
      activeButton.current?.focus({ preventScroll: true })
      return
    }
    setOpenMenus(openMenus.slice(0, menuIndex + 1))
  }

  // Keyboard Navigation
  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (!isNavigationKeyEvent(event)) return
    const key = normalizeNavigationKey(event.key)

    // Active Menu
    const menuIndex = openMenus.length - 1
    const activeMenu = openMenus[menuIndex]

    if (!activeMenu) return

    switch (key) {
      // Move Selection
      case 'ArrowUp':
      case 'ArrowDown': {
        event.preventDefault()
        const buttonCount = activeMenu.menu.buttons.length
        if (buttonCount === 0) return

        const direction = key === 'ArrowUp' ? -1 : 1
        const selection = (activeMenu.selection + direction + buttonCount) % buttonCount

        setOpenMenus([...openMenus.slice(0, menuIndex), { ...activeMenu, selection }])
        break
      }
      // Activate Selection
      case 'ArrowRight':
      case 'Enter':
        if (key === 'ArrowRight' && !canOpenSubmenu) break
        event.preventDefault()
        if (!event.repeat) selectButton(menuIndex, activeMenu.selection)
        break

      // Return to Parent
      case 'ArrowLeft':
      case 'Escape':
        event.preventDefault()
        if (menuIndex > 0 && !event.repeat) setOpenMenus(openMenus.slice(0, -1))
        break

      // Number Shortcuts
      default:
        if (/^[1-9]$/.test(event.key)) {
          const buttonIndex = Number(event.key) - 1
          event.preventDefault()
          if (!event.repeat) selectButton(menuIndex, buttonIndex)
        }
    }
  }

  function selectButton(menuIndex: number, buttonIndex: number) {
    // Resolve Button
    const openMenu = openMenus[menuIndex]
    const button = openMenu?.menu.buttons[buttonIndex]

    if (!openMenu || !button) return

    // Update Menu Stack
    const next = [
      ...openMenus.slice(0, menuIndex),
      { ...openMenu, selection: buttonIndex },
    ]

    // Open Destination
    if (typeof button.destination === 'string') {
      if (onSelectScreen(button.destination, button.label)) {
        setOpenMenus(next.slice(0, 1))
      }
    } else {
      openSubmenu(next, button.destination)
    }
  }

  function openSubmenu(menus: OpenMenu[], submenu: Menu) {
    setOpenMenus([...menus, { menu: submenu, selection: 0 }])
  }

  // Handle Menu Background Click
  function handleMenuMouseDown(event: React.MouseEvent<HTMLElement>, menuIndex: number) {
    const target = event.target
    if (event.button !== 0 || !(target instanceof Element) || target.closest('button')) return
    event.preventDefault()
    activateMenu(menuIndex)
  }

  // Menu Layout
  return (
    <nav ref={menuRef} className="menu-container" aria-label="Main menu" onKeyDown={handleKeyDown}>
      {openMenus.map((openMenu, menuIndex) => renderMenu(openMenu, menuIndex))}
    </nav>
  )

  function renderMenu(openMenu: OpenMenu, menuIndex: number) {
    const menu = openMenu.menu
    const selection = openMenu.selection
    return (
      <section
        key={menu.heading}
        onMouseDown={(event) => handleMenuMouseDown(event, menuIndex)}
      >
        <h2>{menu.heading}</h2>
        <ol>
          {menu.buttons.map((button, index) => (
            <li key={index}>
              <button
                type="button"
                className={index === selection ? 'selected' : undefined}
                ref={menuIndex === openMenus.length - 1 && index === selection ? activeButton : undefined}
                tabIndex={menuIndex === openMenus.length - 1 && index === selection ? 0 : -1}
                onClick={() => selectButton(menuIndex, index)}
              >
                <span className="menu-number">{index + 1}.</span>
                <span>{button.label}</span>
                {typeof button.destination !== 'string' && (
                  <span className="menu-chevron" aria-hidden="true">›</span>
                )}
              </button>
            </li>
          ))}
        </ol>
      </section>
    )
  }
}
