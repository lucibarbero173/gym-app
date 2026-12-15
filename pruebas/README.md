# Pruebas automáticas

Prueban la API completa (login, permisos, reglas y base de datos) como la usaría la app. No prueban las pantallas.

```
node pruebas/correr.mjs             # resumen y fallas
node pruebas/correr.mjs --detalle   # muestra cada control
```

Hace falta Node, el SDK de .NET, PostgreSQL prendido y `ConnectionStrings:Default` en user-secrets (o la variable `GYMAPP_PRUEBAS_CONEXION`). El usuario de PostgreSQL tiene que poder crear bases.

## Qué hace

1. Compila en una carpeta temporal y levanta otra copia de la API en un puerto libre: se puede correr con la de desarrollo abierta.
2. **Borra y vuelve a crear la base `gymapp_pruebas`.** El nombre está fijo en el código: la base de desarrollo no se toca.
3. Corre los archivos en orden, uno por fase. Cada uno parte de lo que dejaron los anteriores, por eso no se corren sueltos.
   Desde `09-actividades.mjs` la API se reinicia con la misma base en la versión con actividades.
4. Apaga la API. Si algo falló, termina con error y deja el log en la carpeta temporal.

Las contraseñas se inventan en cada corrida y no se manda ningún email.

Algunas situaciones dependen del paso del tiempo (una salida que nadie marcó, dos sesiones en días distintos). Para esas se cambia la fecha directo en la base de pruebas con `psql`; si no está instalado, esos controles figuran como OMITIDA.

## Sumar una prueba

```js
r = await req(admin, 'POST', '/planes', { nombre: '' })
ok('plan sin nombre → 400', r.s === 400, msg(r))
```

Las ayudas (`req`, `login`, `ok`, `dia`…) están en `comun.mjs`. Un archivo nuevo se llama `NN-nombre.mjs` y termina con `fin()`.
