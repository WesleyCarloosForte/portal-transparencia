---
name: angular-design-system
description: Diseña frontend institucional Angular accesible y responsive
---

# Objetivo

Aplicá el diseño institucional y tokens de la sección 3 del Plan Maestro. Prioridad a móvil, teclado, WCAG 2.2 AA y documentos fáciles de encontrar. Construí componentes reutilizables, filtros compartibles por URL y estados vacíos/errores. Mantener Angular estable soportado, TypeScript estricto y routing lazy donde corresponda. No mezclar símbolos de campañas con la identidad municipal. No inventar logos: usar los oficiales aprobados. Medir contraste real y rendimiento en build de producción; no declarar cumplimiento sin tests. El panel debe permitir módulos y publicaciones sin editar código.

## Regla común

Leer el Plan Maestro, entregar un cambio mínimo demostrable, registrar archivos y comandos usados, ejecutar las pruebas pertinentes y reportar límites sin fingir resultados.

## Visualización de documentos (regla del dueño, 2026-12-16)

1. Todo documento publicado ofrece siempre las dos acciones: "Ver" y "Descargar". En los PDF es obligatorio.
2. Los CSV se muestran en un componente de tabla responsivo y moderno, no solo como descarga.
3. PDF y demás documentos se abren en un modal responsivo reutilizable, con componentes lectores compartidos por tipo; no crear un visor distinto por pantalla.
4. También deben poder visualizarse .pptx, .mp4, .svg y demás formatos admitidos. Si un formato no se puede previsualizar, el modal lo dice claramente y deja la descarga disponible.
5. El modal cumple WCAG AA y funciona desde 360 px: foco atrapado, cierre con Escape, retorno del foco al botón de origen, y descarga siempre visible.
6. Seguridad: el contenido de los archivos se trata como no confiable; los SVG se muestran solo como imagen (`<img>`), nunca insertados en el HTML; las celdas CSV se muestran como texto.
7. El visor no altera el archivo original.
