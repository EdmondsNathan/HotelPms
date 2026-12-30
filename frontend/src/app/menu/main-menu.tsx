import './main-menu.css'
import { useLayoutEffect, useState, type RefObject } from 'react'
import { shortcut, useShortcutScope } from '../status-bar/shortcut-context'
import { reservationListScreens } from '../../features/reservations/search/reservation-list-presets'

import type { Destination } from '../destination'

// Menu Types
type Menu = {
  heading: string
  buttons: Button[]
}

type Button = {
  label: string
  destination: Menu | Destination
}

type OpenMenu = {
  menu: Menu
  selection: number
}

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
  onSelectDestination: (destination: Destination, label: string) => boolean
}

export default function MainMenu({ menuRef, activeButton, onSelectDestination }: MainMenuProps) {
  // Navigation State
  const [openMenus, setOpenMenus] = useState<OpenMenu[]>([{ menu: mainMenu, selection: 0 }])

  const menuIndex = openMenus.length - 1
  const activeMenu = openMenus[menuIndex]!
  const selected = activeMenu.menu.buttons[activeMenu.selection]
  const numberBindings = activeMenu.menu.buttons.map((button, index) =>
    menuNumber(button, index, menuIndex))
  useShortcutScope(menuRef, { bindings: [
    ...numberBindings,
    shortcut(['ArrowUp', 'ArrowDown'], 'Navigate', key => moveSelection(key === 'ArrowUp' ? -1 : 1),
      { repeat: true, display: '↑ / ↓' }),
    shortcut('Enter', 'Open', () => selectButton(menuIndex, activeMenu.selection)),
    shortcut('ArrowRight', 'Open submenu', () => selectButton(menuIndex, activeMenu.selection),
      { enabled: selected !== undefined && typeof selected.destination !== 'string', display: '→' }),
    shortcut(['Escape', 'ArrowLeft'], 'Back to parent menu', () => setOpenMenus(openMenus.slice(0, -1)),
      { enabled: menuIndex > 0, display: 'Esc / ←' }),
  ] })

  function menuNumber(button: Button, index: number, owner: number) {
    return shortcut(String(index + 1), button.label, () => selectButton(owner, index))
  }

  function moveSelection(direction: number) {
    const count = activeMenu.menu.buttons.length
    const selection = (activeMenu.selection + direction + count) % count
    setOpenMenus([...openMenus.slice(0, menuIndex), { ...activeMenu, selection }])
  }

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
      if (onSelectDestination(button.destination, button.label)) {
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
    <nav ref={menuRef} className="menu-container" aria-label="Main menu">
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
                <span className="menu-number">{menuNumber(button, index, menuIndex).keys[0]}.</span>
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
