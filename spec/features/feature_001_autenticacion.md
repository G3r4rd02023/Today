# Feature: Registro, inicio de sesión y recuperación de contraseña

## 1. Objetivo
Permitir que un emprendedor cree una cuenta con correo y contraseña, inicie sesión, recupere su contraseña por correo y mantenga la sesión activa durante la jornada.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Domain`: entidad `Usuario` (`id`, `nombre`, `email`, `password_hash`, `fecha_creacion`).
  - `Today.Application`: casos de uso `RegistrarUsuario`, `IniciarSesion`, `SolicitarRecuperacion`, `RestablecerContrasena`; interfaces `IUsuarioRepository`, `IHasher`, `IEmailSender`.
  - `Today.Infrastructure`: EF Core `UsuarioConfiguration`, repositorio, implementación de hash, implementación de `IEmailSender`.
  - `Today.API`: endpoints `POST /api/auth/registro`, `POST /api/auth/login`, `POST /api/auth/recuperar`, `POST /api/auth/restablecer`; configuración de autenticación y DI.
  - Frontend: pantallas de Inicio de sesión / Registro y Recuperar contraseña.
- **Decisiones de diseño:**
  - Contraseñas con hash BCrypt (paquete `BCrypt.Net-Next`); nunca en texto plano ni en logs.
  - Correo de recuperación enviado con MailKit por SMTP. Host, puerto, usuario, contraseña y remitente se leen de configuración (`Smtp` en `appsettings`; secretos fuera del repositorio, p. ej. user secrets o variables de entorno).
  - Sin acceso con Google en el MVP. La auth se diseña para que un proveedor OAuth pueda añadirse después como otro método de inicio de sesión.
  - Email normalizado (minúsculas, sin espacios) y único.
  - Token de recuperación de un solo uso con caducidad corta (propuesta: 60 minutos); se guarda sólo su hash.
  - Respuesta de recuperación genérica para no revelar si un correo existe.
  - Sesión persistente: JWT Bearer emitido por la API con caducidad de 7 días. Sin refresh token en el MVP; al caducar, el usuario vuelve a iniciar sesión.
- **Nombres:** entidades en singular (`Usuario`); endpoints en español en minúsculas; DTOs con sufijo `Request`/`Response`.
- **Lógica de negocio:**
  - La contraseña tiene mínimo 8 caracteres.
  - No se puede registrar un correo ya existente (mensaje genérico en español).
  - Credenciales inválidas devuelven siempre el mismo mensaje.

## 3. Plan de implementación
1. Decisiones de autenticación resueltas y registradas en `stack.md`.
2. Crear entidad `Usuario` y enum/valores necesarios en Domain, con validaciones de email y contraseña.
3. Definir interfaces y casos de uso en Application.
4. Configurar EF Core y primera migración para la tabla de usuarios en Infrastructure.
5. Implementar hash, `IEmailSender` y el token de recuperación.
6. Exponer endpoints en Today.API y configurar JWT Bearer.
7. Construir pantallas de registro, login y recuperación en el frontend, con persistencia de sesión.
8. Escribir pruebas de casos de uso y de endpoints principales.

## 4. Criterios de aceptación
- [ ] Un usuario puede registrarse con nombre, correo y contraseña válidos y recibe sesión iniciada.
- [ ] Un correo ya registrado no crea una cuenta nueva y muestra un mensaje claro en español.
- [ ] La contraseña se almacena como hash; ningún endpoint ni log devuelve la contraseña.
- [ ] El login con credenciales correctas devuelve sesión; con incorrectas devuelve error genérico.
- [ ] Al solicitar recuperación, el sistema responde igual exista o no el correo, y envía un enlace de un solo uso que caduca.
- [ ] Restablecer la contraseña con un enlace válido la cambia; el enlace usado o caducado es rechazado.
- [ ] La sesión persiste al recargar la app y en el móvil hasta que caduca o el usuario cierra sesión.
- [ ] Las rutas protegidas responden 401 sin sesión válida.
- [ ] Tests de casos de uso de registro, login y recuperación pasan.

## 5. Fuera de alcance
- Acceso con Google (decidido: queda para una iteración posterior).
- Verificación de correo al registrarse.
- Autenticación de dos factores.
- Gestión de múltiples usuarios por tienda.
