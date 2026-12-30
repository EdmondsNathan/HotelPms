import './status-bar.css'
import { useShortcutHints } from './shortcut-context'

export default function StatusBar() {
  const hints = useShortcutHints()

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
