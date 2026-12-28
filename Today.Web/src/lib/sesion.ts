export type SesionUsuario = {
  token: string
  expiraEn: string
  usuarioId: string
  nombre: string
  email: string
}

const CLAVE_STORAGE = 'today.sesion'

export function leerSesion(): SesionUsuario | null {
  const guardada = localStorage.getItem(CLAVE_STORAGE)

  if (!guardada) {
    return null
  }

  try {
    const sesion = JSON.parse(guardada) as SesionUsuario

    if (new Date(sesion.expiraEn).getTime() <= Date.now()) {
      borrarSesion()
      return null
    }

    return sesion
  } catch {
    borrarSesion()
    return null
  }
}

export function guardarSesion(sesion: SesionUsuario): void {
  localStorage.setItem(CLAVE_STORAGE, JSON.stringify(sesion))
}

export function borrarSesion(): void {
  localStorage.removeItem(CLAVE_STORAGE)
}
