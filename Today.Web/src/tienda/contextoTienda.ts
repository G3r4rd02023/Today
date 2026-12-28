import { createContext } from 'react'
import type { Tienda } from './tiendasApi'

export type TiendaContextValue = {
  tienda: Tienda | null
  cargando: boolean
  error: string | null
  recargar: () => void
  establecerTienda: (tienda: Tienda) => void
}

export const TiendaContext = createContext<TiendaContextValue | null>(null)
