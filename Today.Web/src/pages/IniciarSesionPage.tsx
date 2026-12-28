import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import * as authApi from '../auth/authApi'
import { useAuth } from '../auth/useAuth'
import { AuthLayout } from '../components/AuthLayout'
import { Alerta, BotonPrimario, Campo } from '../components/formulario'
import { mensajeDeError } from '../lib/api'

export function IniciarSesionPage() {
  const { iniciar } = useAuth()
  const navigate = useNavigate()
  const ubicacion = useLocation()
  const desde = (ubicacion.state as { desde?: string } | null)?.desde ?? '/'

  const [email, setEmail] = useState('')
  const [contrasena, setContrasena] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    setError(null)
    setCargando(true)

    try {
      const sesion = await authApi.iniciarSesion(email.trim(), contrasena)
      iniciar(sesion)
      navigate(desde, { replace: true })
    } catch (err) {
      setError(mensajeDeError(err))
      setCargando(false)
    }
  }

  return (
    <AuthLayout
      titulo="Iniciar sesión"
      descripcion="Controla tus pedidos y cobros desde cualquier lugar."
      pie={
        <>
          ¿No tienes cuenta?{' '}
          <Link to="/registro" className="font-medium text-emerald-700 hover:underline">
            Regístrate
          </Link>
        </>
      }
    >
      <form className="space-y-4" onSubmit={enviar} noValidate>
        {error && <Alerta tipo="error">{error}</Alerta>}

        <Campo
          etiqueta="Correo electrónico"
          type="email"
          autoComplete="email"
          inputMode="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          required
        />

        <Campo
          etiqueta="Contraseña"
          type="password"
          autoComplete="current-password"
          value={contrasena}
          onChange={(e) => setContrasena(e.target.value)}
          required
        />

        <div className="text-right">
          <Link to="/recuperar" className="text-sm font-medium text-emerald-700 hover:underline">
            ¿Olvidaste tu contraseña?
          </Link>
        </div>

        <BotonPrimario cargando={cargando} disabled={!email || !contrasena}>
          Entrar
        </BotonPrimario>
      </form>
    </AuthLayout>
  )
}
