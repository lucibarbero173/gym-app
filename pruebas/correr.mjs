// Corre todas las pruebas de punta a punta contra la API real, en una base aparte.
//   node pruebas/correr.mjs             resumen y fallas
//   node pruebas/correr.mjs --detalle   muestra también cada control
// Ver pruebas/README.md.
import { execFileSync, spawn, spawnSync } from 'node:child_process'
import { randomBytes } from 'node:crypto'
import { closeSync, existsSync, mkdtempSync, openSync, readdirSync, readFileSync, rmSync } from 'node:fs'
import { createServer } from 'node:net'
import { tmpdir } from 'node:os'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

// La base se borra en cada corrida: el nombre es fijo para que nunca pueda ser otra.
const BASE = 'gymapp_pruebas'
const aqui = dirname(fileURLToPath(import.meta.url))
const proyecto = join(aqui, '..', 'backend', 'GymApp.Api')
const detalle = process.argv.includes('--detalle')

function conexionDePruebas() {
  let origen = process.env.GYMAPP_PRUEBAS_CONEXION
  if (!origen) {
    const secretos = execFileSync('dotnet', ['user-secrets', 'list'], { cwd: proyecto, encoding: 'utf8' })
    origen = secretos.match(/^ConnectionStrings:Default = (.*)$/m)?.[1]
  }
  if (!origen) throw new Error('Falta ConnectionStrings:Default en user-secrets (o la variable GYMAPP_PRUEBAS_CONEXION).')
  const partes = origen
    .split(';')
    .map((p) => p.trim())
    .filter((p) => p && !/^(database|db|initial catalog)\s*=/i.test(p))
  return [...partes, `Database=${BASE}`].join(';')
}

function buscarPsql() {
  if (process.platform !== 'win32') return spawnSync('psql', ['--version']).status === 0 ? 'psql' : null
  if (spawnSync('psql', ['--version']).status === 0) return 'psql'
  const raiz = 'C:/Program Files/PostgreSQL'
  if (!existsSync(raiz)) return null
  return (
    readdirSync(raiz)
      .sort((a, b) => Number(b) - Number(a))
      .map((v) => `${raiz}/${v}/bin/psql.exe`)
      .find(existsSync) ?? null
  )
}

function variablesPsql(conexion) {
  const valor = (nombres) => conexion.match(new RegExp(`(?:^|;)\\s*(?:${nombres})\\s*=([^;]*)`, 'i'))?.[1]?.trim()
  return {
    PGHOST: valor('host|server') ?? 'localhost',
    PGPORT: valor('port') ?? '5432',
    PGUSER: valor('username|user id|user') ?? '',
    PGPASSWORD: valor('password') ?? '',
    PGDATABASE: BASE,
  }
}

const puertoLibre = () =>
  new Promise((listo, error) => {
    const s = createServer()
    s.once('error', error)
    s.listen(0, '127.0.0.1', () => {
      const { port } = s.address()
      s.close(() => listo(port))
    })
  })

const esperar = (ms) => new Promise((r) => setTimeout(r, ms))
// Identity pide minúsculas y números: se agregan por las dudas.
const clave = () => `P${randomBytes(9).toString('hex')}a1`

const temporal = mkdtempSync(join(tmpdir(), 'gymapp-pruebas-'))
const log = join(temporal, 'api.log')
let api = null
let logAbierto = null
let todoBien = false

function limpiar() {
  api?.kill()
  api = null
  if (logAbierto !== null) closeSync(logAbierto)
  logAbierto = null
}
process.on('SIGINT', () => {
  limpiar()
  process.exit(130)
})

try {
  const conexion = conexionDePruebas()
  const puerto = await puertoLibre()
  const url = `http://127.0.0.1:${puerto}`

  // Se compila en una carpeta aparte, así se puede correr con la API de desarrollo abierta.
  console.log('Compilando…')
  const salida = join(temporal, 'bin')
  const build = spawnSync('dotnet', ['build', proyecto, '-o', salida, '-v', 'q', '--nologo'], { encoding: 'utf8' })
  if (build.status !== 0) throw new Error(`No compila:\n${build.stdout}${build.stderr}`)

  const claveAdmin = clave()
  const claveDev = clave()
  logAbierto = openSync(log, 'w')
  console.log(`Levantando la API con la base ${BASE}…`)
  const levantar = async (conActividades, ...opciones) => {
    api = spawn('dotnet', [join(salida, 'GymApp.Api.dll'), '--urls', url, ...opciones], {
      cwd: proyecto,
      stdio: ['ignore', logAbierto, logAbierto],
      env: {
        ...process.env,
        Gimnasio__ConActividades: String(conActividades),
        ASPNETCORE_ENVIRONMENT: 'Development',
        ConnectionStrings__Default: conexion,
        Jwt__Key: randomBytes(48).toString('hex'),
        SeedAdmin__Email: 'admin@gym.local',
        SeedAdmin__Password: claveAdmin,
        SeedDev__Password: claveDev,
        // Sin cuenta de email: las pruebas nunca mandan un email de verdad.
        Email__Usuario: '',
        Email__Password: '',
        Almacenamiento__Ruta: join(temporal, 'archivos'),
        Seguridad__IntentosAuthPorMinuto: '1000',
      },
    })

    let lista = false
    for (let i = 0; i < 120 && !lista; i++) {
      if (api.exitCode !== null) throw new Error('La API se cerró al arrancar.')
      await esperar(500)
      lista = await fetch(url + '/api/auth/me').then((r) => r.status === 401, () => false)
    }
    if (!lista) throw new Error('La API no respondió a tiempo.')
  }
  await levantar(false, '--reset-db')

  const psql = buscarPsql()
  const env = {
    ...process.env,
    PRUEBAS_API: url + '/api',
    PRUEBAS_CLAVE_ADMIN: claveAdmin,
    PRUEBAS_CLAVE_DEV: claveDev,
    ...(psql ? { PRUEBAS_PSQL: psql, ...variablesPsql(conexion) } : {}),
  }

  // En orden: cada archivo parte de lo que dejaron los anteriores.
  let controles = 0
  let conFallas = 0
  for (const archivo of readdirSync(aqui).filter((f) => /^\d\d-.*\.mjs$/.test(f)).sort()) {
    // Desde acá, la misma base con la versión con actividades (como un gimnasio que se pasa).
    if (archivo.startsWith('09-')) {
      const cerrada = new Promise((r) => api.once('exit', r))
      api.kill()
      await cerrada
      await levantar(true)
    }
    const r = spawnSync(process.execPath, [join(aqui, archivo)], { env, encoding: 'utf8', timeout: 180_000 })
    const total = Number(r.stdout.match(/^TOTAL (\d+) controles/m)?.[1] ?? 0)
    controles += total
    const bien = r.status === 0 && total > 0
    if (!bien) conFallas++
    console.log(`${bien ? 'OK   ' : 'FALLA'} ${archivo} (${total} controles)`)
    const lineas = r.stdout.split('\n').filter((l) => (detalle ? l.trim() : /^(FALLA|OMITIDA)/.test(l)))
    for (const l of lineas) console.log('      ' + l)
    if (!bien && r.stderr) console.log(r.stderr)
  }

  // Un 500 es un error de la API aunque ninguna prueba lo haya mirado.
  const errores = readFileSync(log, 'utf8').split('\n').filter((l) => /^(fail|crit): (?!Microsoft\.EntityFrameworkCore\.Database\.Connection)/.test(l))
  if (errores.length) console.log(`FALLA la API registró ${errores.length} errores internos:\n      ${[...new Set(errores)].join('\n      ')}`)

  todoBien = conFallas === 0 && errores.length === 0 && controles > 0
  console.log(todoBien ? `\nTodo bien: ${controles} controles.` : '\nHay fallas.')
} catch (e) {
  console.error(`\n${e.message}`)
} finally {
  limpiar()
  await esperar(500)
  if (todoBien) rmSync(temporal, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 })
  else console.log(`El log de la API quedó en ${log}`)
}
process.exitCode = todoBien ? 0 : 1
