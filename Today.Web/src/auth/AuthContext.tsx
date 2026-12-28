import { useCallback, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { AuthContext } from './contextoAuth'
import { borrarSesion, guardarSesion, leerSesion } from '../lib/sesion'
import type { SesionUsuario } from '../lib/sesion'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [sesion, setSesion] = useState<SesionUsuario | null>(() => leerSesion())

  const iniciar = useCallback((nueva: SesionUsuario) => {
    guardarSesion(nueva)
    setSesion(nueva)
  }, [])

  const cerrar = useCallback(() => {
    borrarSesion()
    setSesion(null)
  }, [])

  const valor = useMemo(() => ({ sesion, iniciar, cerrar }), [sesion, iniciar, cerrar])

  return <AuthContext.Provider value={valor}>{children}</AuthContext.Provider>
}
