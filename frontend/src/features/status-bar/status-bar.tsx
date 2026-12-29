import './status-bar.css'
import { useShortcutHints, type ShortcutHint } from './shortcut-context'

export default function StatusBar({ globalHint }: { globalHint?: ShortcutHint | undefined } = {}) {
  const localHints = useShortcutHints()
  const hints = globalHint && !localHints.some(hint => hint.keys === globalHint.keys)
    ? [...localHints, globalHint]
    : localHints

  return (
    <footer className="status-bar" aria-label="Keyboard shortcuts">
      <ul className="status-bar-hints">
        {hints.map((hint, index) => (
          <li className="status-bar-hint" key={`${hint.keys}-${hint.label}-${index}`}>
            <kbd>{hint.keys}</kbd>
            <span>{hint.label}</span>
          </li>
        ))}
      </ul>
    </footer>
  )
}
