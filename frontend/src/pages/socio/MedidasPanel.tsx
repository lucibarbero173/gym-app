import { Pencil, Plus, Trash2 } from 'lucide-react'
import { lazy, Suspense, useState, type FormEvent } from 'react'
import { miEvolucionApi } from '../../api/evolucion'
import type { CampoMedida, Evolucion, Medicion } from '../../api/tipos'
import { Alerta, Campo, Cargando, Modal, Tarjeta, Vacio } from '../../components/ui'
import { camposMedida, diferencia, fecha, fechaCorta, hoyISO, medida, nombreMes, textoCampo, unidadCampo } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'

const GraficoLinea = lazy(() => import('../../components/Graficos').then((m) => ({ default: m.GraficoLinea })))

/** Peso y medidas: gráfico por medida, comparación mes a mes y el historial de mediciones. */
export function MedidasPanel() {
  const { datos, error, cargando, recargar } = useCarga(() => miEvolucionApi.evolucion(), [])
  const [editando, setEditando] = useState<Medicion | 'nueva' | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)

  async function borrar(m: Medicion) {
    if (!confirm(`¿Borrar la medición del ${fecha(m.fecha)}?`)) return
    try {
      await miEvolucionApi.borrarMedicion(m.id)
      recargar()
    } catch (e) {
      setAviso(mensajeError(e))
    }
  }

  return (
    <>
      <div className="barra-acciones">
        <button className="btn btn-primario" onClick={() => setEditando('nueva')}>
          <Plus size={18} /> Cargar medición
        </button>
      </div>
      <Alerta>{error ?? aviso}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.mediciones.length === 0 && (
        <Tarjeta>
          <Vacio>Todavía no cargaste mediciones. Empezá con tu peso de hoy: con el tiempo vas a ver cómo cambia.</Vacio>
        </Tarjeta>
      )}
      {datos && datos.mediciones.length > 0 && (
        <>
          <Grafico evolucion={datos} />
          <ComparacionMensual evolucion={datos} />
          <Tarjeta titulo="Mediciones">
            <ul className="lista-mediciones">
              {[...datos.mediciones].reverse().map((m) => (
                <li key={m.id}>
                  <div>
                    <strong>{fecha(m.fecha)}</strong>
                    <span className="texto-suave chico">
                      {camposMedida
                        .filter((c) => m[c] !== null)
                        .map((c) => `${textoCampo[c]} ${medida(c, m[c])}`)
                        .join(' · ')}
                    </span>
                    {m.nota && <span className="texto-suave chico">“{m.nota}”</span>}
                  </div>
                  <span className="acciones">
                    <button className="btn btn-chico" onClick={() => setEditando(m)} aria-label={`Editar la medición del ${fecha(m.fecha)}`}>
                      <Pencil size={15} />
                    </button>
                    <button className="btn btn-chico" onClick={() => borrar(m)} aria-label={`Borrar la medición del ${fecha(m.fecha)}`}>
                      <Trash2 size={15} />
                    </button>
                  </span>
                </li>
              ))}
            </ul>
          </Tarjeta>
        </>
      )}
      {editando && (
        <MedicionModal
          medicion={editando === 'nueva' ? null : editando}
          onCerrar={() => setEditando(null)}
          onListo={() => {
            setEditando(null)
            setAviso(null)
            recargar()
          }}
        />
      )}
    </>
  )
}

function Grafico({ evolucion }: { evolucion: Evolucion }) {
  const disponibles = camposMedida.filter((c) => evolucion.mediciones.some((m) => m[c] !== null))
  const [elegido, setElegido] = useState<CampoMedida>(disponibles[0] ?? 'peso')
  const campo = disponibles.includes(elegido) ? elegido : disponibles[0]
  const puntos = evolucion.mediciones.filter((m) => m[campo] !== null)
  const primero = puntos[0]
  const ultimo = puntos.at(-1)!
  const cambio = ultimo[campo]! - primero[campo]!

  return (
    <Tarjeta titulo="Cómo vas">
      <div className="chips" role="group" aria-label="Medida a graficar">
        {disponibles.map((c) => (
          <button key={c} className={`chip ${c === campo ? 'on' : ''}`} aria-pressed={c === campo} onClick={() => setElegido(c)}>
            {textoCampo[c]}
          </button>
        ))}
      </div>
      <p className="resumen-medida">
        <strong>{medida(campo, ultimo[campo])}</strong>
        {puntos.length > 1 && (
          <span className="texto-suave">
            {' '}
            · {cambio === 0 ? 'sin cambios' : `${diferencia(cambio)} ${unidadCampo(campo)}`} desde el {fecha(primero.fecha)}
          </span>
        )}
      </p>
      {puntos.length > 1 ? (
        <Suspense fallback={<Cargando />}>
          <GraficoLinea
            datos={puntos.map((m) => ({ etiqueta: fechaCorta(m.fecha), valor: m[campo]! }))}
            columna={`${textoCampo[campo]} (${unidadCampo(campo)})`}
            formato={(v) => medida(campo, v)}
            eje="Fecha"
            decimales
          />
        </Suspense>
      ) : (
        <Vacio>Con una medición más vas a ver el gráfico.</Vacio>
      )}
    </Tarjeta>
  )
}

/** Último valor de cada medida en cada mes, con la diferencia respecto del mes anterior. */
function ComparacionMensual({ evolucion }: { evolucion: Evolucion }) {
  const meses = evolucion.meses
  if (meses.length < 2) return null
  const columnas = camposMedida.filter((c) => meses.some((m) => m[c] !== null))
  const filas = [...meses].reverse()

  return (
    <Tarjeta titulo="Mes a mes" subtitulo="El último valor de cada mes y cuánto cambió respecto del mes anterior">
      <div className="tabla-contenedor">
        <table className="tabla tabla-compacta">
          <thead>
            <tr>
              <th scope="col">Mes</th>
              {columnas.map((c) => (
                <th key={c} scope="col" className="numero">
                  {textoCampo[c]}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {filas.map((m, i) => {
              const anterior = filas[i + 1]
              return (
                <tr key={`${m.anio}-${m.mes}`}>
                  <th scope="row">{nombreMes(m.anio, m.mes)}</th>
                  {columnas.map((c) => {
                    const valor = m[c]
                    const previo = anterior?.[c] ?? null
                    return (
                      <td key={c} className="numero">
                        {valor === null ? '—' : medida(c, valor)}
                        {valor !== null && previo !== null && valor !== previo && (
                          <span className="dif">{diferencia(Math.round((valor - previo) * 10) / 10)}</span>
                        )}
                      </td>
                    )
                  })}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </Tarjeta>
  )
}

const aNumero = (s: string) => (s.trim() === '' ? null : Number(s.trim().replace(',', '.')))
const aTexto = (n: number | null) => (n === null ? '' : String(n).replace('.', ','))

function MedicionModal({ medicion, onCerrar, onListo }: { medicion: Medicion | null; onCerrar: () => void; onListo: () => void }) {
  const [dia, setDia] = useState(medicion?.fecha ?? hoyISO())
  const [valores, setValores] = useState<Record<CampoMedida, string>>(() =>
    Object.fromEntries(camposMedida.map((c) => [c, aTexto(medicion?.[c] ?? null)])) as Record<CampoMedida, string>,
  )
  const [nota, setNota] = useState(medicion?.nota ?? '')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function guardar(e: FormEvent) {
    e.preventDefault()
    const numeros = Object.fromEntries(camposMedida.map((c) => [c, aNumero(valores[c])])) as Record<CampoMedida, number | null>
    const invalido = camposMedida.find((c) => numeros[c] !== null && Number.isNaN(numeros[c]))
    if (invalido) return setError(`${textoCampo[invalido]}: escribí un número (por ejemplo 82,5).`)

    setGuardando(true)
    setError(null)
    try {
      const datos = { fecha: dia, ...numeros, nota: nota.trim() || null }
      if (medicion) await miEvolucionApi.editarMedicion(medicion.id, datos)
      else await miEvolucionApi.guardarMedicion(datos)
      onListo()
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setGuardando(false)
    }
  }

  return (
    <Modal titulo={medicion ? 'Editar medición' : 'Cargar medición'} onCerrar={onCerrar}>
      <form onSubmit={guardar}>
        <Campo label="Fecha" ayuda={medicion ? undefined : 'Si ya cargaste algo ese día, se reemplaza.'}>
          <input type="date" value={dia} max={hoyISO()} onChange={(e) => setDia(e.target.value)} required />
        </Campo>
        <p className="texto-suave chico">Completá solo lo que mediste. Medidas en centímetros, tomadas en el mismo lugar cada vez.</p>
        <div className="grilla-medidas">
          {camposMedida.map((c) => (
            <Campo key={c} label={`${textoCampo[c]} (${unidadCampo(c)})`}>
              <input
                type="text"
                inputMode="decimal"
                autoComplete="off"
                value={valores[c]}
                onChange={(e) => setValores((v) => ({ ...v, [c]: e.target.value }))}
              />
            </Campo>
          ))}
        </div>
        <Campo label="Nota (opcional)">
          <input value={nota} maxLength={300} onChange={(e) => setNota(e.target.value)} placeholder="Ej.: en ayunas" />
        </Campo>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={guardando}>
            {guardando ? 'Guardando…' : 'Guardar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
