import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@fontsource/ibm-plex-mono/400.css'
import '@fontsource/ibm-plex-mono/600.css'
import '@fontsource/ibm-plex-mono/700.css'
import './index.css'
import App from './app.tsx'
import { ShortcutProvider } from './features/status-bar/shortcut-provider'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ShortcutProvider>
      <App />
    </ShortcutProvider>
  </StrictMode>,
)
