# Feature: Registro, inicio de sesión y recuperación de contraseña

## 1. Objetivo
Permitir que un emprendedor cree una cuenta con correo y contraseña, inicie sesión, recupere su contraseña por correo y mantenga la sesión activa durante la jornada.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Domain`: entidad `Usuario` (`id`, `nombre`, `email`, `password_hash`, `fecha_creacion`).
  - `Today.Domain`: entidad `TokenRecuperacion` (`UsuarioId`, `TokenHash`, `Expira`, `UsadoEn`; vigencia de 60 minutos).
  - `Today.Application`: casos de uso `RegistrarUsuarioCasoDeUso`, `IniciarSesionCasoDeUso`, `SolicitarRecuperacionCasoDeUso`, `RestablecerContrasenaCasoDeUso`; interfaces en `Abstracciones/`: `IUsuarioRepository`, `ITokenRecuperacionRepository`, `IHasher`, `IEmailSender`, `IGeneradorTokenAcceso`, `IGeneradorTokenRecuperacion`, `IReloj`, `IUnitOfWork`; excepciones `ConflictoException`, `CredencialesInvalidasException`, `TokenInvalidoException`.
  - `Today.Infrastructure`: EF Core `UsuarioConfiguration`, repositorio, implementación de hash, implementación de `IEmailSender`.
  - `Today.API`: endpoints `POST /api/auth/registro`, `POST /api/auth/login`, `POST /api/auth/recuperar`, `POST /api/auth/restablecer`; configuración de autenticación y DI.
  - Frontend: pantallas de Inicio de sesión / Registro y Recuperar contraseña.
- **Decisiones de diseño:**
  - Contraseñas con hash BCrypt (paquete `BCrypt.Net-Next`); nunca en texto plano ni en logs.
  - Correo de recuperación enviado con MailKit por SMTP. Host, puerto, usuario, contraseña y remitente se leen de configuración (`Smtp` en `appsettings`; secretos fuera del repositorio, p. ej. user secrets o variables de entorno). En desarrollo, `Smtp:Host` apunta a Mailpit (`localhost:1025`).
  - El enlace de recuperación se construye con `Recuperacion:UrlRestablecer` (`http://localhost:5173/restablecer?token=...`). La ruta `/restablecer` del frontend aún no existe.
  - El token de recuperación son 32 bytes aleatorios en base64url; en base de datos sólo se guarda su SHA-256 en hexadecimal (64 caracteres).
  - Contraseñas con BCrypt `EnhancedHashPassword` (hace un pre-hash SHA-384, así no se trunca a 72 bytes).
  - JWT: emisor `today-api`, audiencia `today-web`, HS256, 7 días. Configuración en `Jwt` (`Clave` en user secrets en desarrollo; mínimo 32 caracteres, validado al arrancar). Los claims son `sub`, `email`, `name` y `jti`; `MapInboundClaims` está desactivado para que se lean con esos nombres.
  - Errores: `DominioException` y `TokenInvalidoException` → 400; `CredencialesInvalidasException` → 401; `ConflictoException` → 409. Respuesta `ProblemDetails`.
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
- [x] Un usuario puede registrarse con nombre, correo y contraseña válidos y recibe sesión iniciada.
- [x] Un correo ya registrado no crea una cuenta nueva y muestra un mensaje claro en español.
- [x] La contraseña se almacena como hash; ningún endpoint ni log devuelve la contraseña.
- [x] El login con credenciales correctas devuelve sesión; con incorrectas devuelve error genérico.
- [ ] Al solicitar recuperación, el sistema responde igual exista o no el correo, y envía un enlace de un solo uso que caduca. *(Parcial: ver sección 6.)*
- [x] Restablecer la contraseña con un enlace válido la cambia; el enlace usado o caducado es rechazado.
- [ ] La sesión persiste al recargar la app y en el móvil hasta que caduca o el usuario cierra sesión. *(Parcial: ver sección 6.)*
- [x] Las rutas protegidas responden 401 sin sesión válida.
- [x] Tests de casos de uso de registro, login y recuperación pasan.

## 6. Verificación (última revisión)

Resultado: **7 de 9 criterios cumplidos**. Dos quedan parciales.

| # | Criterio | Estado | Evidencia |
|---|---|---|---|
| 1 | Registro con datos válidos → sesión | Cumplido | `Registra_al_usuario_y_devuelve_una_sesion`; API `Registro_devuelve_201_con_la_sesion_iniciada` |
| 2 | Correo repetido → sin cuenta nueva, mensaje en español | Cumplido | `Rechaza_un_correo_ya_registrado`; API `Registro_con_un_correo_ya_usado_devuelve_409` (mensaje: "Ya existe una cuenta con ese correo electrónico.") |
| 3 | Contraseña hasheada; sin devolverla en endpoints ni logs | Cumplido | `Guarda_la_contrasena_hasheada_y_nunca_en_texto_plano`; el login con BCrypt real pasa en la API. Ningún endpoint devuelve la contraseña. No hay código que escriba credenciales en logs. |
| 4 | Login correcto → sesión; incorrecto → error genérico | Cumplido | API `Login_con_credenciales_correctas…`, `Login_con_contrasena_incorrecta…`, `Login_con_un_correo_inexistente…` (mismo 401) |
| 5 | Recuperación igual exista o no el correo; enlace de un solo uso que caduca | **Parcial** | Respuesta 202 en ambos casos (API). Uso único y caducidad (60 min) probados en unidad y API. **Pendiente:** si el envío SMTP falla para un correo existente, el caso de uso lanza excepción y la API responde 500, lo que revela que la cuenta existe. Esa ruta no tiene prueba. El envío SMTP real y la URL del enlace no se han probado. |
| 6 | Restablecer con enlace válido; usado o caducado, rechazado | Cumplido | `Cambia_la_contrasena…`, `Un_token_no_se_puede_usar_dos_veces`, `Rechaza_un_token_caducado…`; API `Flujo_completo_de_recuperacion…` |
| 7 | Sesión persiste al recargar y en móvil hasta caducar o cerrar sesión | **Parcial** | Implementado: `localStorage` con comprobación de caducidad, 401 cierra sesión, botón Salir. **No probado** en navegador ni en móvil: el backend necesita SQL Server, que no está disponible aquí. |
| 8 | Rutas protegidas → 401 sin sesión válida | Cumplido | API `Yo_sin_token_devuelve_401`, `Yo_con_un_token_manipulado_devuelve_401`; `RutaProtegida` en el frontend |
| 9 | Tests de casos de uso de registro, login y recuperación pasan | Cumplido | 22 pruebas de Application pasan; 13 de API también |

### Pendiente para cerrar la feature
- **Criterio 5:** capturar el fallo de envío en `SolicitarRecuperacionCasoDeUso` (registrándolo sin exponerlo) para que la respuesta no dependa de si el correo existe, y añadir una prueba.
- **Criterio 7:** probar la persistencia de sesión en el navegador con la API y SQL Server levantados.
- **Puerto del frontend:** `Recuperacion:UrlRestablecer` apunta a `localhost:5173`, pero ese puerto lo ocupa otro proyecto (`bookday`) en este equipo. El enlace del correo llevaría a la aplicación equivocada en desarrollo. Hay que fijar el puerto de Vite (p. ej. 5174) o cambiar la URL en configuración.
- **Pruebas de infraestructura:** `BcryptHasher`, `SmtpEmailSender`, `JwtGeneradorTokenAcceso` y `GeneradorTokenRecuperacion` no tienen pruebas propias.
- **Migración:** `InicialUsuarios` no se ha aplicado a una base de datos real.

## 5. Fuera de alcance
- Acceso con Google (decidido: queda para una iteración posterior).
- Verificación de correo al registrarse.
- Autenticación de dos factores.
- Gestión de múltiples usuarios por tienda.
