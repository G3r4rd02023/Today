import { useCallback, useEffect, useMemo, useState } from 'react'
import { Outlet } from 'react-router-dom'
import { ApiError, mensajeDeError } from '../lib/api'
import { TiendaContext } from './contextoTienda'
import { obtenerMiTienda } from './tiendasApi'
import type { Tienda } from './tiendasApi'

export function TiendaProvider() {
  const [tienda, setTienda] = useState<Tienda | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [intento, setIntento] = useState(0)

  useEffect(() => {
    let vigente = true

    obtenerMiTienda()
      .then((encontrada) => {
        if (vigente) {
          setTienda(encontrada)
        }
      })
      .catch((err: unknown) => {
        if (!vigente) return

        // 404 significa que el usuario aún no tiene tienda: es un estado válido, no un error.
        if (err instanceof ApiError && err.status === 404) {
          setTienda(null)
          return
        }

        // 401 ya borra la sesión y redirige a /login desde apiFetch.
        if (err instanceof ApiError && err.status === 401) {
          return
        }

        setError(mensajeDeError(err))
      })
      .finally(() => {
        if (vigente) {
          setCargando(false)
        }
      })

    return () => {
      vigente = false
    }
  }, [intento])

  const recargar = useCallback(() => {
    setCargando(true)
    setError(null)
    setIntento((valor) => valor + 1)
  }, [])

  const establecerTienda = useCallback((nueva: Tienda) => {
    setTienda(nueva)
    setError(null)
  }, [])

  const valor = useMemo(
    () => ({ tienda, cargando, error, recargar, establecerTienda }),
    [tienda, cargando, error, recargar, establecerTienda],
  )

  return (
    <TiendaContext.Provider value={valor}>
      <Outlet />
    </TiendaContext.Provider>
  )
}
