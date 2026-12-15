# Gym App — Sistema de gestión para gimnasio

Aplicación web para administrar un gimnasio, con tres vistas según el rol: **Administración**, **Profesor** y **Socio**.

## Stack

- **Backend:** ASP.NET Core Web API (.NET 10, C#) en `backend/GymApp.Api`
- **Base de datos:** PostgreSQL local, con Entity Framework Core + Npgsql. La connection string está en user-secrets como `ConnectionStrings:Default`. Nunca la escribas en `appsettings.json` ni en el código.
- **Frontend:** React + Vite + TypeScript en `frontend/`
- **Auth:** ASP.NET Core Identity + JWT, con los roles `Administrador`, `Profesor` y `Socio`

## Arquitectura del backend (respetar siempre)

```
backend/GymApp.Api/
├── Controllers/   Solo reciben el pedido HTTP, validan permisos con [Authorize(Roles=...)] y llaman al service. Sin lógica de negocio.
├── Data/          AppDbContext, configuraciones de entidades (IEntityTypeConfiguration) y seed de datos.
├── DTOs/          Records de entrada y salida. Nunca exponer entidades directamente en la API.
├── Models/        Entidades de EF Core.
└── Services/      Interfaz + implementación con toda la lógica de negocio. Se registran en Program.cs.
```

Convenciones:
- Los nombres del dominio van en español (Socio, Membresia, Pago, Asistencia, Rutina...) y los técnicos en inglés (Controller, Service, Dto).
- Todo async/await.
- Validar la entrada de los DTOs y devolver errores claros: 400 si el dato está mal, 404 si no existe, 403 si no tiene permiso.
- Cada cambio en el modelo lleva su migración de EF con un nombre descriptivo.
- Las fechas se guardan en UTC. Los días calendario sin hora (nacimiento, inicio y vencimiento de membresías) son `DateOnly`; "hoy" se calcula con `IReloj` en la zona del gimnasio (`Gimnasio:ZonaHoraria`).
- Los errores de negocio se lanzan desde los services con `ReglaNegocioException` (400), `NoEncontradoException` (404) o `SinPermisoException` (403); `ApiExceptionHandler` los convierte en ProblemDetails.
- `[Authorize(Roles=...)]` a nivel de clase se combina con AND con el del método: si un endpoint tiene que admitir más roles que la clase, poné los roles en cada endpoint y dejá la clase con `[Authorize]` solo.
- El usuario autenticado se obtiene con `IUsuarioActual`. Los endpoints del socio (`/api/mi/...`) nunca reciben ids: el socio sale del JWT.
- Los borrados son lógicos (estado o `Activo = false`), salvo que se indique otra cosa.
- Todo cambio de plan, pago o estado de un socio queda registrado en el Historial.

## Frontend

- React Router con un layout distinto por rol: `/admin`, `/profesor`, `/socio`. Las rutas se protegen según el rol que viene en el JWT.
- Llamadas a la API centralizadas en `src/api/`, con la URL base tomada de una variable de entorno (`VITE_API_URL`).
- Diseño responsive: los socios lo van a usar desde el celular.
- Gráficos con Recharts.

## Roles y permisos

| Rol | Puede |
|---|---|
| Administrador | Gestionar socios, profesores, planes, membresías, cuotas, pagos, gastos, equipamiento y reportes. Ve el dashboard de negocio (Gym Intelligence). |
| Profesor | Consultar sus alumnos, crear y editar rutinas, ver horarios y asistencias, ver el estado de los equipos y reportar fallas |
| Socio | Ver y editar sus datos personales, su cuota y vencimientos, sus asistencias, sus rutinas, su evolución y sus logros. Solo ve **sus propios datos**. |

## Módulos

### Socios
Nombre, Apellido, Teléfono, DNI (único), Fecha de nacimiento, Email (único, se usa para el login), Contraseña (la maneja Identity, siempre hasheada), Estado (Activo / Inactivo / Suspendido), Contacto de emergencia (nombre, teléfono y vínculo) y Fecha de inscripción.

### Cuenta y emails
- El email del socio se verifica con un link (Identity `EmailConfirmed`). El login **no** exige email confirmado; los avisos por email solo se envían a emails confirmados. Si el admin cambia el email, vuelve a quedar sin confirmar.
- "Olvidé mi contraseña" por email. Restablecer la contraseña con el link también confirma el email.
- Envío por `IEmailService`: SMTP de Gmail con contraseña de aplicación (`Email:Usuario` y `Email:Password` en user-secrets). Si `Email:Usuario` está vacío, los emails se escriben en el log (`LogEmailService`). Para volumen alto, cambiar la implementación por un proveedor transaccional.
- Seed: roles + admin inicial (`SeedAdmin:Email` / `SeedAdmin:Password`). Solo en Development y si existe `SeedDev:Password`: `profesor@gym.local`, `socio@gym.local` y planes de prueba.

### Planes y membresías
- **Plan:** nombre, precio, duración en días y cantidad de accesos (o ilimitado).
- **Membresía:** socio, plan, fecha de inicio, fecha de vencimiento, precio (copiado del plan, editable para descuentos) y estado (Activa / Cancelada). La situación de la cuota (Vigente, Por vencer, Vencida, Futura) y el saldo se calculan, no se guardan. Una renovación es una membresía nueva que empieza el día siguiente al vencimiento anterior.

### Versión con actividades
- Es la misma app con un interruptor por instalación: `Gimnasio:ConActividades` (apagado = versión gimnasio, sin cambios). Lo define quien instala, no el admin. El front lo recibe en `UsuarioDto` (`ConActividades`, `UsaRutinas`) y lo lee con `useVersion()`; se refresca al abrir la app.
- **Actividad** (`/api/actividades`, 404 si está apagado): nombre y `UsaRutinas`. No se borra, se desactiva; no se puede si la usa un plan activo.
- **Plan individual o combinado:** `PlanActividad` guarda la parte del precio de cada actividad; las partes tienen que sumar el precio. El socio sigue teniendo **una sola cuota a la vez** y entra cuando quiere: no se controla a qué actividad va.
- `MembresiaActividad` copia el reparto al asignar la cuota, en proporción al precio acordado (`RepartoActividades`, sin perder centavos). Cambiar el plan no mueve los números anteriores. La primera vez que un plan viejo recibe actividades, se completan sus cuotas que no tenían ninguna.
- **Gym Intelligence:** socios e ingresos del mes por actividad. El del combinado cuenta en cada una y su pago se reparte; la suma da los ingresos del mes. Lo que no tiene actividad figura como "Sin actividad".
- **Rutinas opcionales:** el socio ve la sección si tiene una rutina activa o si su cuota incluye una actividad que las usa. El personal, si alguna actividad activa las usa (o si todavía no cargó ninguna). Es solo de pantalla: la API de rutinas no cambia.
- No hay clases con cupo ni reservas (posible segunda etapa).

### Pagos
Importe, fecha, medio de pago (efectivo, transferencia, tarjeta, Mercado Pago) y estado (pendiente, pagado, anulado). Cada pago va asociado a una membresía.

### Asistencias y control de acceso
- Ingreso con QR: cada socio tiene en su app un **QR dinámico** (un token que cambia cada pocos segundos, para que no sirva una captura de pantalla). En recepción se escanea con una tablet o una webcam. Como alternativa, ingreso por DNI en un kiosco.
- Al ingresar, el sistema valida automáticamente la membresía. Bloquea el acceso si hay deuda, si la membresía está vencida o si el socio está suspendido, y muestra el motivo.
- Registra la hora de entrada y la de salida, y guarda el historial de visitas.
- Muestra en tiempo real cuántas personas hay adentro (SignalR) y los horarios más concurridos.

Decisiones de implementación (Fase 2):
- **Lectores sin persona:** no hay rol Recepción. Cada lector (tablet, PC con lector QR USB o webcam) es un `Dispositivo` que el admin da de alta; se vincula una vez abriendo `/kiosco?vincular=TOKEN` y después se autentica con el header `X-Dispositivo-Token` (esquema `Dispositivo`, en la base solo se guarda el hash SHA-256). Puede usar `POST /api/acceso/qr`, `POST /api/acceso/dni` y `GET /api/acceso/ocupacion`, nada más.
- **QR:** `LD1.{socioId}.{expUnix}.{nonce}.{firma}` con HMAC (clave derivada de `Jwt:Key`), válido `Gimnasio:QrValidezSegundos` (30 s) y de un solo uso.
- **Deuda:** una cuota impaga se puede pagar hasta el día `Gimnasio:DiaLimitePago` (10) inclusive del mes en que empieza; si empieza después de ese día, el límite es la fecha de inicio. Pasado el límite con saldo > 0, se bloquea. Antes, solo se avisa.
- **Salida:** volver a escanear con una asistencia abierta registra la salida. Si no, `CierreAsistenciasBackgroundService` la cierra sola a las `Gimnasio:HorasMaximasEstadia` (3) horas.
- Los rechazos quedan en `IntentoAcceso`. El ingreso manual (solo admin) saltea las reglas, pide motivo y queda en el Historial.
- Hub SignalR `/hubs/ocupacion` (requiere usuario logueado): evento `ocupacion` para todos y `acceso` solo para el grupo `admins`.

### Rutinas
- Rutina: profesor asignado, socio, objetivo, fechas y días de la semana.
- Por cada ejercicio: series, repeticiones, peso sugerido, descanso y link a un video demostrativo.
- El socio registra los pesos que usó en cada sesión y se arma su historial de entrenamiento.
- Aviso para subir la carga: si el socio completa todas las series y repeticiones con el mismo peso durante N sesiones seguidas, se le sugiere aumentar.

Decisiones de implementación (Fase 3):
- **Profesor:** entidad propia vinculada a un usuario de Identity con rol Profesor. Un profe inactivo no puede loguearse y su token deja de servir. Panel propio en `/api/profesor/...` (resumen, perfil, sus horarios).
- **Horarios** = turnos de los profesores (día, desde, hasta, actividad), no clases grupales. Sin superposiciones para el mismo profe.
- **Alumnos de un profe** = socios a los que les armó una rutina. Cualquier profe puede buscar entre los socios activos para armarle una nueva. El profe no ve DNI ni pagos.
- **Permisos de rutinas:** un profe ve todas las rutinas pero solo edita las suyas; puede duplicar una ajena (la copia es suya). El admin edita todas y las reasigna.
- **Estados de rutina:** Borrador → Activa → Finalizada. Un socio tiene a lo sumo una Activa (índice único filtrado); activar una nueva finaliza la anterior. El socio solo ve la activa. El Borrador queda como punto de entrada para rutinas armadas con IA, más adelante.
- La rutina se organiza en días (A, B, C…) con días de la semana sugeridos (máscara de bits, Lunes = bit 0).
- **Sesiones:** el socio registra cada serie (reps o segundos y peso). Registrar de nuevo el mismo día de rutina en la misma fecha reemplaza la sesión anterior.
- **Subir carga** (`ProgresionCarga`): en las últimas `Gimnasio:SesionesParaSubirCarga` (2) sesiones de ese ejercicio de la rutina, todas las series hechas con el tope de reps (o segundos) y el mismo peso > 0.
- **Peso indicado:** nunca cambia solo, lo decide el profe. Desde el aviso (inicio y ficha del alumno) lo actualiza con `PATCH /api/rutinas/ejercicios/{id}/peso`; se propone +2,5 kg (+1 kg si es menor a 10) y es editable. `RutinaEjercicio.FechaPesoSugerido` guarda cuándo cambió con la rutina activa: si fue después de la última sesión de ese ejercicio, al socio se le precarga el peso nuevo y no se sugiere subir hasta que vuelva a entrenar. Al profe no se le avisa si ya indicó más de lo que el socio viene haciendo.
- Los videos son links http/https; los de YouTube se embeben con `youtube-nocookie`.

### Evolución del socio
- Peso corporal y medidas (cintura, cadera, pecho, brazos, piernas), con fecha.
- Fotos de progreso **privadas**: se guardan fuera de `wwwroot` y solo se sirven por un endpoint autorizado al propio socio.
- Comparación mensual y gráficos de evolución.

Decisiones de implementación (Fase 4):
- **Mediciones:** una por día (guardar otra el mismo día la reemplaza), todos los campos opcionales pero al menos uno. Brazo y pierna: un valor cada uno. La comparación mensual usa el último valor de cada medida en el mes.
- **Archivos privados** (`IAlmacenamientoArchivos`): carpeta `Almacenamiento:Ruta` (por defecto `App_Data/privado`, fuera de wwwroot y en .gitignore), claves armadas por el servidor, máximo `Almacenamiento:MaximoMb` (10). Se sirven solo por endpoints autorizados con `Cache-Control: private, no-store`; el front los baja con el token y los muestra como blob.
- **Fotos:** se re-codifican a JPEG con SkiaSharp (`IProcesadorImagenes`): se enderezan según el EXIF y se descartan todos los metadatos (GPS incluido). Se guarda la foto (1600 px) y una miniatura. Se borran de verdad (excepción al borrado lógico). Al publicar en Linux hay que sumar el paquete `SkiaSharp.NativeAssets.Linux.NoDependencies`.
- **Compartir fotos:** interruptor general `Socio.CompartirFotosConProfesores` (apagado por defecto). Con él prendido las ven solo los profes que le armaron una rutina (`/api/alumnos/{id}/fotos`, rol Profesor). El admin nunca ve fotos ni medidas.

### Dashboard del socio
Días entrenados en el mes, calorías estimadas (fórmula MET según la duración; mostrarlo siempre como *estimación*), progreso físico, próximo vencimiento de la cuota y objetivos alcanzados.

Decisiones de implementación (Fase 4):
- **Días entrenados:** días (en la zona del gimnasio) con una asistencia o una sesión de entrenamiento registrada. Se compara con el mes anterior hasta el mismo día.
- **Calorías:** `Gimnasio:MetEntrenamiento` (5) × kg × horas de cada visita (entrada→salida, tope `HorasMaximasEstadia`; si la cerró el sistema cuenta `MinutosVisitaSinSalida`). Con el último peso cargado; si no hay, `PesoReferenciaKg` y se aclara.
- **Objetivos** (`ObjetivoSocio`, uno activo por tipo): peso meta (bajar o subir según el peso al fijarla; requiere un peso cargado; se marca alcanzado al guardar una medición que llega) y días por semana (semanas de lunes a domingo, se calcula). Los alcanzados quedan como logros (la misma meta alcanzada varias veces cuenta una vez); las medallas son de la Fase 7.

### Gamificación
- Puntos por asistencia, rachas de entrenamiento, medallas o insignias por objetivos (por ejemplo, 12 asistencias en el mes) y ranking mensual.
- Desafíos grupales.
- Premios o descuentos configurables por el administrador.
- El ranking se puede desactivar para quien no quiera aparecer.

Decisiones de implementación (Fase 7):
- **Puntos:** libro de movimientos (`MovimientoPuntos`) con una `Clave` única por socio, así que procesar dos veces no duplica. +`Gamificacion:PuntosAsistencia` (10) por día distinto con asistencia, +`PuntosEntrenamiento` (5) por sesión registrada **en un día con asistencia**, más los puntos de cada medalla y desafío. Los puntos **no vencen**. Un canje resta; si se cancela, se devuelven.
- **Proceso** (`IGamificacionService.ProcesarSocioAsync`): corre después de cada ingreso (también el manual), de registrar una sesión, de alcanzar una meta de peso, al abrir los logros del socio, en el proceso diario de alertas y al crear o editar un desafío. Si falla, no rompe la operación principal.
- **Racha:** semanas seguidas (lunes a domingo) cumpliendo la meta de días: la del objetivo activo del socio o `DiasSemanaRacha` (2). La semana en curso suma si ya se cumplió y no corta la racha si todavía no.
- **Medallas** editables por el admin (el tipo no cambia; no puede haber dos con el mismo tipo y umbral): días en un mes (se gana una vez por mes), semanas de racha, visitas totales, metas de peso alcanzadas y meses de antigüedad. Arrancan 9 sembradas. Al socio se le avisa solo de las ganadas en los últimos 7 días.
- **Ranking mensual:** puntos del mes sin contar canjes. Aparecen por defecto los socios activos; el socio se puede ocultar (`Socio.OcultarEnRanking`). Los empates comparten puesto. El socio ve "Nombre A." de los primeros `TamanioRanking` (10) más su propia fila; el admin ve todos con nombre completo.
- **Desafíos individuales:** visitas o entrenamientos en un rango de fechas (hasta 366 días, meta ≤ días), con puntos de premio. Si alguien ya lo cumplió solo se puede cambiar nombre, descripción, extender el fin o desactivarlo.
- **Premios:** canje por puntos, con stock opcional. El canje se hace en una transacción con bloqueo del socio (saldo y stock), queda Pendiente y avisa a los admins; el socio lo puede cancelar mientras está pendiente; el admin lo entrega o lo cancela con motivo. Todo queda en el Historial.
- El profe ve los logros de sus alumnos (sin el saldo de puntos); el admin, en la ficha del socio.

## Datos de desarrollo y pruebas
- `dotnet run -- --reset-db` (solo Development) borra la base, migra y carga el seed base. `dotnet run -- --demo` la borra y carga datos de demo realistas (`DemoSeeder`: profes, ~70 socios con casos de prueba, cuotas, pagos, asistencias, rutinas, gastos de 12 meses, gamificación). Todos con la contraseña `SeedDev:Password`.
- **Pruebas automáticas:** `node pruebas/correr.mjs` (ver `pruebas/README.md`). Corren contra una base aparte (`gymapp_pruebas`, se borra en cada corrida), nunca contra la de desarrollo. Correrlas antes de cada commit y sumar controles con cada cambio de reglas.
- Con `Gimnasio__ConActividades=true`, `--demo` carga además actividades y planes combinados.
- `Seguridad:IntentosAuthPorMinuto` (20) es el límite de intentos de login por minuto; las pruebas lo suben.

### Alertas automáticas
Un `BackgroundService` que corre una vez por día y genera notificaciones internas (el envío por email o WhatsApp queda para más adelante):
- Cuota por vencer y recordatorio de pago
- Socios que llevan muchos días sin venir
- Cumpleaños de socios
- Mantenimiento preventivo de máquinas

Decisiones de implementación (Fase 5):
- **Notificaciones internas** (`Notificacion`): por usuario, con una `Clave` única por usuario que evita duplicados (correr el proceso dos veces no repite avisos). Se ven en la campanita de la barra superior (cada 2 minutos y al cambiar de pantalla) y en `/{rol}/notificaciones`. Las leídas se borran a los `Alertas:DiasRetencion` (90) días; las demás, al doble.
- **Proceso diario** (`AlertasBackgroundService` → `IAlertasService`): revisa cada 5 minutos y corre una vez por día pasada `Alertas:Hora` (8:00, zona del gimnasio); si el servidor estaba apagado, corre al arrancar. Cada corrida queda en `EjecucionAlertas`. El admin puede correrlo a mano desde Historial.
- **Al socio:** cuota por vencer (a `DiasAvisoCuota` (7) días y el día anterior, si no tiene la renovación cargada), recordatorio de pago (a `DiasAvisoPago` (3) días del límite y el último día), `DiasSinVenir` (15) días sin venir con la cuota vigente y feliz cumpleaños (los del 29/2 lo festejan el 28/2 en años no bisiestos).
- **Al profesor:** alumno con su rutina activa que no viene hace 15 días, alumno para subir la carga (una vez por ejercicio y peso) y cumpleaños de sus alumnos (cualquier rutina suya). El umbral de "no vienen" de su inicio es el mismo `Alertas:DiasSinVenir`.
- **Al administrador:** un **resumen por tipo y por día** (cuotas por vencer, deuda, sin venir, cumpleaños), con link a la lista filtrada (o a la ficha si es uno solo). Si se vuelve a correr en el día, el resumen se reescribe con los datos nuevos y vuelve a quedar sin leer.
- El mantenimiento preventivo de máquinas se sumó con Equipamiento (Fase 8). Email y WhatsApp, más adelante.

### Predicción de abandono
Un puntaje de riesgo calculado con reglas (no hace falta machine learning). Por ejemplo:
- La frecuencia semanal cayó más del 50% respecto del promedio de los 2 meses anteriores
- Más de 15 días sin ingresar
- Cuotas vencidas
- No renovó la membresía

Si el puntaje supera un umbral, se genera una alerta para el administrador con los motivos.

Decisiones de implementación (Fase 6):
- `IRiesgoService`, se calcula al consultarlo (no se guarda). Evalúa a los socios activos con una cuota vigente o vencida hace menos de `Negocio:DiasParaBaja` días. Puntos (todo configurable en `Negocio`): más de 15 días sin venir +25 (más de 30: +35); visitas por semana de las últimas 4 semanas más de 50% por debajo de las 8 anteriores +30; cuota vencida sin renovar +25; deuda pasado el límite de pago +10; socio nuevo (menos de 60 días) que viene menos de una vez por semana +10. Tope 100; **alto** desde 50, **medio** desde 30. Siempre con sus motivos.
- La alerta es **solo para el admin**: el proceso diario mantiene `Socio.RiesgoAltoDesde` y avisa en un resumen solo por los que pasaron a riesgo alto ese día.

### Equipamiento
Inventario de máquinas y elementos, registro de mantenimiento, reporte de máquinas rotas, fecha del último mantenimiento, alertas de mantenimiento preventivo e historial de reparaciones.

Decisiones de implementación (Fase 8):
- **Equipo:** una máquina, o un lote de elementos iguales con `Cantidad` mayor a 1. Sin ubicación. Número de serie único si se carga. No se borra: se da de baja con motivo y se puede reactivar.
- **El estado no se guarda, se calcula:** de baja → Dada de baja; con una falla grave abierta → Fuera de servicio (en un lote, Con falla: el resto se sigue usando); con otra falla abierta → Con falla; si no, Operativa.
- **Fallas** (`FallaEquipo`): Reportada → En reparación (opcional) → Resuelta. Las reportan el admin y los profesores, con foto opcional; el resto es solo del admin. Al reportarse avisa a los admins (menos a quien la cargó) y el aviso se da por leído al pasar a reparación o resolverla. Días parado = días con una falla grave abierta, sin contar dos veces los superpuestos.
- **Mantenimiento preventivo:** `TareaMantenimiento` por equipo, cada N días. Solo el admin la marca como hecha; la próxima fecha es la del trabajo + N (cargar uno viejo no la mueve). El proceso diario avisa a los admins en un resumen de las vencidas y las que vencen en `Alertas:DiasAvisoMantenimiento` (7) días.
- **Gastos:** el costo de una reparación o un mantenimiento se carga solo en Gastos (categoría Mantenimiento), salvo que se destilde. La compra de un equipo, solo si se pide al darlo de alta (apagado por defecto, categoría Equipamiento). Queda enlazado al gasto: si el gasto se corrige o se anula, la ficha muestra lo mismo.
- El profesor usa `/api/equipamiento/sala` (`/profesor/equipos`), que no trae precios ni costos.

### Gastos
Registro de gastos del gimnasio (categoría, importe, fecha), para calcular la rentabilidad.

Decisiones de implementación (Fase 6):
- `CategoriaGasto` editable por el admin (arranca con Alquiler, Sueldos, Servicios, Mantenimiento, Equipamiento, Limpieza, Impuestos, Marketing y Otros). No se borran: se desactivan, y los gastos viejos las conservan.
- `Gasto`: fecha (`DateOnly`), categoría, descripción, importe, medio de pago, proveedor, comprobante privado opcional (PDF o foto) y `EsFijo`. Anular pide motivo (borrado lógico). Todo queda en el Historial.
- **Gastos fijos:** los marcados como fijos del mes anterior que todavía no se cargaron (misma categoría y descripción) se proponen en la pantalla de Gastos; el admin revisa fecha e importe y confirma. No se cargan solos.

### Historial
Auditoría de cambios de plan, pagos, cambios de estado y actividad: qué cambió, quién lo hizo y cuándo.
La tabla y `IHistorialService` existen desde la Fase 1 (se registra en el mismo `SaveChanges` que el cambio); la pantalla para consultarlo es de la Fase 5.

Decisiones de implementación (Fase 5):
- Pantalla `/admin/historial` (solo admin): filtros por fechas (días locales), persona del personal, entidad, socio y texto del detalle (sin acentos ni mayúsculas), paginada. La ficha del socio muestra sus últimos cambios con link al historial filtrado.
- Se registran también los inicios de sesión del **personal** (Administrador y Profesor), no los de los socios, y los cambios de planes (alta, edición con antes → después, baja y reactivación).

### Gym Intelligence (dashboard del administrador)
- Socios nuevos del mes, bajas y porcentaje de renovación
- Ingresos, gastos y rentabilidad del mes, y proyección de ingresos
- Socios activos e inactivos
- Horarios de mayor concurrencia
- Profesor con más alumnos
- Porcentaje de socios que asisten con regularidad
- Socios en riesgo de abandono

## Fuera de alcance

- **Apto físico:** existió hasta diciembre de 2026 y se quitó por decisión de producto (los gimnasios casi no lo usan). No volver a sumarlo salvo pedido expreso.

## Privacidad

Las fotos de progreso y las medidas corporales son datos sensibles (datos de salud). Solo los ve el propio socio. Los profesores no ven las fotos, salvo que el socio lo autorice.

## Plan de trabajo por fases

Trabajar **una fase por vez**. Al terminar cada una: compila, corre la migración, se puede probar desde el front y se hace commit.

1. **Base:** login con JWT, roles, seed de un administrador inicial, Socios (CRUD), Planes, Membresías, Pagos y cuotas. Layouts del front por rol.
2. **Acceso:** asistencias, ingreso con QR dinámico y por DNI, validación y bloqueo, ocupación en tiempo real.
3. **Entrenamiento:** profesores, horarios, rutinas, registro de pesos, videos, aviso para subir la carga.
4. **Socio:** dashboard personal, evolución (peso, medidas, fotos privadas, gráficos).
5. **Alertas e historial:** BackgroundService de alertas y auditoría.
6. **Negocio:** gastos, Gym Intelligence, predicción de abandono.
7. **Gamificación.**
8. **Equipamiento.**
Decisiones de implementación (Fase 6):
- Reemplaza el dashboard del admin (`/admin`), con selector de mes. El mes en curso muestra además lo operativo de hoy y la proyección.
- **Baja:** el socio que no renovó dentro de `Negocio:DiasParaBaja` (30) días del vencimiento (cuenta el día que se cumple el plazo) o que pasó a Inactivo (`Socio.FechaBaja`). Un socio cuenta una vez por mes.
- **Renovación:** de las cuotas que vencieron en el mes, renovadas / (renovadas + no renovadas con el plazo cumplido); las que siguen en plazo se muestran aparte.
- **Regularidad:** socios con cuota vigente con `Negocio:VisitasSemanalesRegular` (2) visitas o más por semana en las últimas 4 semanas (días distintos).
- **Proyección** (solo el mes en curso): cobrado + lo que falta cobrar de las cuotas que empiezan en el mes + las cuotas que vencen antes de fin de mes sin renovación cargada × la tasa de renovación de los últimos 3 meses × el precio de su plan.
- **Activos** = con una cuota vigente algún día del mes. **Profesor con más alumnos** = socios con una rutina activa suya.
- Gráficos: ingresos y gastos, y altas y bajas (12 meses, barras agrupadas con leyenda y tabla), gastos por categoría (barras horizontales) y socios activos. Las dos series usan `--serie-1` / `--serie-2` (validadas para daltonismo en los dos temas).

