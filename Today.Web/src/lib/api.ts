import { borrarSesion, leerSesion } from './sesion'

export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

export function mensajeDeError(error: unknown): string {
  if (error instanceof ApiError) {
    return error.message
  }

  return 'No se pudo conectar con el servidor. Inténtalo de nuevo.'
}

export async function apiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  const sesion = leerSesion()
  const headers = new Headers(init.headers)

  if (!(init.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json')
  }

  if (sesion) {
    headers.set('Authorization', `Bearer ${sesion.token}`)
  }

  const response = await fetch(`/api${path}`, { ...init, headers })

  if (!response.ok) {
    if (response.status === 401 && sesion) {
      borrarSesion()
      window.location.assign('/login')
    }

    throw new ApiError(response.status, await leerMensajeDeRespuesta(response))
  }

  const texto = await response.text()

  if (!texto) {
    return undefined as T
  }

  return JSON.parse(texto) as T
}

export async function apiDownload(path: string): Promise<Blob> {
  const sesion = leerSesion()
  const headers = new Headers()

  if (sesion) {
    headers.set('Authorization', `Bearer ${sesion.token}`)
  }

  const response = await fetch(`/api${path}`, { headers })

  if (!response.ok) {
    if (response.status === 401 && sesion) {
      borrarSesion()
      window.location.assign('/login')
    }

    throw new ApiError(response.status, await leerMensajeDeRespuesta(response))
  }

  return response.blob()
}

async function leerMensajeDeRespuesta(response: Response): Promise<string> {
  try {
    const cuerpo = (await response.json()) as { detail?: string; title?: string }
    return cuerpo.detail ?? cuerpo.title ?? response.statusText
  } catch {
    return response.statusText || 'Error inesperado.'
  }
}
