import { useState, type FormEvent } from 'react'
import { gastosApi } from '../../api/negocio'
import type { CategoriaGasto, Gasto, GastoFijoPropuesto, MedioPago } from '../../api/tipos'
import { Alerta, Campo, Modal } from '../../components/ui'
import { fecha, hoyISO, mediosPago, pesos, textoMedio } from '../../utils/formato'
import { useEnvio } from '../../utils/useEnvio'

/** Alta y edición de un gasto, con el comprobante opcional. */
export function GastoModal({
  gasto,
  categorias,
  onCerrar,
  onListo,
}: {
  gasto: Gasto | null
  categorias: CategoriaGasto[]
  onCerrar: () => void
  onListo: () => void
}) {
  const [fechaGasto, setFecha] = useState(gasto?.fecha ?? hoyISO())
  const [categoriaId, setCategoriaId] = useState<number | ''>(gasto?.categoriaId ?? '')
  const [descripcion, setDescripcion] = useState(gasto?.descripcion ?? '')
  const [importe, setImporte] = useState(gasto ? String(gasto.importe) : '')
  const [medio, setMedio] = useState<MedioPago>(gasto?.medioPago ?? 'Transferencia')
  const [proveedor, setProveedor] = useState(gasto?.proveedor ?? '')
  const [esFijo, setEsFijo] = useState(gasto?.esFijo ?? false)
  const [archivo, setArchivo] = useState<File | null>(null)
  const { error, enviando, ejecutar } = useEnvio()

  // Las desactivadas no se ofrecen, salvo la que ya tiene el gasto.
  const opciones = categorias.filter((c) => c.activa || c.id === gasto?.categoriaId)

  function enviar(e: FormEvent) {
    e.preventDefault()
    if (!categoriaId) return
    ejecutar(async () => {
      const datos = { fecha: fechaGasto, categoriaId, descripcion, importe: Number(importe), medioPago: medio, proveedor: proveedor || null, esFijo }
      const guardado = gasto ? await gastosApi.editar(gasto.id, datos) : await gastosApi.crear(datos)
      if (archivo) await gastosApi.subirComprobante(guardado.id, archivo)
      onListo()
    })
  }

  return (
    <Modal titulo={gasto ? 'Editar gasto' : 'Nuevo gasto'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <div className="grilla-form">
          <Campo label="Fecha *">
            <input type="date" required value={fechaGasto} onChange={(e) => setFecha(e.target.value)} />
          </Campo>
          <Campo label="Importe *">
            <input type="number" required min={0.01} step="0.01" inputMode="decimal" value={importe} onChange={(e) => setImporte(e.target.value)} />
          </Campo>
        </div>
        <Campo label="Categoría *">
          <select required value={categoriaId} onChange={(e) => setCategoriaId(e.target.value ? Number(e.target.value) : '')}>
            <option value="">Elegí una categoría…</option>
            {opciones.map((c) => (
              <option key={c.id} value={c.id}>
                {c.nombre}
              </option>
            ))}
          </select>
        </Campo>
        <Campo label="Descripción *">
          <input required maxLength={200} value={descripcion} onChange={(e) => setDescripcion(e.target.value)} placeholder="Por ejemplo, Alquiler del local" />
        </Campo>
        <div className="grilla-form">
          <Campo label="Medio de pago *">
            <select value={medio} onChange={(e) => setMedio(e.target.value as MedioPago)}>
              {mediosPago.map((m) => (
                <option key={m} value={m}>
                  {textoMedio[m]}
                </option>
              ))}
            </select>
          </Campo>
          <Campo label="Proveedor">
            <input maxLength={120} value={proveedor} onChange={(e) => setProveedor(e.target.value)} />
          </Campo>
        </div>
        <label className="check">
          <input type="checkbox" checked={esFijo} onChange={(e) => setEsFijo(e.target.checked)} />
          Gasto fijo mensual <span className="texto-suave">(el mes que viene se propone cargarlo de nuevo)</span>
        </label>
        <Campo label={gasto?.tieneComprobante ? 'Reemplazar comprobante' : 'Comprobante'} ayuda="PDF o foto, opcional. Se guarda privado.">
          <input type="file" accept="application/pdf,image/*" onChange={(e) => setArchivo(e.target.files?.[0] ?? null)} />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando || !categoriaId}>
            {enviando ? 'Guardando…' : 'Guardar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

export function AnularGastoModal({ gasto, onCerrar, onListo }: { gasto: Gasto; onCerrar: () => void; onListo: () => void }) {
  const [motivo, setMotivo] = useState('')
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await gastosApi.anular(gasto.id, motivo)
      onListo()
    })
  }

  return (
    <Modal titulo="Anular gasto" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p>
          {gasto.descripcion} · {pesos(gasto.importe)} · {fecha(gasto.fecha)}
        </p>
        <p className="texto-suave">El gasto no se borra: queda anulado, deja de sumar y el cambio queda en el historial.</p>
        <Campo label="Motivo *">
          <input required maxLength={300} value={motivo} onChange={(e) => setMotivo(e.target.value)} placeholder="Por ejemplo, cargado dos veces" />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-peligro" disabled={enviando || !motivo.trim()}>
            {enviando ? 'Anulando…' : 'Anular'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

/** Revisión de los gastos fijos del mes anterior antes de cargarlos en este mes. */
export function GastosFijosModal({
  anio,
  mes,
  propuestos,
  onCerrar,
  onListo,
}: {
  anio: number
  mes: number
  propuestos: GastoFijoPropuesto[]
  onCerrar: () => void
  onListo: () => void
}) {
  const [filas, setFilas] = useState(() =>
    propuestos.map((p) => ({ ...p, elegido: true, fecha: p.fechaPropuesta, importe: String(p.importeAnterior) })),
  )
  const { error, enviando, ejecutar } = useEnvio()
  const elegidos = filas.filter((f) => f.elegido)
  const total = elegidos.reduce((s, f) => s + (Number(f.importe) || 0), 0)

  const cambiar = (origenId: number, cambio: Partial<(typeof filas)[number]>) =>
    setFilas((fs) => fs.map((f) => (f.origenId === origenId ? { ...f, ...cambio } : f)))

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await gastosApi.cargarFijos(anio, mes, elegidos.map((f) => ({ origenId: f.origenId, fecha: f.fecha, importe: Number(f.importe) })))
      onListo()
    })
  }

  return (
    <Modal titulo="Cargar gastos fijos del mes" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p className="texto-suave">Son los gastos fijos del mes anterior. Revisá la fecha y el importe (por ejemplo, si aumentó el alquiler) y destildá los que no correspondan.</p>
        <ul className="lista-fijos">
          {filas.map((f) => (
            <li key={f.origenId} className={f.elegido ? '' : 'apagado'}>
              <label className="check">
                <input type="checkbox" checked={f.elegido} onChange={(e) => cambiar(f.origenId, { elegido: e.target.checked })} />
                <span>
                  <strong>{f.descripcion}</strong>
                  <span className="texto-suave">
                    {' '}
                    · {f.categoria} · el mes pasado {pesos(f.importeAnterior)} el {fecha(f.fechaAnterior)}
                  </span>
                </span>
              </label>
              <div className="fijo-campos">
                <input type="date" aria-label={`Fecha de ${f.descripcion}`} value={f.fecha} disabled={!f.elegido} required onChange={(e) => cambiar(f.origenId, { fecha: e.target.value })} />
                <input
                  type="number"
                  aria-label={`Importe de ${f.descripcion}`}
                  min={0.01}
                  step="0.01"
                  inputMode="decimal"
                  value={f.importe}
                  disabled={!f.elegido}
                  required
                  onChange={(e) => cambiar(f.origenId, { importe: e.target.value })}
                />
              </div>
            </li>
          ))}
        </ul>
        <div className="acciones-form">
          <span className="texto-suave total-fijos">
            {elegidos.length} {elegidos.length === 1 ? 'gasto' : 'gastos'} · {pesos(total)}
          </span>
          <button type="button" className="btn" onClick={onCerrar}>
            Ahora no
          </button>
          <button className="btn btn-primario" disabled={enviando || elegidos.length === 0}>
            {enviando ? 'Cargando…' : 'Cargar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
