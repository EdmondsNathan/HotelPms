import { createContext } from 'react'

export const WorkspaceLeaveGuard = createContext<((canLeave: () => boolean) => () => void) | null>(null)
