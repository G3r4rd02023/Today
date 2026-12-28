import { createContext } from 'react'
import type { SesionUsuario } from '../lib/sesion'

export type AuthContextValue = {
  sesion: SesionUsuario | null
  iniciar: (sesion: SesionUsuario) => void
  cerrar: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)
