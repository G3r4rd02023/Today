import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import * as authApi from '../auth/authApi'
import { useAuth } from '../auth/useAuth'
import { AuthLayout } from '../components/AuthLayout'
import { Alerta, BotonPrimario, Campo } from '../components/formulario'
import { mensajeDeError } from '../lib/api'

const LONGITUD_MINIMA_NOMBRE = 2
const LONGITUD_MAXIMA_NOMBRE = 80
const LONGITUD_MINIMA_CONTRASENA = 8
const FORMATO_EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/

type Errores = Partial<Record<'nombre' | 'email' | 'contrasena' | 'confirmar', string>>

function validar(nombre: string, email: string, contrasena: string, confirmar: string): Errores {
  const errores: Errores = {}
  const nombreLimpio = nombre.trim()

  if (nombreLimpio.length < LONGITUD_MINIMA_NOMBRE || nombreLimpio.length > LONGITUD_MAXIMA_NOMBRE) {
    errores.nombre = `Escribe entre ${LONGITUD_MINIMA_NOMBRE} y ${LONGITUD_MAXIMA_NOMBRE} caracteres.`
  }

  if (!FORMATO_EMAIL.test(email.trim())) {
    errores.email = 'Escribe un correo electrónico válido.'
  }

  if (contrasena.length < LONGITUD_MINIMA_CONTRASENA) {
    errores.contrasena = `La contraseña debe tener al menos ${LONGITUD_MINIMA_CONTRASENA} caracteres.`
  }

  if (confirmar !== contrasena) {
    errores.confirmar = 'Las contraseñas no coinciden.'
  }

  return errores
}

export function RegistroPage() {
  const { iniciar } = useAuth()
  const navigate = useNavigate()

  const [nombre, setNombre] = useState('')
  const [email, setEmail] = useState('')
  const [contrasena, setContrasena] = useState('')
  const [confirmar, setConfirmar] = useState('')
  const [errores, setErrores] = useState<Errores>({})
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    setError(null)

    const erroresValidacion = validar(nombre, email, contrasena, confirmar)
    setErrores(erroresValidacion)

    if (Object.keys(erroresValidacion).length > 0) {
      return
    }

    setCargando(true)

    try {
      const sesion = await authApi.registrar({
        nombre: nombre.trim(),
        email: email.trim(),
        contrasena,
      })
      iniciar(sesion)
      navigate('/onboarding', { replace: true })
    } catch (err) {
      setError(mensajeDeError(err))
      setCargando(false)
    }
  }

  return (
    <AuthLayout
      titulo="Crear cuenta"
      descripcion="Empieza a registrar pedidos en menos de un minuto."
      pie={
        <>
          ¿Ya tienes cuenta?{' '}
          <Link to="/login" className="font-medium text-emerald-700 hover:underline">
            Inicia sesión
          </Link>
        </>
      }
    >
      <form className="space-y-4" onSubmit={enviar} noValidate>
        {error && <Alerta tipo="error">{error}</Alerta>}

        <Campo
          etiqueta="Tu nombre"
          autoComplete="name"
          value={nombre}
          onChange={(e) => setNombre(e.target.value)}
          error={errores.nombre}
        />

        <Campo
          etiqueta="Correo electrónico"
          type="email"
          autoComplete="email"
          inputMode="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          error={errores.email}
        />

        <Campo
          etiqueta="Contraseña"
          type="password"
          autoComplete="new-password"
          value={contrasena}
          onChange={(e) => setContrasena(e.target.value)}
          error={errores.contrasena}
        />

        <Campo
          etiqueta="Repite la contraseña"
          type="password"
          autoComplete="new-password"
          value={confirmar}
          onChange={(e) => setConfirmar(e.target.value)}
          error={errores.confirmar}
        />

        <BotonPrimario cargando={cargando}>Crear cuenta</BotonPrimario>
      </form>
    </AuthLayout>
  )
}
