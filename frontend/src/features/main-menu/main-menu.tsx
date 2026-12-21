import './main-menu.css'
import { useLayoutEffect, useState, type KeyboardEvent, type RefObject } from 'react'

// Menu Types
type Menu = {
  heading: string
  items: MenuItem[]
}

type MenuItem = {
  label: string
  destination: Menu | Screen
}

type OpenMenu = {
  menu: Menu
  selection: number
}

export type Screen =
  | 'reservations/checkins' | 'reservations/checkouts' | 'reservations/inhouse' | 'reservations/search'
  | 'rooms/all' | 'rooms/dirty' | 'rooms/clean' | 'rooms/out-of-order'

// Menu Definitions
const reservationsMenu: Menu = {
  heading: 'Reservations',
  items: [
    { label: 'Check Ins', destination: 'reservations/checkins' },
    { label: 'Checkouts', destination: 'reservations/checkouts' },
    { label: 'In House', destination: 'reservations/inhouse' },
    { label: 'Advanced Search', destination: 'reservations/search' },
  ]
}

const roomsMenu: Menu = {
  heading: 'Rooms',
  items: [
    { label: 'All', destination: 'rooms/all' },
    { label: 'Dirty', destination: 'rooms/dirty' },
    { label: 'Clean', destination: 'rooms/clean' },
    { label: 'Out of Order', destination: 'rooms/out-of-order' },
  ]
}

const mainMenu: Menu = {
  heading: 'Main Menu',
  items: [
    { label: 'Reservations', destination: reservationsMenu },
    { label: 'Rooms', destination: roomsMenu },
  ]
}

type MainMenuProps = {
  activeButton: RefObject<HTMLButtonElement | null>
  onSelectScreen: (screen: Screen, label: string) => void
}

export default function MainMenu({ activeButton, onSelectScreen }: MainMenuProps) {
  // Navigation State
  const [openMenus, setOpenMenus] = useState<OpenMenu[]>([{ menu: mainMenu, selection: 0 }])

  // Synchronize Focus
  useLayoutEffect(() => {
    activeButton.current?.focus()
  }, [activeButton, openMenus])

  // Keyboard Navigation
  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.altKey || event.ctrlKey || event.metaKey || event.nativeEvent.isComposing) return

    // Active Menu
    const menuIndex = openMenus.length - 1
    const activeMenu = openMenus[menuIndex]

    if (!activeMenu) return

    switch (event.key) {
      // Move Selection
      case 'ArrowUp':
      case 'ArrowDown': {
        event.preventDefault()
        const itemCount = activeMenu.menu.items.length
        if (itemCount === 0) return

        const direction = event.key === 'ArrowUp' ? -1 : 1
        const selection = (activeMenu.selection + direction + itemCount) % itemCount

        setOpenMenus([...openMenus.slice(0, menuIndex), { ...activeMenu, selection }])
        break
      }
      // Activate Selection
      case 'ArrowRight':
      case 'Enter':
        event.preventDefault()
        if (!event.repeat) selectItem(menuIndex, activeMenu.selection)
        break

      // Return to Parent
      case 'ArrowLeft':
      case 'Escape':
        event.preventDefault()
        if (menuIndex > 0) setOpenMenus(openMenus.slice(0, -1))
        break

      // Number Shortcuts
      default:
        if (/^[1-9]$/.test(event.key)) {
          const itemIndex = Number(event.key) - 1
          event.preventDefault()
          if (!event.repeat) selectItem(menuIndex, itemIndex)
        }
    }
  }

  function selectItem(menuIndex: number, itemIndex: number) {
    // Resolve Item
    const openMenu = openMenus[menuIndex]
    const item = openMenu?.menu.items[itemIndex]

    if (!openMenu || !item) return

    // Update Menu Stack
    const next = [
      ...openMenus.slice(0, menuIndex),
      { ...openMenu, selection: itemIndex },
    ]

    // Open Destination
    if (typeof item.destination === 'string') {
      // Hide all but main menu and highlight first button
      setOpenMenus(next.slice(0, 1))

      onSelectScreen(item.destination, item.label)
    } else {
      openSubmenu(next, item.destination)
    }
  }

  function openSubmenu(menus: OpenMenu[], submenu: Menu) {
    setOpenMenus([...menus, { menu: submenu, selection: 0 }])
  }

  // Menu Layout
  return (
    <nav className="menu-container" aria-label="Main menu" onKeyDown={handleKeyDown}>
      {openMenus.map((openMenu, menuIndex) => renderMenu(openMenu, menuIndex))}
    </nav>
  )

  function renderMenu(openMenu: OpenMenu, menuIndex: number) {
    const menu = openMenu.menu
    const selection = openMenu.selection
    return (
      <section key={menu.heading}>
        <h2>{menu.heading}</h2>
        <ol>
          {menu.items.map((item, index) => (
            <li key={index}>
              <button
                type="button"
                className={index === selection ? 'selected' : undefined}
                ref={menuIndex === openMenus.length - 1 && index === selection ? activeButton : undefined}
                tabIndex={menuIndex === openMenus.length - 1 && index === selection ? 0 : -1}
                onClick={() => selectItem(menuIndex, index)}
              >
                <span className="menu-number">{index + 1}.</span>
                <span>{item.label}</span>
                {typeof item.destination !== 'string' && (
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
