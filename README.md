# Guía de Especificaciones (SPEC)

Este directorio es el **cerebro y la memoria** del proyecto Today.

## Orden de lectura para el agente
1. `mission.md` — qué se construye y para quién.
2. `roadmap.md` — orden de implementación y estado.
3. `stack.md` — entorno técnico, comandos y decisiones pendientes.
4. `features/feature_00X_*.md` — especificación de la tarea actual.

## Features
| ID | Feature | Sprint |
|---|---|---|
| feature_001 | Registro, inicio de sesión y recuperación de contraseña | Sprint 1 |
| feature_002 | Crear y configurar la tienda (onboarding) | Sprint 1 |
| feature_003 | Pedidos: CRUD manual, listado, filtros y cambio de estado | Sprint 2 |
| feature_004 | Panel "Hoy": entregas del día | Sprint 3 |
| feature_005 | Cobros pendientes y recordatorio por WhatsApp | Sprint 3 |
| feature_006 | Importación de pedidos desde Excel / CSV | Sprint 4 |

## Reglas
- Antes de escribir código, el agente DEBE leer estos archivos.
- No inventar planes: usar el "Plan de implementación" de la feature.
- Autoverificar contra los "Criterios de aceptación" antes de entregar.
- Si hay ambigüedad, actualizar la SPEC antes de programar.
- Las decisiones pendientes están listadas en `stack.md`; resolverlas en la feature que las necesite y registrar la decisión.
