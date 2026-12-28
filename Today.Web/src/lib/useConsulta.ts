import { useEffect, useState } from 'react'
import { mensajeDeError } from './api'

type Resultado<T> = {
  clave: string
  datos: T | null
  error: string | null
}

// Carga un dato al cambiar la clave; `recargar` vuelve a pedirlo sin borrar lo que ya se muestra.
export function useConsulta<T>(clave: string, consulta: () => Promise<T>) {
  const [version, setVersion] = useState(0)
  const [resultado, setResultado] = useState<Resultado<T> | null>(null)
  const claveCompleta = `${clave}#${version}`

  useEffect(() => {
    let vigente = true

    consulta()
      .then((datos) => {
        if (vigente) {
          setResultado({ clave: claveCompleta, datos, error: null })
        }
      })
      .catch((err: unknown) => {
        if (vigente) {
          setResultado({ clave: claveCompleta, datos: null, error: mensajeDeError(err) })
        }
      })

    return () => {
      vigente = false
    }
  }, [claveCompleta, consulta])

  const mismaClave = resultado?.clave.startsWith(`${clave}#`) ?? false

  return {
    datos: mismaClave ? (resultado?.datos ?? null) : null,
    error: mismaClave ? (resultado?.error ?? null) : null,
    cargando: resultado?.clave !== claveCompleta,
    recargar: () => setVersion((valor) => valor + 1),
  }
}
