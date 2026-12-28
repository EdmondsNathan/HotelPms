import { expect, it } from 'vitest'
import { normalizeNavigationKey } from '../src/normalize-navigation-key'

it.each([
  ['h', 'ArrowLeft'],
  ['j', 'ArrowDown'],
  ['k', 'ArrowUp'],
  ['l', 'ArrowRight'],
])('maps %s to %s', (key, expected) => {
  expect(normalizeNavigationKey(key)).toBe(expected)
})

it.each(['ArrowLeft', 'ArrowDown', 'ArrowUp', 'ArrowRight', 'Escape', 'x'])(
  'preserves %s',
  (key) => {
    expect(normalizeNavigationKey(key)).toBe(key)
  },
)
