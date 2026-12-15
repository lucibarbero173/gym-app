import { useState, type FormEvent } from 'react'
import { equipamientoApi } from '../../api/equipamiento'
import type { CategoriaEquipo, Equipo, Falla, MedioPago, TareaMantenimiento } from '../../api/tipos'
import { Alerta, Campo, Modal } from '../../components/ui'
import { categoriasEquipo, textoCategoria } from '../../utils/equipamiento'
import { fecha, hoyISO, mediosPago, textoMedio } from '../../utils/formato'
import { mensajeError } from '../../utils/useCarga'
import { useEnvio } from '../../utils/useEnvio'

/** Suma días a una fecha yyyy-MM-dd (en UTC, para que no la corra el horario). */
function sumarDias(iso: string, dias: number): string {
  const d = new Date(`${iso}T00:00:00Z`)
  d.setUTCDate(d.getUTCDate() + dias)
  return d.toISOString().slice(0, 10)
}

function Acciones({ onCerrar, enviando, texto, deshabilitado = false, peligro = false }: { onCerrar: () => void; enviando: boolean; texto: string; deshabilitado?: boolean; peligro?: boolean }) {
  return (
    <div className="acciones-form">
      <button type="button" className="btn" onClick={onCerrar}>
        Cancelar
      </button>
      <button className={`btn ${peligro ? 'btn-peligro' : 'btn-primario'}`} disabled={enviando || deshabilitado}>
        {enviando ? 'Guardando…' : texto}
      </button>
    </div>
  )
}

function SelectorMedio({ medio, onCambio }: { medio: MedioPago; onCambio: (m: MedioPago) => void }) {
  return (
    <Campo label="Medio de pago *">
      <select value={medio} onChange={(e) => onCambio(e.target.value as MedioPago)}>
        {mediosPago.map((m) => (
          <option key={m} value={m}>
            {textoMedio[m]}
          </option>
        ))}
      </select>
    </Campo>
  )
}

/** Costo de una reparación o un mantenimiento: se carga solo en Gastos, salvo que se destilde. */
function useCosto() {
  const [costo, setCosto] = useState('')
  const [enGastos, setEnGastos] = useState(true)
  const [medio, setMedio] = useState<MedioPago>('Transferencia')
  const hayCosto = Number(costo) > 0
  const datos = { costo: hayCosto ? Number(costo) : null, cargarEnGastos: hayCosto && enGastos, medioPago: hayCosto && enGastos ? medio : null }
  const campos = (
    <>
      <Campo label="Costo" ayuda="Vacío si no costó nada (por ejemplo, lo cubrió la garantía).">
        <input type="number" min={0} step="0.01" inputMode="decimal" value={costo} onChange={(e) => setCosto(e.target.value)} />
      </Campo>
      {hayCosto && (
        <>
          <label className="check">
            <input type="checkbox" checked={enGastos} onChange={(e) => setEnGastos(e.target.checked)} />
            <span>
              Cargar en Gastos <span className="texto-suave">(destildalo si ya lo cargaste a mano)</span>
            </span>
          </label>
          {enGastos && <SelectorMedio medio={medio} onCambio={setMedio} />}
        </>
      )}
    </>
  )
  return { datos, campos }
}

/** Alta y edición de un equipo. */
export function EquipoModal({ equipo, onCerrar, onListo }: { equipo: Equipo | null; onCerrar: () => void; onListo: (id: number, aviso?: string) => void }) {
  const [nombre, setNombre] = useState(equipo?.nombre ?? '')
  const [categoria, setCategoria] = useState<CategoriaEquipo | ''>(equipo?.categoria ?? '')
  const [cantidad, setCantidad] = useState(String(equipo?.cantidad ?? 1))
  const [marca, setMarca] = useState(equipo?.marca ?? '')
  const [modelo, setModelo] = useState(equipo?.modelo ?? '')
  const [serie, setSerie] = useState(equipo?.numeroSerie ?? '')
  const [fechaCompra, setFechaCompra] = useState(equipo?.fechaCompra ?? '')
  const [precio, setPrecio] = useState(equipo?.precioCompra != null ? String(equipo.precioCompra) : '')
  const [garantia, setGarantia] = useState(equipo?.garantiaHasta ?? '')
  const [notas, setNotas] = useState(equipo?.notas ?? '')
  const [foto, setFoto] = useState<File | null>(null)
  const [enGastos, setEnGastos] = useState(false)
  const [medio, setMedio] = useState<MedioPago>('Transferencia')
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    if (!categoria) return
    ejecutar(async () => {
      const datos = {
        nombre,
        categoria,
        cantidad: Number(cantidad),
        marca: marca || null,
        modelo: modelo || null,
        numeroSerie: serie || null,
        fechaCompra: fechaCompra || null,
        precioCompra: precio === '' ? null : Number(precio),
        garantiaHasta: garantia || null,
        notas: notas || null,
      }
      const { equipo: guardado } = equipo ? await equipamientoApi.editar(equipo.id, datos) : await equipamientoApi.crear(datos, enGastos, enGastos ? medio : null)
      let aviso: string | undefined
      if (foto) {
        // El equipo ya está guardado: si falla la foto, reintentar el alta lo duplicaría.
        try {
          await equipamientoApi.subirFoto(guardado.id, foto)
        } catch (err) {
          aviso = `El equipo se guardó, pero no se pudo subir la foto: ${mensajeError(err)}`
        }
      }
      onListo(guardado.id, aviso)
    })
  }

  return (
    <Modal titulo={equipo ? 'Editar equipo' : 'Nuevo equipo'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <Campo label="Nombre *">
          <input required maxLength={100} value={nombre} onChange={(e) => setNombre(e.target.value)} placeholder="Por ejemplo, Cinta de correr 1" />
        </Campo>
        <div className="grilla-form grilla-form-densa">
          <Campo label="Categoría *">
            <select required value={categoria} onChange={(e) => setCategoria(e.target.value as CategoriaEquipo | '')}>
              <option value="">Elegí una categoría…</option>
              {categoriasEquipo.map((c) => (
                <option key={c} value={c}>
                  {textoCategoria[c]}
                </option>
              ))}
            </select>
          </Campo>
          <Campo label="Cantidad *" ayuda="Más de 1 solo para elementos iguales, como colchonetas.">
            <input type="number" required min={1} max={1000} step={1} inputMode="numeric" value={cantidad} onChange={(e) => setCantidad(e.target.value)} />
          </Campo>
          <Campo label="Marca">
            <input maxLength={60} value={marca} onChange={(e) => setMarca(e.target.value)} />
          </Campo>
          <Campo label="Modelo">
            <input maxLength={60} value={modelo} onChange={(e) => setModelo(e.target.value)} />
          </Campo>
          <Campo label="Número de serie">
            <input maxLength={60} value={serie} onChange={(e) => setSerie(e.target.value)} />
          </Campo>
          <Campo label="Garantía hasta">
            <input type="date" value={garantia} min={fechaCompra || undefined} onChange={(e) => setGarantia(e.target.value)} />
          </Campo>
          <Campo label={enGastos ? 'Fecha de compra *' : 'Fecha de compra'}>
            <input type="date" required={enGastos} value={fechaCompra} max={hoyISO()} onChange={(e) => setFechaCompra(e.target.value)} />
          </Campo>
          <Campo label={enGastos ? 'Precio total *' : 'Precio total'}>
            <input type="number" required={enGastos} min={enGastos ? 0.01 : 0} step="0.01" inputMode="decimal" value={precio} onChange={(e) => setPrecio(e.target.value)} />
          </Campo>
        </div>
        {!equipo && (
          <>
            <label className="check">
              <input type="checkbox" checked={enGastos} onChange={(e) => setEnGastos(e.target.checked)} />
              <span>
                Cargar la compra en Gastos <span className="texto-suave">(dejalo apagado si el equipo ya lo tenías)</span>
              </span>
            </label>
            {enGastos && <SelectorMedio medio={medio} onCambio={setMedio} />}
          </>
        )}
        <Campo label="Notas">
          <textarea rows={2} maxLength={500} value={notas} onChange={(e) => setNotas(e.target.value)} />
        </Campo>
        <Campo label={equipo?.tieneFoto ? 'Reemplazar foto' : 'Foto'} ayuda="Opcional.">
          <input type="file" accept="image/*" onChange={(e) => setFoto(e.target.files?.[0] ?? null)} />
        </Campo>
        <Acciones onCerrar={onCerrar} enviando={enviando} texto="Guardar" deshabilitado={!categoria} />
      </form>
    </Modal>
  )
}

export function BajaEquipoModal({ equipo, onCerrar, onListo }: { equipo: Equipo; onCerrar: () => void; onListo: () => void }) {
  const [motivo, setMotivo] = useState('')
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await equipamientoApi.darDeBaja(equipo.id, motivo)
      onListo()
    })
  }

  return (
    <Modal titulo="Dar de baja" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p>
          <strong>{equipo.nombre}</strong>
        </p>
        <p className="texto-suave">No se borra: sale del inventario y de los avisos, y conserva su historial. Lo podés reactivar cuando quieras.</p>
        <Campo label="Motivo *">
          <input required maxLength={300} value={motivo} onChange={(e) => setMotivo(e.target.value)} placeholder="Por ejemplo, se vendió" />
        </Campo>
        <Acciones onCerrar={onCerrar} enviando={enviando} texto="Dar de baja" deshabilitado={!motivo.trim()} peligro />
      </form>
    </Modal>
  )
}

export function RepararModal({ falla, onCerrar, onListo }: { falla: Falla; onCerrar: () => void; onListo: () => void }) {
  const [tecnico, setTecnico] = useState('')
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await equipamientoApi.iniciarReparacion(falla.id, tecnico || null)
      onListo()
    })
  }

  return (
    <Modal titulo="Pasar a reparación" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p>
          <strong>{falla.equipo}</strong>: {falla.descripcion}
        </p>
        <Campo label="Técnico o servicio" ayuda="Opcional.">
          <input maxLength={120} value={tecnico} onChange={(e) => setTecnico(e.target.value)} />
        </Campo>
        <Acciones onCerrar={onCerrar} enviando={enviando} texto="Pasar a reparación" />
      </form>
    </Modal>
  )
}

export function ResolverFallaModal({ falla, onCerrar, onListo }: { falla: Falla; onCerrar: () => void; onListo: () => void }) {
  const [dia, setDia] = useState(hoyISO())
  const [trabajo, setTrabajo] = useState('')
  const [tecnico, setTecnico] = useState(falla.tecnico ?? '')
  const costo = useCosto()
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await equipamientoApi.resolver(falla.id, { fecha: dia, trabajo, tecnico: tecnico || null, ...costo.datos })
      onListo()
    })
  }

  return (
    <Modal titulo="Resolver falla" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p>
          <strong>{falla.equipo}</strong>: {falla.descripcion}
        </p>
        <Campo label="¿Qué se hizo? *">
          <textarea required rows={2} maxLength={500} value={trabajo} onChange={(e) => setTrabajo(e.target.value)} placeholder="Por ejemplo, se cambió el rodamiento" />
        </Campo>
        <div className="grilla-form">
          <Campo label="Fecha *">
            <input type="date" required value={dia} max={hoyISO()} onChange={(e) => setDia(e.target.value)} />
          </Campo>
          <Campo label="Técnico o servicio">
            <input maxLength={120} value={tecnico} onChange={(e) => setTecnico(e.target.value)} />
          </Campo>
        </div>
        {costo.campos}
        <Acciones onCerrar={onCerrar} enviando={enviando} texto="Marcar resuelta" deshabilitado={!trabajo.trim()} />
      </form>
    </Modal>
  )
}

export function TareaModal({ equipoId, tarea, onCerrar, onListo }: { equipoId: number; tarea: TareaMantenimiento | null; onCerrar: () => void; onListo: () => void }) {
  const [nombre, setNombre] = useState(tarea?.nombre ?? '')
  const [cada, setCada] = useState(String(tarea?.cadaDias ?? 30))
  const [proxima, setProxima] = useState(() => tarea?.proxima ?? sumarDias(hoyISO(), 30))
  const [activa, setActiva] = useState(tarea?.activa ?? true)
  const { error, enviando, ejecutar } = useEnvio()

  function cambiarFrecuencia(valor: string) {
    setCada(valor)
    const n = Number(valor)
    // En una tarea nueva la próxima fecha acompaña a la frecuencia (después se puede cambiar).
    if (!tarea && n >= 1 && n <= 3650) setProxima(sumarDias(hoyISO(), n))
  }

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      const datos = { nombre, cadaDias: Number(cada), proxima, activa }
      if (tarea) await equipamientoApi.editarTarea(tarea.id, datos)
      else await equipamientoApi.crearTarea(equipoId, datos)
      onListo()
    })
  }

  return (
    <Modal titulo={tarea ? 'Editar tarea' : 'Nueva tarea de mantenimiento'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <Campo label="Tarea *">
          <input required maxLength={100} value={nombre} onChange={(e) => setNombre(e.target.value)} placeholder="Por ejemplo, Lubricar la banda" />
        </Campo>
        <div className="grilla-form">
          <Campo label="Cada cuántos días *">
            <input type="number" required min={1} max={3650} step={1} inputMode="numeric" value={cada} onChange={(e) => cambiarFrecuencia(e.target.value)} />
          </Campo>
          <Campo label="Próxima vez *">
            <input type="date" required value={proxima} onChange={(e) => setProxima(e.target.value)} />
          </Campo>
        </div>
        {tarea && (
          <label className="check">
            <input type="checkbox" checked={activa} onChange={(e) => setActiva(e.target.checked)} />
            <span>
              Activa <span className="texto-suave">(desactivada no genera avisos)</span>
            </span>
          </label>
        )}
        <Acciones onCerrar={onCerrar} enviando={enviando} texto="Guardar" deshabilitado={!nombre.trim()} />
      </form>
    </Modal>
  )
}

export function RealizadoModal({ tarea, onCerrar, onListo }: { tarea: TareaMantenimiento; onCerrar: () => void; onListo: () => void }) {
  const [dia, setDia] = useState(hoyISO())
  const [tecnico, setTecnico] = useState('')
  const [notas, setNotas] = useState('')
  const costo = useCosto()
  const { error, enviando, ejecutar } = useEnvio()
  const mueveProxima = dia && (!tarea.ultima || dia > tarea.ultima)

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await equipamientoApi.registrarMantenimiento(tarea.id, { fecha: dia, tecnico: tecnico || null, notas: notas || null, ...costo.datos })
      onListo()
    })
  }

  return (
    <Modal titulo="Registrar mantenimiento" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p>
          <strong>{tarea.equipo}</strong>: {tarea.nombre}
        </p>
        <div className="grilla-form">
          <Campo label="¿Cuándo se hizo? *">
            <input type="date" required value={dia} max={hoyISO()} onChange={(e) => setDia(e.target.value)} />
          </Campo>
          <Campo label="Técnico o servicio">
            <input maxLength={120} value={tecnico} onChange={(e) => setTecnico(e.target.value)} />
          </Campo>
        </div>
        {costo.campos}
        <Campo label="Notas">
          <textarea rows={2} maxLength={500} value={notas} onChange={(e) => setNotas(e.target.value)} />
        </Campo>
        {mueveProxima && <p className="texto-suave">La próxima queda para el {fecha(sumarDias(dia, tarea.cadaDias))}.</p>}
        <Acciones onCerrar={onCerrar} enviando={enviando} texto="Registrar" />
      </form>
    </Modal>
  )
}
