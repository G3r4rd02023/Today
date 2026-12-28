# Feature: Importación de pedidos desde Excel / CSV

## 1. Objetivo
Permitir cargar muchos pedidos de una vez desde un archivo `.xlsx` o `.csv`, con plantilla descargable y vista previa que separa filas válidas de filas con errores antes de confirmar.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Application`: casos de uso `DescargarPlantillaImportacion`, `ValidarImportacion` (sin guardar) y `ConfirmarImportacion`; interfaz `ILectorPedidosArchivo`.
  - `Today.Infrastructure`: implementación de `ILectorPedidosArchivo` (librería por decidir), y guardado masivo en una transacción.
  - `Today.API`: `GET /api/importacion/plantilla` (CSV o XLSX), `POST /api/importacion/validar` (multipart), `POST /api/importacion/confirmar` (recibe el id o las filas validadas).
  - Frontend: pestaña "Importar Excel" dentro de "Nuevo Pedido", con subida, vista previa y acciones de corrección.
- **Columnas exactas de la plantilla:** `estado`, `cliente`, `monto`, `teléfono`, `fecha_entrega`.
- **Decisiones de diseño:**
  - Límite de archivo (propuesta: 5 MB y 2.000 filas) para proteger el servidor.
  - Los pedidos importados llevan `origen = Excel`.
  - Fechas aceptadas en formato `dd/mm/aaaa` o `aaaa-mm-dd`; `estado` vacío se toma como `Pendiente`.
  - La validación no escribe en la base; la confirmación es una sola transacción (todo o nada, o sólo las filas válidas seleccionadas — decidir en esta feature).
- **Lógica de negocio:**
  - Mismas reglas de validación que el pedido manual (feature_003).
  - Fila con error: se indica número de fila, columna y motivo en español (ej. "Teléfono incompleto", "Fecha inválida").
  - El usuario puede excluir filas con error o corregirlas en la vista previa.

## 3. Plan de implementación
1. Resolver la decisión de librería y registrarla en `stack.md`.
2. Implementar generación de la plantilla con las columnas exactas.
3. Implementar lectura y validación fila a fila en Infrastructure, devolviendo válidas y errores.
4. Implementar la confirmación masiva transaccional.
5. Exponer los tres endpoints en Today.API con límites de tamaño.
6. Construir la pestaña de importación: descargar plantilla, subir archivo, vista previa con filas válidas y errores, excluir o corregir, confirmar.
7. Pruebas con archivos válidos, con errores mixtos y con formato incorrecto.

## 4. Criterios de aceptación
- [ ] El botón "Descargar plantilla" entrega un archivo con exactamente las columnas `estado`, `cliente`, `monto`, `teléfono`, `fecha_entrega`.
- [ ] Un archivo `.xlsx` y uno `.csv` válidos se previsualizan correctamente.
- [ ] La vista previa muestra cuántas filas son válidas y cuántas tienen errores, con el motivo de cada una.
- [ ] Un teléfono incompleto o una fecha inválida se marcan como error y no se importan sin confirmación explícita.
- [ ] El usuario puede excluir una fila con error antes de confirmar.
- [ ] Al confirmar, los pedidos válidos se crean con `origen = Excel` y aparecen en la lista.
- [ ] Un archivo que no es `.xlsx` ni `.csv`, o que supera el límite, se rechaza con mensaje claro.
- [ ] Un archivo sin las columnas exactas se rechaza indicando las que faltan.
- [ ] La validación no crea registros; sólo la confirmación los guarda.
- [ ] Tests con archivos de ejemplo válidos, con errores y con formato incorrecto pasan.

## 5. Fuera de alcance
- Importación desde Google Sheets o servicios en línea.
- Mapeo libre de columnas (las columnas son fijas en el MVP).
- Importación de productos o inventario.
- Actualización de pedidos existentes desde Excel (sólo alta).
