using System.Globalization;
using System.Text;
using GymApp.Api.Models;
using GymApp.Api.Services;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Data;

/// <summary>
/// Datos de demostración (solo Development, con <c>dotnet run -- --demo</c>, sobre una base recién creada):
/// 3 profesores, ~60 socios con siete meses de historia (cuotas, pagos, asistencias, rutinas, sesiones, mediciones,
/// aptos), gastos del gimnasio, premios y desafíos. Al final procesa la gamificación y corre las alertas del día.
/// Todo es aleatorio pero reproducible (semilla fija), relativo a la fecha de hoy.
/// </summary>
public static class DemoSeeder
{
    private enum Perfil
    {
        /// <summary>3-4 veces por semana.</summary>
        Constante,
        /// <summary>Unas 2 veces por semana.</summary>
        Moderado,
        /// <summary>Una vez por semana o menos.</summary>
        Ocasional,
        /// <summary>Venía seguido y en el último mes casi dejó (riesgo alto).</summary>
        EnCaida,
        /// <summary>Con la cuota al día pero hace semanas que no viene.</summary>
        SinVenir,
        /// <summary>Cuota del mes impaga, pasado el día límite: tiene el ingreso bloqueado.</summary>
        Deudor,
        /// <summary>La cuota vence en 3 días y no renovó todavía.</summary>
        PorVencer,
        /// <summary>La cuota venció hace 12 días y no renovó (todavía en plazo para no ser baja).</summary>
        Vencido,
        /// <summary>No renovó hace más de un mes.</summary>
        Baja,
        /// <summary>Dado de baja (Inactivo).</summary>
        Inactivo,
        /// <summary>Suspendido hace 10 días.</summary>
        Suspendido
    }

    private sealed record Def(
        string Nombre, string Apellido, string Email, Perfil Perfil, int Cuotas, int PlanIdx, int? ProfeIdx,
        bool Mujer, int Ajuste = 0);

    public static async Task SeedAsync(IServiceProvider sp, string password, ILogger logger)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var reloj = sp.GetRequiredService<IReloj>();
        var almacenamiento = sp.GetRequiredService<IAlmacenamientoArchivos>();
        var config = sp.GetRequiredService<IConfiguration>();

        if (await db.Socios.AnyAsync())
        {
            logger.LogWarning("La base ya tiene socios: no se cargan los datos de demo (usá --demo, que la recrea).");
            return;
        }

        var rnd = new Random(1214);
        var hoy = reloj.Hoy;
        var ahoraUtc = reloj.AhoraUtc;
        DateTime Momento(DateOnly dia, int hora, int minuto) => reloj.InicioDelDiaUtc(dia).AddHours(hora).AddMinutes(minuto);

        var adminEmail = config["SeedAdmin:Email"];
        var adminId = adminEmail is null ? (Guid?)null : (await userManager.FindByEmailAsync(adminEmail))?.Id;

        await DbSeeder.SembrarEjerciciosAsync(db);
        var ej = await db.Ejercicios.ToDictionaryAsync(e => e.Nombre, e => e.Id);

        // ---------- Planes ----------
        var planes = new[]
        {
            new Plan { Nombre = "Mensual libre", Precio = 30000, DuracionDias = 30, CantidadAccesos = null },
            new Plan { Nombre = "Mensual 3 veces por semana", Precio = 24000, DuracionDias = 30, CantidadAccesos = 12 },
            new Plan { Nombre = "Trimestral libre", Precio = 81000, DuracionDias = 90, CantidadAccesos = null }
        };
        db.Planes.AddRange(planes);
        await db.SaveChangesAsync();

        // ---------- Profesores ----------
        async Task<Profesor> Profe(string email, string nombre, string apellido, string dni, string especialidad, params HorarioProfesor[] horarios)
        {
            var usuario = await CrearUsuarioAsync(userManager, email, password, Roles.Profesor);
            var profe = new Profesor
            {
                UsuarioId = usuario.Id, Nombre = nombre, Apellido = apellido, Dni = dni, Telefono = Telefono(rnd),
                Especialidad = especialidad, FechaAlta = Momento(hoy.AddMonths(-20), 9, 0), Horarios = [.. horarios]
            };
            db.Profesores.Add(profe);
            return profe;
        }
        HorarioProfesor H(DiaSemana dia, int desde, int hasta, string actividad) =>
            new() { Dia = dia, Desde = new TimeOnly(desde, 0), Hasta = new TimeOnly(hasta, 0), Actividad = actividad };

        var profes = new[]
        {
            await Profe("profesor@gym.local", "Carla", "Méndez", "28456123", "Musculación e hipertrofia",
                H(DiaSemana.Lunes, 7, 13, "Sala de musculación"), H(DiaSemana.Miercoles, 7, 13, "Sala de musculación"),
                H(DiaSemana.Viernes, 7, 13, "Sala de musculación")),
            await Profe("martin@gym.local", "Martín", "Ríos", "31789456", "Funcional y fuerza",
                H(DiaSemana.Lunes, 17, 22, "Funcional"), H(DiaSemana.Martes, 17, 22, "Sala de musculación"),
                H(DiaSemana.Jueves, 17, 22, "Sala de musculación"), H(DiaSemana.Sabado, 9, 13, "Funcional")),
            await Profe("sofia@gym.local", "Sofía", "Herrera", "33654987", "Entrenamiento para bajar de peso",
                H(DiaSemana.Martes, 8, 12, "Sala de musculación"), H(DiaSemana.Miercoles, 17, 21, "Circuito"),
                H(DiaSemana.Viernes, 17, 21, "Circuito"))
        };
        await db.SaveChangesAsync();

        // ---------- Quiénes son ----------
        var defs = new List<Def>
        {
            new("Juan", "Pérez", "socio@gym.local", Perfil.Constante, 15, 0, 0, false),
            new("Valentina", "Gómez", "valentina@gym.local", Perfil.Deudor, 6, 0, 1, true),
            new("Lucas", "Fernández", "lucas@gym.local", Perfil.PorVencer, 4, 0, 0, false),
            new("Camila", "Rodríguez", "camila@gym.local", Perfil.EnCaida, 8, 0, 2, true),
            new("Martina", "López", "martina@gym.local", Perfil.Vencido, 5, 1, 2, true),
            new("Diego", "Sánchez", "diego@gym.local", Perfil.Suspendido, 7, 0, 1, false),
            new("Florencia", "Díaz", "florencia@gym.local", Perfil.Inactivo, 5, 0, null, true),
            new("Nicolás", "Romero", "nicolas@gym.local", Perfil.Moderado, 1, 0, 1, false),
            new("Agustina", "Torres", "agustina@gym.local", Perfil.Constante, 9, 1, 2, true),
            new("Tomás", "Álvarez", "tomas@gym.local", Perfil.Moderado, 2, 0, 0, false),
        };
        string[] mujeres = ["Lucía", "Sofía", "Julieta", "Micaela", "Carolina", "Paula", "Rocío", "Antonella", "Victoria", "Milagros",
            "Belén", "Daniela", "Natalia", "Romina", "Luciana", "Abril", "Catalina", "Delfina", "Josefina", "Brenda"];
        string[] varones = ["Mateo", "Santiago", "Joaquín", "Benjamín", "Facundo", "Matías", "Franco", "Gonzalo", "Ezequiel", "Federico",
            "Leandro", "Ignacio", "Bruno", "Martín", "Gastón", "Pablo", "Sebastián", "Emiliano", "Lautaro", "Maximiliano"];
        string[] apellidos = ["González", "Martínez", "García", "Sosa", "Ruiz", "Ramírez", "Flores", "Benítez", "Acosta", "Medina",
            "Aguirre", "Pereyra", "Gutiérrez", "Giménez", "Molina", "Silva", "Castro", "Rojas", "Ortiz", "Núñez", "Luna", "Juárez",
            "Cabrera", "Morales", "Godoy", "Moreno", "Ferreyra", "Domínguez", "Vega", "Correa"];
        // Reparto de perfiles de los demás: la mayoría viene, algunos aflojan, algunos se fueron.
        Perfil[] bolsa = [.. Enumerable.Repeat(Perfil.Constante, 15), .. Enumerable.Repeat(Perfil.Moderado, 17),
            .. Enumerable.Repeat(Perfil.Ocasional, 8), .. Enumerable.Repeat(Perfil.SinVenir, 3), .. Enumerable.Repeat(Perfil.Baja, 12),
            .. Enumerable.Repeat(Perfil.Inactivo, 3)];
        var usados = defs.Select(d => d.Nombre + d.Apellido).ToHashSet();
        foreach (var perfil in bolsa.OrderBy(_ => rnd.Next()))
        {
            var mujer = rnd.Next(2) == 0;
            string nombre, apellido;
            do
            {
                nombre = (mujer ? mujeres : varones)[rnd.Next(20)];
                apellido = apellidos[rnd.Next(apellidos.Length)];
            } while (!usados.Add(nombre + apellido));
            // Antigüedad: más socios nuevos que viejos (el gimnasio viene creciendo).
            var cuotas = perfil == Perfil.Baja || perfil == Perfil.Inactivo ? rnd.Next(3, 9) : 1 + (int)(Math.Pow(rnd.NextDouble(), 1.2) * 15);
            var plan = rnd.NextDouble() switch { < 0.62 => 0, < 0.9 => 1, _ => 2 };
            if (plan == 2) cuotas = Math.Max(1, cuotas / 3);
            int? profe = rnd.NextDouble() < 0.8 ? rnd.Next(3) : null;
            defs.Add(new Def(nombre, apellido, $"{SinAcentos(nombre).ToLowerInvariant()}.{SinAcentos(apellido).ToLowerInvariant()}@gym.local",
                perfil, cuotas, plan, profe, mujer, rnd.Next(-6, 7)));
        }

        // ---------- Plantillas de rutina ----------
        RutinaEjercicio E(string nombre, int series, int min, int? max, decimal? peso, int descanso = 90) => new()
        {
            EjercicioId = ej[nombre], Series = series, RepeticionesMin = min, RepeticionesMax = max, PesoSugerido = peso, DescansoSegundos = descanso
        };
        RutinaEjercicio T(string nombre, int series, int segundos) => new()
        {
            EjercicioId = ej[nombre], Series = series, Segundos = segundos, DescansoSegundos = 45
        };
        RutinaDia Dia(int orden, string nombre, DiaSemana[] dias, params RutinaEjercicio[] ejercicios)
        {
            for (var i = 0; i < ejercicios.Length; i++) ejercicios[i].Orden = i + 1;
            return new RutinaDia { Orden = orden, Nombre = nombre, DiasSemana = DiasSemana.AMascara(dias), Ejercicios = [.. ejercicios] };
        }
        // Escala los pesos de la plantilla según la persona (las mujeres arrancan un poco más livianas en tren superior).
        Rutina Plantilla(int tipo, decimal f) => tipo switch
        {
            0 => new Rutina
            {
                Nombre = "Hipertrofia 3 días", Objetivo = ObjetivoRutina.Hipertrofia,
                Observaciones = "Entrá en calor 10 minutos antes. Si algún ejercicio molesta, avisame.",
                Dias =
                [
                    Dia(1, "Día A – Pecho, hombros y tríceps", [DiaSemana.Lunes, DiaSemana.Jueves],
                        E("Press de banca plano", 4, 8, 10, R(40 * f)), E("Press inclinado con mancuernas", 3, 10, 12, R(14 * f)),
                        E("Elevaciones laterales", 3, 12, 15, R(6 * f), 60), E("Extensión de tríceps en polea", 3, 12, null, R(20 * f), 60)),
                    Dia(2, "Día B – Piernas y abdomen", [DiaSemana.Martes, DiaSemana.Viernes],
                        E("Sentadilla", 4, 8, 10, R(50 * f), 120), E("Prensa", 3, 10, 12, R(100 * f)),
                        E("Camilla de isquiotibiales", 3, 12, null, R(25 * f), 60), T("Plancha", 3, 40)),
                    Dia(3, "Día C – Espalda y bíceps", [DiaSemana.Miercoles],
                        E("Jalón al pecho", 4, 8, 10, R(45 * f)), E("Remo con mancuerna a una mano", 3, 10, 12, R(18 * f)),
                        E("Curl con barra", 3, 10, 12, R(20 * f), 60))
                ]
            },
            1 => new Rutina
            {
                Nombre = "Full body 2 días", Objetivo = ObjetivoRutina.General,
                Observaciones = "Priorizá la técnica antes que el peso.",
                Dias =
                [
                    Dia(1, "Día A – Empuje y piernas", [DiaSemana.Lunes, DiaSemana.Jueves],
                        E("Sentadilla", 3, 10, 12, R(40 * f), 90), E("Press de banca plano", 3, 10, 12, R(30 * f)),
                        E("Press militar", 3, 10, 12, R(20 * f)), T("Plancha", 3, 30)),
                    Dia(2, "Día B – Tracción y glúteos", [DiaSemana.Martes, DiaSemana.Viernes],
                        E("Hip thrust", 3, 10, 12, R(50 * f)), E("Jalón al pecho", 3, 10, 12, R(35 * f)),
                        E("Remo con barra", 3, 10, 12, R(30 * f)), E("Crunch abdominal", 3, 15, 20, null, 45))
                ]
            },
            _ => new Rutina
            {
                Nombre = "Circuito quema grasa", Objetivo = ObjetivoRutina.BajarDePeso,
                Observaciones = "Poco descanso entre ejercicios. Terminá con 15 minutos de cinta.",
                Dias =
                [
                    Dia(1, "Circuito 1", [DiaSemana.Lunes, DiaSemana.Miercoles, DiaSemana.Viernes],
                        E("Kettlebell swing", 4, 15, 20, R(12 * f), 45), E("Estocadas", 3, 12, 14, R(8 * f), 45),
                        T("Burpees", 3, 40), T("Bicicleta fija", 1, 600)),
                    Dia(2, "Circuito 2", [DiaSemana.Martes, DiaSemana.Jueves],
                        E("Prensa", 3, 15, 20, R(70 * f), 45), E("Remo con mancuerna a una mano", 3, 12, 15, R(12 * f), 45),
                        T("Plancha", 3, 40), T("Cinta", 1, 900))
                ]
            }
        };

        // ---------- Socios con su historia ----------
        double[] pesoHora = [0, 0, 0, 0, 0, 0, 0, 8, 10, 7, 5, 4, 4, 3, 3, 3, 4, 7, 11, 12, 9, 5, 0, 0];
        int HoraPreferida()
        {
            var total = pesoHora.Sum();
            var x = rnd.NextDouble() * total;
            for (var h = 0; h < 24; h++) { x -= pesoHora[h]; if (x <= 0) return h; }
            return 19;
        }
        double[] pesoDia = [0.05, 1.2, 1.1, 1.15, 1.05, 0.95, 0.5]; // domingo..sábado

        string[] vinculos = ["Madre", "Padre", "Pareja", "Hermana", "Hermano", "Amiga", "Amigo"];
        var dni = 30_100_000;
        var socios = new List<(Def Def, Socio Socio, Profesor? Profe)>();

        foreach (var d in defs)
        {
            var plan = planes[d.PlanIdx];
            var dur = plan.DuracionDias;

            // Inicio de la última cuota (ancla) según el perfil; las anteriores van hacia atrás, sin huecos.
            var ultima = d.Perfil switch
            {
                Perfil.Deudor => hoy.AddDays(-12),
                Perfil.PorVencer => hoy.AddDays(3 - (dur - 1)),
                Perfil.Vencido => hoy.AddDays(-12 - (dur - 1)),
                Perfil.Baja => hoy.AddDays(-rnd.Next(40, 300) - (dur - 1)),
                Perfil.Inactivo => hoy.AddDays(-rnd.Next(35, 100) - (dur - 1)),
                _ when d.Email == "nicolas@gym.local" => hoy.AddDays(-9),
                _ when d.Email == "socio@gym.local" => hoy.AddDays(-8),
                _ => hoy.AddDays(-rnd.Next(0, dur))
            };
            var primera = ultima.AddDays(-dur * (d.Cuotas - 1));
            var usuario = await CrearUsuarioAsync(userManager, d.Email, password, Roles.Socio);
            var nacimiento = hoy.AddYears(-rnd.Next(19, 56)).AddDays(-rnd.Next(0, 365));
            if (d.Email == "agustina@gym.local") nacimiento = new DateOnly(1996, hoy.AddDays(2).Month, hoy.AddDays(2).Day);

            var socio = new Socio
            {
                UsuarioId = usuario.Id, Nombre = d.Nombre, Apellido = d.Apellido, Dni = (dni += rnd.Next(1_000, 90_000)).ToString(),
                Telefono = Telefono(rnd), FechaNacimiento = nacimiento,
                FechaInscripcion = Momento(primera, 10, rnd.Next(0, 59)),
                ContactoEmergencia = new ContactoEmergencia
                {
                    Nombre = $"{(rnd.Next(2) == 0 ? mujeres : varones)[rnd.Next(20)]} {d.Apellido}", Telefono = Telefono(rnd),
                    Vinculo = vinculos[rnd.Next(vinculos.Length)]
                },
                OcultarEnRanking = rnd.NextDouble() < 0.08
            };

            for (var i = 0; i < d.Cuotas; i++)
            {
                var inicio = primera.AddDays(dur * i);
                var m = new Membresia
                {
                    PlanId = plan.Id, FechaInicio = inicio, FechaVencimiento = inicio.AddDays(dur - 1), Precio = plan.Precio,
                    FechaCreacion = Momento(inicio, 9, rnd.Next(0, 59))
                };
                var impaga = d.Perfil == Perfil.Deudor && i == d.Cuotas - 1;
                if (!impaga)
                {
                    var pago = inicio.AddDays(Math.Min(rnd.Next(0, 4), 0 + (inicio.Day <= 6 ? 3 : 0)));
                    if (pago > hoy) pago = hoy;
                    m.Pagos.Add(new Pago
                    {
                        Importe = plan.Precio, Fecha = Momento(pago, rnd.Next(9, 20), rnd.Next(0, 59)), Estado = EstadoPago.Pagado,
                        MedioPago = rnd.NextDouble() switch { < 0.35 => MedioPago.Efectivo, < 0.65 => MedioPago.Transferencia, < 0.9 => MedioPago.MercadoPago, _ => MedioPago.Tarjeta },
                        RegistradoPorId = adminId
                    });
                }
                socio.Membresias.Add(m);
            }

            switch (d.Perfil)
            {
                case Perfil.Inactivo:
                    socio.Estado = EstadoSocio.Inactivo;
                    socio.FechaBaja = Momento(socio.Membresias[^1].FechaVencimiento.AddDays(rnd.Next(2, 8)), 11, 0);
                    break;
                case Perfil.Suspendido:
                    socio.Estado = EstadoSocio.Suspendido;
                    break;
                // De los que no renovaron hace más de dos meses, a la mayoría el admin ya los pasó a Inactivo.
                case Perfil.Baja when socio.Membresias[^1].FechaVencimiento < hoy.AddDays(-60) && rnd.NextDouble() < 0.7:
                    socio.Estado = EstadoSocio.Inactivo;
                    socio.FechaBaja = Momento(socio.Membresias[^1].FechaVencimiento.AddDays(rnd.Next(35, 50)), 11, 0);
                    break;
            }

            // ---------- Asistencias ----------
            var hasta = socio.Membresias[^1].FechaVencimiento < hoy ? socio.Membresias[^1].FechaVencimiento : hoy;
            var ultimaVisita = d.Perfil switch
            {
                Perfil.SinVenir => hoy.AddDays(-rnd.Next(18, 30)),
                Perfil.EnCaida => hoy.AddDays(-17),
                Perfil.Vencido => hoy.AddDays(-14),
                Perfil.Suspendido => hoy.AddDays(-11),
                // Vino hasta el último día para pagar; desde ahí tiene el ingreso bloqueado.
                Perfil.Deudor => socio.Membresias[^1].FechaInicio.Day <= 10
                    ? new DateOnly(socio.Membresias[^1].FechaInicio.Year, socio.Membresias[^1].FechaInicio.Month, 10)
                    : socio.Membresias[^1].FechaInicio,
                _ => hasta
            };
            if (ultimaVisita < hasta) hasta = ultimaVisita;

            var frecuencia = d.Perfil switch
            {
                Perfil.Constante => 3.6,
                Perfil.Moderado or Perfil.Deudor or Perfil.PorVencer or Perfil.Suspendido => 2.3,
                Perfil.EnCaida => 4.0,
                Perfil.Ocasional => 1.0,
                _ => 2.0
            } * (0.85 + rnd.NextDouble() * 0.3);
            var hora = HoraPreferida();
            var duracion = rnd.Next(55, 95);

            foreach (var m in socio.Membresias)
            {
                var accesos = 0;
                for (var dia = m.FechaInicio; dia <= m.FechaVencimiento && dia <= hasta; dia = dia.AddDays(1))
                {
                    var f = frecuencia;
                    if (d.Perfil == Perfil.EnCaida && dia > hoy.AddDays(-28)) f = 0.5;
                    if (rnd.NextDouble() >= f * pesoDia[(int)dia.DayOfWeek] / 6.0) continue;
                    if (plan.CantidadAccesos is { } tope && accesos >= tope) break;

                    var h = dia.DayOfWeek switch
                    {
                        DayOfWeek.Saturday => rnd.Next(9, 13),
                        DayOfWeek.Sunday => rnd.Next(10, 12),
                        _ => Math.Clamp(hora + rnd.Next(-1, 2), 7, 21)
                    };
                    var entrada = Momento(dia, h, rnd.Next(0, 60));
                    if (entrada > ahoraUtc) continue;
                    var salida = entrada.AddMinutes(duracion + rnd.Next(-15, 20));
                    db.Asistencias.Add(new Asistencia
                    {
                        Socio = socio, Membresia = m, FechaEntrada = entrada,
                        FechaSalida = salida > ahoraUtc ? null : salida,
                        Metodo = rnd.NextDouble() < 0.85 ? MetodoAcceso.QR : MetodoAcceso.DNI
                    });
                    accesos++;
                }
            }

            db.Socios.Add(socio);
            socios.Add((d, socio, d.ProfeIdx is { } p ? profes[p] : null));
        }
        await db.SaveChangesAsync();
        logger.LogInformation("Demo: {Socios} socios y {Asistencias} asistencias.", socios.Count, await db.Asistencias.CountAsync());

        // ---------- Rutinas y sesiones ----------
        var visitasPorSocio = (await db.Asistencias.Select(a => new { a.SocioId, a.FechaEntrada }).ToListAsync())
            .GroupBy(a => a.SocioId)
            .ToDictionary(g => g.Key, g => g.Select(a => DateOnly.FromDateTime(reloj.ALocal(a.FechaEntrada))).Distinct().Order().ToList());

        foreach (var (d, socio, profe) in socios.Where(s => s.Profe is not null))
        {
            var activo = d.Perfil is not (Perfil.Baja or Perfil.Inactivo);
            var factor = (d.Mujer ? 0.7m : 1m) * (0.85m + (decimal)rnd.NextDouble() * 0.4m);
            var tipo = d.Email switch
            {
                "socio@gym.local" => 0,
                "camila@gym.local" or "martina@gym.local" => 2,
                _ => profe!.Id == profes[2].Id ? 2 : rnd.Next(2)
            };
            var inicioSocio = DateOnly.FromDateTime(reloj.ALocal(socio.FechaInscripcion));
            var inicio = inicioSocio > hoy.AddDays(-70) ? inicioSocio : hoy.AddDays(-rnd.Next(35, 70));
            if (d.Email == "socio@gym.local") inicio = hoy.AddDays(-56);

            // Los de más antigüedad tuvieron una rutina anterior, ya finalizada.
            if (inicio > inicioSocio.AddDays(30))
            {
                var vieja = Plantilla(rnd.Next(2), factor * 0.85m);
                vieja.SocioId = socio.Id; vieja.ProfesorId = profe!.Id; vieja.Estado = EstadoRutina.Finalizada;
                vieja.FechaInicio = inicioSocio; vieja.FechaFin = inicio.AddDays(-1);
                vieja.FechaCreacion = Momento(inicioSocio, 10, 0); vieja.FechaModificacion = Momento(inicio, 10, 0);
                db.Rutinas.Add(vieja);
            }

            var rutina = Plantilla(tipo, factor);
            rutina.SocioId = socio.Id; rutina.ProfesorId = profe!.Id;
            rutina.Estado = activo ? EstadoRutina.Activa : EstadoRutina.Finalizada;
            rutina.FechaInicio = inicio;
            rutina.FechaCreacion = Momento(inicio, 10, 30); rutina.FechaModificacion = rutina.FechaCreacion;
            db.Rutinas.Add(rutina);
            await db.SaveChangesAsync();

            // Registra el entrenamiento en buena parte de los días que vino, rotando los días de la rutina.
            var probabilidad = d.Email == "socio@gym.local" ? 0.95 : 0.45 + rnd.NextDouble() * 0.4;
            var dias = rutina.Dias.OrderBy(x => x.Orden).ToList();
            var siguiente = 0;
            var sesionesHechas = 0;
            foreach (var dia in visitasPorSocio.GetValueOrDefault(socio.Id, []).Where(x => x >= inicio))
            {
                if (rnd.NextDouble() >= probabilidad) continue;
                var rd = dias[siguiente++ % dias.Count];
                var semana = (dia.DayNumber - inicio.DayNumber) / 7;
                var sesion = new SesionEntrenamiento
                {
                    SocioId = socio.Id, RutinaId = rutina.Id, RutinaDiaId = rd.Id, NombreDia = rd.Nombre, Fecha = dia,
                    FechaRegistro = Momento(dia, 20, rnd.Next(0, 59)),
                    Comentario = rnd.NextDouble() < 0.08 ? "Me sentí muy bien hoy." : null
                };
                foreach (var e in rd.Ejercicios.OrderBy(x => x.Orden))
                {
                    // Sube un escalón de peso cada 3 semanas; las últimas series a veces quedan cortas.
                    var peso = e.PesoSugerido is { } p ? R(p * (1 + 0.05m * (semana / 3))) : (decimal?)null;
                    for (var s = 1; s <= e.Series; s++)
                    {
                        var max = e.RepeticionesMax ?? e.RepeticionesMin;
                        // Las últimas series a veces quedan cortas: así no todos los ejercicios piden subir la carga.
                        var corta = s >= e.Series - 1 && rnd.NextDouble() < 0.35;
                        sesion.Series.Add(new RegistroSerie
                        {
                            EjercicioId = e.EjercicioId, RutinaEjercicioId = e.Id, NumeroSerie = s, Peso = peso,
                            Repeticiones = e.Segundos is null ? (corta ? e.RepeticionesMin : max) : null,
                            Segundos = e.Segundos
                        });
                    }
                }
                db.SesionesEntrenamiento.Add(sesion);
                sesionesHechas++;
            }
            if (sesionesHechas > 0) await db.SaveChangesAsync();
        }

        // ---------- Mediciones y objetivos ----------
        var conMediciones = socios.Where(s => s.Def.Email == "socio@gym.local" || (s.Def.Perfil is Perfil.Constante or Perfil.Moderado && rnd.NextDouble() < 0.35)).ToList();
        foreach (var (d, socio, _) in conMediciones)
        {
            var juan = d.Email == "socio@gym.local";
            var meses = juan ? 5 : rnd.Next(2, 6);
            var pesoInicial = juan ? 84.2m : Math.Round((d.Mujer ? 62m : 78m) + (decimal)(rnd.NextDouble() * 18), 1);
            var bajar = juan || rnd.NextDouble() < 0.7;
            var paso = juan ? -0.55m : bajar ? -(0.2m + (decimal)rnd.NextDouble() * 0.5m) : 0.1m + (decimal)rnd.NextDouble() * 0.25m;
            var inicioMed = hoy.AddDays(-14 * (meses * 2 - 1) - 2);
            var peso = pesoInicial;
            for (var i = 0; i < meses * 2; i++)
            {
                var fecha = inicioMed.AddDays(14 * i);
                var completa = i % 2 == 0;
                db.MedicionesCorporales.Add(new MedicionCorporal
                {
                    SocioId = socio.Id, Fecha = fecha, Peso = peso,
                    Cintura = completa ? Math.Round((d.Mujer ? 74m : 92m) + (peso - pesoInicial) * 0.8m, 1) : null,
                    Cadera = completa ? Math.Round((d.Mujer ? 100m : 100m) + (peso - pesoInicial) * 0.4m, 1) : null,
                    Pecho = completa && !d.Mujer ? Math.Round(102m - (peso - pesoInicial) * 0.1m, 1) : null,
                    Brazo = completa ? Math.Round((d.Mujer ? 28m : 34m) + i * 0.1m, 1) : null,
                    Pierna = completa ? Math.Round((d.Mujer ? 55m : 57m) + i * 0.05m, 1) : null,
                    FechaRegistro = Momento(fecha, 8, 30)
                });
                peso = Math.Round(peso + paso + (decimal)(rnd.NextDouble() * 0.3 - 0.15), 1);
            }
            var inicioObj = inicioMed;
            if (juan)
            {
                // Una meta intermedia que ya cumplió (82 kg) y la actual (78 kg).
                var alcanzada = db.MedicionesCorporales.Local.Where(m => m.SocioId == socio.Id && m.Peso <= 82m).Select(m => (DateOnly?)m.Fecha).Min();
                db.ObjetivosSocios.Add(new ObjetivoSocio
                {
                    SocioId = socio.Id, Tipo = TipoObjetivo.PesoCorporal, Valor = 82m, ValorInicial = pesoInicial, FechaInicio = inicioObj,
                    FechaAlcanzado = alcanzada, Activo = false
                });
                db.ObjetivosSocios.Add(new ObjetivoSocio
                {
                    SocioId = socio.Id, Tipo = TipoObjetivo.PesoCorporal, Valor = 78m, ValorInicial = 82m, FechaInicio = alcanzada ?? inicioObj
                });
                db.ObjetivosSocios.Add(new ObjetivoSocio { SocioId = socio.Id, Tipo = TipoObjetivo.DiasPorSemana, Valor = 3m, FechaInicio = inicioObj });
            }
            else
            {
                db.ObjetivosSocios.Add(new ObjetivoSocio
                {
                    SocioId = socio.Id, Tipo = TipoObjetivo.PesoCorporal, Valor = Math.Round(pesoInicial + (bajar ? -9 : 5), 0),
                    ValorInicial = pesoInicial, FechaInicio = inicioObj
                });
                if (rnd.NextDouble() < 0.6)
                    db.ObjetivosSocios.Add(new ObjetivoSocio
                    {
                        SocioId = socio.Id, Tipo = TipoObjetivo.DiasPorSemana, Valor = d.Perfil == Perfil.Constante ? 3 : 2, FechaInicio = inicioObj
                    });
            }
        }
        await db.SaveChangesAsync();

        // ---------- Aptos físicos ----------
        foreach (var (d, socio, _) in socios.Where(s => s.Def.Perfil is not (Perfil.Baja or Perfil.Inactivo)))
        {
            if (d.Email == "nicolas@gym.local") continue; // recién llegado: todavía no lo trajo
            var pendiente = d.Email == "tomas@gym.local";
            var vence = d.Email == "agustina@gym.local" ? hoy.AddDays(10) : hoy.AddDays(rnd.Next(40, 330));
            var subido = DateOnly.FromDateTime(reloj.ALocal(socio.FechaInscripcion));
            var archivo = await almacenamiento.GuardarAsync("certificados", socio.Id, PdfCertificado($"{d.Nombre} {d.Apellido}", vence), "pdf");
            db.CertificadosAptitud.Add(new CertificadoAptitud
            {
                SocioId = socio.Id, Vencimiento = vence, Archivo = archivo, ContentType = Archivos.ContentTypePdf,
                Estado = pendiente ? EstadoCertificado.Pendiente : EstadoCertificado.Aprobado,
                FechaSubida = pendiente ? ahoraUtc.AddHours(-3) : Momento(subido, 11, 0),
                SubidoPorId = pendiente ? socio.UsuarioId : adminId ?? socio.UsuarioId,
                FechaRevision = pendiente ? null : Momento(subido, 11, 5), RevisadoPorId = pendiente ? null : adminId
            });
            if (!pendiente) socio.AptoFisicoVencimiento = vence;
        }
        await db.SaveChangesAsync();

        // ---------- Gastos ----------
        var categorias = await db.CategoriasGasto.ToDictionaryAsync(c => c.Nombre, c => c.Id);
        for (var k = 11; k >= 0; k--)
        {
            var mes = new DateOnly(hoy.Year, hoy.Month, 1).AddMonths(-k);
            var actual = k == 0;
            void Cargar(int dia, string categoria, string descripcion, decimal importe, MedioPago medio, string? proveedor, bool fijo)
            {
                var fecha = mes.AddDays(dia - 1);
                if (fecha > hoy) return;
                db.Gastos.Add(new Gasto
                {
                    Fecha = fecha, CategoriaId = categorias[categoria], Descripcion = descripcion, Importe = importe, MedioPago = medio,
                    Proveedor = proveedor, EsFijo = fijo, RegistradoPorId = adminId, FechaRegistro = Momento(fecha, 12, 0)
                });
            }
            var inflacion = 1m + 0.02m * (11 - k); // los precios suben un poco cada mes
            Cargar(2, "Alquiler", "Alquiler del local", R1000(290000 * inflacion), MedioPago.Transferencia, "Inmobiliaria Centro", true);
            Cargar(3, "Limpieza", "Servicio de limpieza", R1000(38000 * inflacion), MedioPago.Transferencia, "Limpieza Brillo", true);
            Cargar(5, "Sueldos", "Honorarios Carla Méndez", R1000(125000 * inflacion), MedioPago.Transferencia, null, true);
            Cargar(5, "Sueldos", "Honorarios Martín Ríos", R1000(125000 * inflacion), MedioPago.Transferencia, null, true);
            Cargar(5, "Sueldos", "Honorarios Sofía Herrera", R1000(100000 * inflacion), MedioPago.Transferencia, null, true);
            // El internet del mes en curso queda sin cargar: así la pantalla de Gastos lo propone.
            if (!actual) Cargar(8, "Servicios", "Internet", 22000, MedioPago.Tarjeta, "Telecentro", true);
            Cargar(12, "Servicios", "Luz", R1000((70000 + rnd.Next(0, 35000)) * inflacion), MedioPago.MercadoPago, "Edenor", false);
            Cargar(15, "Servicios", "Agua", 18000, MedioPago.MercadoPago, "AySA", true);
            Cargar(20, "Impuestos", "Monotributo e ingresos brutos", R1000(48000 * inflacion), MedioPago.Transferencia, null, true);
            if (k % 2 == 0) Cargar(10, "Marketing", "Publicidad en Instagram", 35000, MedioPago.Tarjeta, "Meta", false);
            if (k is 8 or 5 or 2) Cargar(18, "Mantenimiento", k == 5 ? "Cambio de cables de poleas" : "Service de cintas", k == 5 ? 48000 : 55000, MedioPago.Efectivo, "Fitness Service", false);
            if (k == 3) Cargar(22, "Equipamiento", "Mancuernas hexagonales (par 2 a 30 kg)", 420000, MedioPago.Tarjeta, "Deportes Sur", false);
            if (k == 1) Cargar(7, "Otros", "Botellas y toallas para premios", 60000, MedioPago.Efectivo, null, false);
        }
        await db.SaveChangesAsync();

        // ---------- Equipamiento ----------
        await DemoEquipamiento.SembrarAsync(db, reloj, adminId);

        // ---------- Gamificación ----------
        db.Premios.AddRange(
            new Premio { Nombre = "Toalla del gimnasio", Descripcion = "Toalla de microfibra con el logo.", CostoPuntos = 250, Stock = 15 },
            new Premio { Nombre = "Botella deportiva", Descripcion = "Botella de 750 ml.", CostoPuntos = 300, Stock = 20 },
            new Premio { Nombre = "10% en la próxima cuota", Descripcion = "Se aplica al cargar tu próxima cuota.", CostoPuntos = 500 },
            new Premio { Nombre = "Remera del gimnasio", Descripcion = "Remera dry-fit. Elegís el talle al retirarla.", CostoPuntos = 600, Stock = 10 },
            new Premio { Nombre = "Clase personalizada", Descripcion = "Una hora con tu profe, para revisar técnica y objetivos.", CostoPuntos = 800 });
        var inicioMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var finMes = inicioMes.AddMonths(1).AddDays(-1);
        db.Desafios.AddRange(
            new Desafio
            {
                Nombre = $"{Mes(inicioMes.AddMonths(-1))} a full", Descripcion = "Vení 12 días durante el mes.",
                Tipo = TipoDesafio.Visitas, Meta = 12, FechaInicio = inicioMes.AddMonths(-1), FechaFin = inicioMes.AddDays(-1), PuntosPremio = 100,
                FechaCreacion = Momento(inicioMes.AddMonths(-1), 9, 0)
            },
            new Desafio
            {
                Nombre = $"{Mes(inicioMes)} activo", Descripcion = "Vení 12 días este mes y sumá 100 puntos extra.",
                Tipo = TipoDesafio.Visitas, Meta = 12, FechaInicio = inicioMes, FechaFin = finMes, PuntosPremio = 100,
                FechaCreacion = Momento(inicioMes, 9, 0)
            },
            new Desafio
            {
                Nombre = "Seguí tu rutina", Descripcion = "Registrá 8 entrenamientos de tu rutina este mes.",
                Tipo = TipoDesafio.Entrenamientos, Meta = 8, FechaInicio = inicioMes, FechaFin = finMes, PuntosPremio = 80,
                FechaCreacion = Momento(inicioMes, 9, 0)
            });
        await db.SaveChangesAsync();

        var gamificacion = sp.GetRequiredService<IGamificacionService>();
        await gamificacion.ProcesarTodosAsync();

        // Algunos canjes: uno entregado y dos pendientes de entregar.
        var premios = await db.Premios.ToDictionaryAsync(p => p.Nombre);
        async Task Canjear(string email, string premio, bool entregado, int diasAtras)
        {
            var socio = socios.First(s => s.Def.Email == email).Socio;
            var p = premios[premio];
            var saldo = await db.MovimientosPuntos.Where(m => m.SocioId == socio.Id).SumAsync(m => (int?)m.Puntos) ?? 0;
            if (saldo < p.CostoPuntos) return;
            var fecha = hoy.AddDays(-diasAtras);
            var canje = new Canje
            {
                SocioId = socio.Id, PremioId = p.Id, Puntos = p.CostoPuntos, FechaSolicitud = Momento(fecha, 19, 0),
                Estado = entregado ? EstadoCanje.Entregado : EstadoCanje.Pendiente,
                FechaResolucion = entregado ? Momento(fecha.AddDays(1), 10, 0) : null, ResueltoPorId = entregado ? adminId : null
            };
            if (p.Stock is not null) p.Stock--;
            db.Canjes.Add(canje);
            await db.SaveChangesAsync();
            db.MovimientosPuntos.Add(new MovimientoPuntos
            {
                SocioId = socio.Id, Fecha = fecha, Puntos = -p.CostoPuntos, Tipo = TipoMovimientoPuntos.Canje,
                Descripcion = $"Canje: {p.Nombre}", Clave = $"canje:{canje.Id}", FechaRegistro = canje.FechaSolicitud
            });
            await db.SaveChangesAsync();
        }
        await Canjear("socio@gym.local", "Botella deportiva", true, 20);
        await Canjear("socio@gym.local", "Toalla del gimnasio", false, 1);
        await Canjear("agustina@gym.local", "Remera del gimnasio", false, 2);

        // Las alertas del día (resúmenes del admin, avisos a socios y profes).
        await sp.GetRequiredService<IAlertasService>().EjecutarAsync(manual: false);
        logger.LogInformation("Datos de demo cargados.");
    }

    // ---------- Ayudas ----------

    private static async Task<ApplicationUser> CrearUsuarioAsync(UserManager<ApplicationUser> userManager, string email, string password, string rol)
    {
        var usuario = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var resultado = await userManager.CreateAsync(usuario, password);
        if (!resultado.Succeeded)
            throw new InvalidOperationException($"No se pudo crear {email}: {string.Join(" ", resultado.Errors.Select(e => e.Description))}");
        await userManager.AddToRoleAsync(usuario, rol);
        return usuario;
    }

    /// <summary>Redondea un peso a lo que hay en la sala: de a 0,5 kg hasta 20 kg, de a 2,5 kg después.</summary>
    private static decimal R(decimal kg) => kg <= 20 ? Math.Max(1, Math.Round(kg * 2) / 2) : Math.Round(kg / 2.5m) * 2.5m;

    private static decimal R1000(decimal importe) => Math.Round(importe / 1000) * 1000;

    private static string Telefono(Random rnd) => $"11 {rnd.Next(4000, 7000)}-{rnd.Next(1000, 9999)}";

    private static string Mes(DateOnly d)
    {
        var nombre = d.ToString("MMMM", new CultureInfo("es-AR"));
        return char.ToUpper(nombre[0]) + nombre[1..];
    }

    private static string SinAcentos(string texto)
    {
        var sb = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Un PDF mínimo de una página, para que el certificado de demo se pueda abrir.</summary>
    private static byte[] PdfCertificado(string nombre, DateOnly vence)
    {
        var texto = $"Certificado de aptitud fisica - {SinAcentos(nombre)} - Vence el {vence:dd/MM/yyyy} (datos de demo)";
        var contenido = $"BT /F1 14 Tf 50 780 Td ({texto}) Tj ET";
        string[] objetos =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {contenido.Length} >>\nstream\n{contenido}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        ];
        var sb = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objetos.Length; i++)
        {
            offsets.Add(sb.Length);
            sb.Append($"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }
        var xref = sb.Length;
        sb.Append($"xref\n0 {objetos.Length + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objetos.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

}
