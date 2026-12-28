---
title: Decisiones
tags:
  - decisiones
resumen: Interpretación de los puntos abiertos del enunciado.
---

# Decisiones

- **Concurrencia:** la venta bloquea la fila del evento (`UPDLOCK`), así las ventas de un mismo evento van en fila
  y las de eventos distintos no se estorban.
- **Disponibles:** capacidad menos entradas de ventas confirmadas. Anular libera cupo sin tocar el evento.
- **Precio:** cada venta guarda el precio unitario del momento; cambiarlo después no altera ventas pasadas.
- **Admin no vende y Vendedor no anula:** es lo que dice el enunciado al repartir los roles.
- **Venta ajena:** un vendedor que la pide recibe 404, para no revelar que existe.
- **Eventos inactivos o pasados:** se listan con su estado, pero no se pueden vender.
- **Capacidad:** no puede bajar de lo ya vendido; editar el evento usa el mismo bloqueo que la venta.
- **Anulación en eventos pasados:** permitida, porque el enunciado no la limita.
