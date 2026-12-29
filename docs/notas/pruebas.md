---
title: Pruebas
tags:
  - pruebas
resumen: Alcance de las pruebas y cómo ejecutarlas.
---

# Pruebas

`dotnet test` levanta la API en memoria contra una base real, `OsmiozEntradas_Test`, que se borra y se crea con los
scripts de `database/` en cada ejecución. Se usa SQL Server y no un proveedor en memoria porque lo que hay que probar
son los bloqueos y el procedimiento.

Otra instancia: variable `OSMIOZ_TEST_CONNECTION`. El nombre de la base se fija siempre a `OsmiozEntradas_Test`.

En GitHub las ejecuta `.github/workflows/pruebas.yml` sobre Linux, con SQL Server 2022 en Docker.
