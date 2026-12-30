export function findGridNeighbor<Item>({
  items, active, horizontal, direction, getBounds,
}: {
  items: readonly Item[]
  active: Item
  horizontal: boolean
  direction: number
  getBounds: (item: Item) => DOMRect | undefined
}): Item | undefined {
  const cells = items.flatMap(item => {
    const rect = getBounds(item)
    return rect ? [{ item, top: rect.top, center: rect.left + rect.width / 2 }] : []
  })
  const current = cells.find(cell => cell.item === active)
  if (!current) return

  if (horizontal) {
    return cells
      .filter(cell => cell.top === current.top && (cell.center - current.center) * direction > 0)
      .sort((a, b) => (a.center - b.center) * direction)[0]?.item
  }

  return cells
    .filter(cell => (cell.top - current.top) * direction > 0)
    .sort((a, b) => (a.top - b.top) * direction
      || Math.abs(a.center - current.center) - Math.abs(b.center - current.center))[0]?.item
}
