import { Check, Flame, Gift, Lock } from 'lucide-react'
import { createElement, useState } from 'react'
import { useSearchParams } from 'react-router'
import { misLogrosApi } from '../../api/gamificacion'
import type { Canje, DesafioSocio, MedallaProgreso, Premio } from '../../api/tipos'
import { useVersion } from '../../auth/useAuth'
import { Alerta, Badge, Cargando, Modal, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import { fecha, fechaHora } from '../../utils/formato'
import {
  iconoMedalla,
  iconoMovimiento,
  puntosTexto,
  textoEstadoDesafio,
  textoTipoDesafio,
  tonoEstadoCanje,
  unidad,
  unidadMedalla,
} from '../../utils/gamificacion'
import { useCarga } from '../../utils/useCarga'
import { useEnvio } from '../../utils/useEnvio'

const pestanias = [
  ['medallas', 'Medallas'],
  ['ranking', 'Ranking'],
  ['desafios', 'Desafíos'],
  ['premios', 'Premios'],
  ['puntos', 'Puntos'],
] as const
type Pestania = (typeof pestanias)[number][0]

export function Logros() {
  const { usaRutinas } = useVersion()
  const [params, setParams] = useSearchParams()
  const tab = (pestanias.find(([k]) => k === params.get('tab'))?.[0] ?? 'medallas') as Pestania
  const resumen = useCarga(() => misLogrosApi.resumen(), [])
  const r = resumen.datos

  return (
    <>
      <PageHeader
        titulo="Logros"
        subtitulo={`Sumás puntos por cada día que venís${usaRutinas ? ', por registrar tu rutina' : ''} y por las medallas y desafíos`}
      />
      {r && (
        <div className="logros-cabecera">
          <div>
            <span className="puntos-valor">{r.saldo.toLocaleString('es-AR')}</span>
            <span className="texto-suave chico">puntos para canjear</span>
          </div>
          <div>
            <span className="puntos-valor">
              <Flame size={20} aria-hidden className={r.racha.actual > 0 ? 'icono-racha on' : 'icono-racha'} /> {r.racha.actual}
            </span>
            <span className="texto-suave chico">
              {r.racha.actual === 1 ? 'semana seguida' : 'semanas seguidas'} · tu mejor: {r.racha.mejor}
            </span>
          </div>
          <div>
            <span className="puntos-valor">{r.medallasGanadas}</span>
            <span className="texto-suave chico">{r.medallasGanadas === 1 ? 'medalla ganada' : 'medallas ganadas'}</span>
          </div>
          <p className="texto-suave chico logros-racha-ayuda">
            La racha suma cada semana (de lunes a domingo) en la que venís {unidad(r.racha.metaDias, ['día', 'días'])}
            {r.racha.metaPropia ? ', tu meta' : ''}. Esta semana llevás {r.racha.diasEstaSemana}.
            {!r.racha.metaPropia && ' Podés cambiar la meta en tus objetivos, en el inicio.'}
          </p>
        </div>
      )}
      <div className="pestanias" role="tablist">
        {pestanias.map(([k, texto]) => (
          <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'activa' : ''} onClick={() => setParams(k === 'medallas' ? {} : { tab: k }, { replace: true })}>
            {texto}
          </button>
        ))}
      </div>
      {tab === 'medallas' && <Medallas />}
      {tab === 'ranking' && <RankingSocio />}
      {tab === 'desafios' && <Desafios />}
      {tab === 'premios' && <Premios onCambioSaldo={resumen.recargar} />}
      {tab === 'puntos' && <Movimientos />}
    </>
  )
}

function Medallas() {
  const { datos, error, cargando } = useCarga(() => misLogrosApi.medallas(), [])
  if (cargando && !datos) return <Cargando />
  if (error) return <Alerta>{error}</Alerta>
  const lista = datos ?? []
  const ganadas = lista.filter((m) => m.veces > 0)
  const faltan = lista.filter((m) => m.veces === 0)
  return (
    <>
      {ganadas.length > 0 && (
        <Tarjeta titulo={`Ganadas (${ganadas.length})`}>
          <ul className="grilla-medallas">
            {ganadas.map((m) => (
              <MedallaItem key={m.id} m={m} />
            ))}
          </ul>
        </Tarjeta>
      )}
      <Tarjeta titulo="Por ganar" subtitulo={faltan.length === 0 ? undefined : 'Con lo que llevás hasta hoy'}>
        {faltan.length === 0 ? (
          <Vacio>¡Ganaste todas las medallas! Las de días en un mes se pueden volver a ganar cada mes.</Vacio>
        ) : (
          <ul className="grilla-medallas">
            {faltan.map((m) => (
              <MedallaItem key={m.id} m={m} />
            ))}
          </ul>
        )}
      </Tarjeta>
    </>
  )
}

function MedallaItem({ m }: { m: MedallaProgreso }) {
  const ganada = m.veces > 0
  const mensual = m.tipo === 'AsistenciasMes'
  const pct = Math.round((m.progreso / m.umbral) * 100)
  return (
    <li className={`medalla ${ganada ? 'ganada' : ''}`}>
      <span className="medalla-icono" aria-hidden>
        {ganada ? createElement(iconoMedalla[m.tipo], { size: 26 }) : <Lock size={22} />}
      </span>
      <div className="medalla-texto">
        <strong>{m.nombre}</strong>
        <span className="texto-suave chico">{m.descripcion}</span>
        {ganada && (
          <span className="chico">
            {mensual && m.veces > 1 ? `Ganada ${m.veces} veces · la última el ${fecha(m.ganada!)}` : `Ganada el ${fecha(m.ganada!)}`}
          </span>
        )}
        {(!ganada || mensual) && m.progreso < m.umbral && (
          <>
            <div className="barra-progreso" role="progressbar" aria-label={`Avance hacia ${m.nombre}`} aria-valuemin={0} aria-valuemax={m.umbral} aria-valuenow={m.progreso}>
              <span style={{ width: `${pct}%` }} />
            </div>
            <span className="texto-suave chico">
              {mensual ? 'Este mes: ' : ''}
              {m.progreso} de {unidad(m.umbral, unidadMedalla[m.tipo])}
            </span>
          </>
        )}
        {m.puntos > 0 && <span className="texto-suave chico">+{puntosTexto(m.puntos)}</span>}
      </div>
    </li>
  )
}

const mesActual = () => {
  const d = new Date()
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`
}

function RankingSocio() {
  const [esteMes] = useState(mesActual)
  const [mes, setMes] = useState(esteMes)
  const { datos, error, cargando, setDatos } = useCarga(() => misLogrosApi.ranking(mes), [mes])
  const { error: errorCambio, enviando, ejecutar } = useEnvio()

  function cambiar(ocultar: boolean) {
    ejecutar(async () => setDatos(await misLogrosApi.participar(ocultar)))
  }

  return (
    <Tarjeta
      titulo="Ranking del mes"
      subtitulo="Puntos ganados en el mes. Los canjes no restan."
      acciones={<input type="month" value={mes} max={esteMes} onChange={(e) => setMes(e.target.value || esteMes)} aria-label="Mes del ranking" />}
    >
      <Alerta>{error ?? errorCambio}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && (
        <>
          {datos.filas.length === 0 ? (
            <Vacio>Todavía nadie sumó puntos este mes.</Vacio>
          ) : (
            <ol className="ranking">
              {datos.filas.map((f) => (
                <li key={`${f.puesto}-${f.nombre}`} className={f.esVos ? 'vos' : ''}>
                  <span className={`ranking-puesto puesto-${f.puesto}`}>{f.puesto}</span>
                  <span className="ranking-nombre">
                    {f.nombre}
                    {f.esVos && <span className="texto-suave"> (vos)</span>}
                  </span>
                  <span className="ranking-puntos">{f.puntos.toLocaleString('es-AR')}</span>
                </li>
              ))}
              {datos.yo && !datos.filas.some((f) => f.esVos) && (
                <li className="vos ranking-separado">
                  <span className="ranking-puesto">{datos.yo.puesto}</span>
                  <span className="ranking-nombre">
                    {datos.yo.nombre} <span className="texto-suave">(vos)</span>
                  </span>
                  <span className="ranking-puntos">{datos.yo.puntos.toLocaleString('es-AR')}</span>
                </li>
              )}
            </ol>
          )}
          {!datos.oculto && !datos.yo && datos.filas.length > 0 && <p className="texto-suave chico">Todavía no sumaste puntos este mes.</p>}
          <label className="check ranking-check">
            <input type="checkbox" checked={!datos.oculto} disabled={enviando} onChange={(e) => cambiar(!e.target.checked)} />
            Aparecer en el ranking <span className="texto-suave">(con tu nombre y la inicial del apellido)</span>
          </label>
        </>
      )}
    </Tarjeta>
  )
}

function Desafios() {
  const { datos, error, cargando } = useCarga(() => misLogrosApi.desafios(), [])
  if (cargando && !datos) return <Cargando />
  if (error) return <Alerta>{error}</Alerta>
  if (!datos?.length) return <Vacio>Por ahora no hay desafíos. ¡Atento, que el gimnasio va sumando!</Vacio>
  return (
    <div className="lista-desafios">
      {datos.map((d) => (
        <DesafioItem key={d.id} d={d} />
      ))}
    </div>
  )
}

function DesafioItem({ d }: { d: DesafioSocio }) {
  const pct = Math.round((d.progreso / d.meta) * 100)
  const unidadTexto = textoTipoDesafio[d.tipo]
  return (
    <Tarjeta className={`desafio ${d.cumplido ? 'cumplido' : ''}`}>
      <div className="fila-entre">
        <strong>{d.nombre}</strong>
        {d.cumplido ? <Badge tono="ok">Cumplido</Badge> : <Badge tono={d.estado === 'EnCurso' ? 'info' : 'neutro'}>{textoEstadoDesafio[d.estado]}</Badge>}
      </div>
      {d.descripcion && <p className="texto-suave">{d.descripcion}</p>}
      <div className="barra-progreso" role="progressbar" aria-label={`Avance en ${d.nombre}`} aria-valuemin={0} aria-valuemax={d.meta} aria-valuenow={d.progreso}>
        <span style={{ width: `${pct}%` }} />
      </div>
      <p className="texto-suave chico">
        {d.cumplido
          ? `Lo cumpliste el ${fecha(d.cumplido)} y sumaste ${puntosTexto(d.puntosPremio)}.`
          : d.estado === 'Proximo'
            ? `Empieza el ${fecha(d.fechaInicio)}. Meta: ${unidad(d.meta, unidadTexto)}. Premio: ${puntosTexto(d.puntosPremio)}.`
            : `${d.progreso} de ${unidad(d.meta, unidadTexto)} · del ${fecha(d.fechaInicio)} al ${fecha(d.fechaFin)} · premio: ${puntosTexto(d.puntosPremio)}`}
        {d.tipo === 'Entrenamientos' && !d.cumplido && ' Cuentan los entrenamientos registrados los días que viniste.'}
      </p>
    </Tarjeta>
  )
}

function Premios({ onCambioSaldo }: { onCambioSaldo: () => void }) {
  const premios = useCarga(() => misLogrosApi.premios(), [])
  const canjes = useCarga(() => misLogrosApi.canjes(), [])
  const [elegido, setElegido] = useState<Premio | null>(null)
  const { error, enviando, ejecutar } = useEnvio()
  const saldo = premios.datos?.saldo ?? 0

  function recargar() {
    premios.recargar()
    canjes.recargar()
    onCambioSaldo()
  }

  function cancelar(c: Canje) {
    if (!window.confirm(`¿Cancelar el pedido de ${c.premio}? Te devolvemos ${puntosTexto(c.puntos)}.`)) return
    ejecutar(async () => {
      await misLogrosApi.cancelarCanje(c.id)
      recargar()
    })
  }

  return (
    <>
      <Alerta>{premios.error ?? canjes.error ?? error}</Alerta>
      {premios.cargando && !premios.datos && <Cargando />}
      {premios.datos && (
        <Tarjeta titulo="Premios" subtitulo={`Tenés ${puntosTexto(saldo)} para canjear. El premio lo retirás en recepción.`}>
          {premios.datos.premios.length === 0 ? (
            <Vacio>Todavía no hay premios cargados.</Vacio>
          ) : (
            <ul className="grilla-premios">
              {premios.datos.premios.map((p) => {
                const agotado = p.stock === 0
                const falta = p.costoPuntos - saldo
                return (
                  <li key={p.id} className="premio">
                    <Gift size={22} aria-hidden className="premio-icono" />
                    <div className="premio-texto">
                      <strong>{p.nombre}</strong>
                      {p.descripcion && <span className="texto-suave chico">{p.descripcion}</span>}
                      <span className="premio-costo">{puntosTexto(p.costoPuntos)}</span>
                      {p.stock !== null && p.stock > 0 && p.stock <= 5 && <span className="texto-suave chico">Quedan {p.stock}</span>}
                    </div>
                    <button className="btn btn-chico btn-primario" disabled={agotado || falta > 0 || enviando} onClick={() => setElegido(p)}>
                      {agotado ? 'Agotado' : falta > 0 ? `Te faltan ${falta}` : 'Canjear'}
                    </button>
                  </li>
                )
              })}
            </ul>
          )}
        </Tarjeta>
      )}
      {canjes.datos && canjes.datos.length > 0 && (
        <Tarjeta titulo="Mis canjes">
          <ul className="lista-simple">
            {canjes.datos.map((c) => (
              <li key={c.id}>
                <div>
                  <strong>{c.premio}</strong> <Badge tono={tonoEstadoCanje[c.estado]}>{c.estado}</Badge>
                  <div className="texto-suave chico">
                    Pedido el {fechaHora(c.fechaSolicitud)} · {puntosTexto(c.puntos)}
                    {c.estado === 'Pendiente' && ' · Retiralo en recepción.'}
                    {c.estado === 'Cancelado' && c.motivoCancelacion && ` · ${c.motivoCancelacion}`}
                  </div>
                </div>
                {c.estado === 'Pendiente' && (
                  <button className="btn btn-chico" onClick={() => cancelar(c)} disabled={enviando}>
                    Cancelar
                  </button>
                )}
              </li>
            ))}
          </ul>
        </Tarjeta>
      )}
      {elegido && (
        <ConfirmarCanje
          premio={elegido}
          saldo={saldo}
          onCerrar={() => setElegido(null)}
          onListo={() => {
            setElegido(null)
            recargar()
          }}
        />
      )}
    </>
  )
}

function ConfirmarCanje({ premio, saldo, onCerrar, onListo }: { premio: Premio; saldo: number; onCerrar: () => void; onListo: () => void }) {
  const { error, enviando, ejecutar } = useEnvio()
  return (
    <Modal titulo="Canjear premio" onCerrar={onCerrar}>
      <Alerta>{error}</Alerta>
      <p>
        ¿Canjeás <strong>{premio.nombre}</strong> por {puntosTexto(premio.costoPuntos)}?
      </p>
      <p className="texto-suave">
        Te quedan {puntosTexto(saldo - premio.costoPuntos)}. Lo retirás en recepción; mientras no lo retires, podés cancelar el pedido y te devolvemos
        los puntos.
      </p>
      <div className="acciones-form">
        <button type="button" className="btn" onClick={onCerrar}>
          Volver
        </button>
        <button
          className="btn btn-primario"
          disabled={enviando}
          onClick={() =>
            ejecutar(async () => {
              await misLogrosApi.pedirCanje(premio.id)
              onListo()
            })
          }
        >
          <Check size={16} /> {enviando ? 'Pidiendo…' : 'Sí, canjear'}
        </button>
      </div>
    </Modal>
  )
}

function Movimientos() {
  const [pagina, setPagina] = useState(1)
  const { datos, error, cargando } = useCarga(() => misLogrosApi.movimientos(pagina), [pagina])
  if (cargando && !datos) return <Cargando />
  if (error) return <Alerta>{error}</Alerta>
  if (!datos?.items.length) return <Vacio>Todavía no sumaste puntos. ¡Cada día que venís suma!</Vacio>
  const paginas = Math.ceil(datos.total / datos.tamanioPagina)
  return (
    <Tarjeta titulo="Mis puntos" subtitulo="Lo que sumaste y lo que canjeaste">
      <ul className="lista-movimientos">
        {datos.items.map((m) => (
          <li key={m.id}>
            <span className="movimiento-icono" aria-hidden>
              {createElement(iconoMovimiento[m.tipo], { size: 16 })}
            </span>
            <span className="movimiento-texto">
              {m.descripcion}
              <span className="texto-suave chico"> · {fecha(m.fecha)}</span>
            </span>
            <span className={`movimiento-puntos ${m.puntos < 0 ? 'negativo' : ''}`}>
              {m.puntos > 0 ? '+' : ''}
              {m.puntos.toLocaleString('es-AR')}
            </span>
          </li>
        ))}
      </ul>
      {paginas > 1 && (
        <div className="paginacion">
          <button className="btn btn-chico" disabled={pagina === 1} onClick={() => setPagina(pagina - 1)}>
            Anterior
          </button>
          <span className="texto-suave chico">
            Página {pagina} de {paginas}
          </span>
          <button className="btn btn-chico" disabled={pagina >= paginas} onClick={() => setPagina(pagina + 1)}>
            Siguiente
          </button>
        </div>
      )}
    </Tarjeta>
  )
}
