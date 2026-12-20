import './main-menu.css'
import { useState } from "react";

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

type Screen = 
  | 'reservations/checkins' | 'reservations/checkouts' | 'reservations/inhouse' | 'reservations/search'
  | 'rooms/all' | 'rooms/dirty' | 'rooms/clean' | 'rooms/out-of-order'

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

export default function MainMenu({ propertyName }: { propertyName: string }) {
  const [openMenus, setOpenMenus] = useState<OpenMenu[]>([{ menu: mainMenu, selection: 0 }])

  function selectItem(menuIndex: number, itemIndex: number) {
    const openMenu = openMenus[menuIndex]
    const item = openMenu?.menu.items[itemIndex]

    if (!openMenu || !item) return

    const next = [
      ...openMenus.slice(0, menuIndex),
      { ...openMenu, selection: itemIndex },
    ]

    if (typeof item.destination === 'string') {
      setOpenMenus(next)
      openScreen(item.destination)
    } else {
      openSubmenu(next, item.destination)
    }
  }

  function openSubmenu(menus: OpenMenu[], submenu: Menu) {
    setOpenMenus([...menus, { menu: submenu, selection: 0 }])
  }

  function openScreen(_screen: Screen) {
    // TODO: Open the selected screen.
  }

  return (
    <main className="menu-workspace">
      <header className="menu-header">
        <h1>{propertyName}</h1>
      </header>
      <div className="menu-container">
        {openMenus.map((openMenu, menuIndex) => renderMenu(openMenu, menuIndex))}
      </div>
    </main>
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
