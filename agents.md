# Agents

Este archivo actúa como **system prompt persistente** del proyecto **Today** (gestión de pedidos, cobros y entregas para pequeños negocios).

## Instrucción principal
Antes de programar, SIEMPRE consulta la carpeta `/spec` en este orden:
1. `/spec/README.md`
2. `/spec/mission.md`
3. `/spec/roadmap.md`
4. `/spec/stack.md`
5. La feature específica en `/spec/features/`

## Arquitectura del código
- `Today.Domain`: entidades, enums (`EstadoPedido`, `OrigenPedido`) y reglas de negocio puras. Sin dependencias externas.
- `Today.Application`: casos de uso, DTOs, validaciones e interfaces (repositorios, servicios de correo, parser de Excel).
- `Today.Infrastructure`: EF Core + SQL Server, implementaciones de interfaces, servicios externos.
- `Today.API`: endpoints REST, autenticación, configuración y DI. Punto de entrada.
- Frontend (React + Vite + Tailwind): carpeta por definir en `feature_001`. Mobile-first.
- Las dependencias van hacia adentro: `API → Application → Domain`; `Infrastructure → Application → Domain`.

## Reglas de trabajo
- No escribir código sin haber leído la SPEC correspondiente.
- Seguir el "Plan de implementación" de la feature; no improvisar.
- Verificar el resultado contra los "Criterios de aceptación" antes de entregar.
- Mantener `/spec` sincronizado: al completar una feature, marcar sus criterios y actualizar `roadmap.md`.
- Si una decisión técnica no está en la SPEC, proponerla y documentarla antes de implementar.
- Los montos se guardan como decimal; nunca como float. Las fechas de entrega son `date` (sin hora).
- No añadir funcionalidades de Fase 2 (catálogo, inventario, facturación, reportes) dentro del MVP.
- Toda la interfaz de usuario y los mensajes para el usuario van en español.
