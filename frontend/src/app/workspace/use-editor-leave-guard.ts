import { useCallback, useContext, useLayoutEffect, type RefObject } from 'react'
import { WorkspaceLeaveGuard } from './workspace-leave-guard'

export function useEditorLeaveGuard(dirty: boolean, saving: RefObject<boolean>, message: string) {
  const register = useContext(WorkspaceLeaveGuard)
  const canLeave = useCallback(() => !saving.current && (!dirty || window.confirm(message)), [dirty, saving, message])

  useLayoutEffect(() => register?.(canLeave), [register, canLeave])
  return canLeave
}
