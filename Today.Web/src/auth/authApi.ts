import { apiFetch } from '../lib/api'
import type { SesionUsuario } from '../lib/sesion'

export type DatosRegistro = {
  nombre: string
  email: string
  contrasena: string
}

export function registrar(datos: DatosRegistro): Promise<SesionUsuario> {
  return apiFetch<SesionUsuario>('/auth/registro', {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function iniciarSesion(email: string, contrasena: string): Promise<SesionUsuario> {
  return apiFetch<SesionUsuario>('/auth/login', {
    method: 'POST',
    body: JSON.stringify({ email, contrasena }),
  })
}

export function solicitarRecuperacion(email: string): Promise<void> {
  return apiFetch<void>('/auth/recuperar', {
    method: 'POST',
    body: JSON.stringify({ email }),
  })
}

export function restablecerContrasena(token: string, nuevaContrasena: string): Promise<void> {
  return apiFetch<void>('/auth/restablecer', {
    method: 'POST',
    body: JSON.stringify({ token, nuevaContrasena }),
  })
}
