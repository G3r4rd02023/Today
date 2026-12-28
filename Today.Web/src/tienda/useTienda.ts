import { useContext } from 'react'
import { TiendaContext } from './contextoTienda'
import type { TiendaContextValue } from './contextoTienda'

export function useTienda(): TiendaContextValue {
  const contexto = useContext(TiendaContext)

  if (!contexto) {
    throw new Error('useTienda debe usarse dentro de TiendaProvider.')
  }

  return contexto
}
