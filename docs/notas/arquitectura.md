---
title: Arquitectura
tags:
  - arquitectura
resumen: Proyectos de la solución, capas y flujo de una venta.
---

# Arquitectura

| Pieza | Papel |
|---|---|
| `database/` | Scripts de base, tablas, procedimientos y datos de prueba |
| `src/Osmioz.Entradas.Api` | Reglas, acceso a datos, JWT y roles |
| `src/Osmioz.Entradas.Web` | Razor Pages; solo habla con la API, nunca con la BD |
| `tests/Osmioz.Entradas.Tests` | Pruebas de integración contra SQL Server |

En la API: `Controllers` (HTTP) → `Services` (reglas) → `Data` (EF Core y Dapper). `Dtos` es el contrato
público y `Entities` no sale de la API. `Errors` traduce los fallos a `ProblemDetails`.

```mermaid
sequenceDiagram
    Web->>API: POST /api/ventas (eventoId, cantidad) + JWT
    API->>SQL: usp_Venta_Registrar (vendedor del token)
    SQL->>SQL: bloquea el evento, valida cupo, calcula total, inserta
    SQL-->>API: código de resultado
    API-->>Web: 201, 404 o 409
```

Las reglas que hay detrás están en [[decisiones]].
