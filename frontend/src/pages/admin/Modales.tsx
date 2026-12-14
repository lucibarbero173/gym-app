import { useEffect, useState, type FormEvent } from 'react'
import { membresiasApi } from '../../api/membresias'
import { pagosApi } from '../../api/pagos'
import { planesApi } from '../../api/planes'
import { sociosApi } from '../../api/socios'
import type { EstadoSocio, Membresia, MedioPago, Pago, Plan, SocioDetalle } from '../../api/tipos'
import { Alerta, Campo, Modal } from '../../components/ui'
import { estadosSocio, fecha, hoyISO, mediosPago, pesos, textoMedio } from '../../utils/formato'
import { mensajeError } from '../../utils/useCarga'

/** Hook chico para el envío de formularios de los modales. */
function useEnvio() {
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  async function ejecutar(fn: () => Promise<void>) {
    setError(null)
    setEnviando(true)
    try {
      await fn()
    } catch (e) {
      setError(mensajeError(e))
    } finally {
      setEnviando(false)
    }
  }
  return { error, enviando, ejecutar }
}

function sumarDias(iso: string, dias: number): string {
  const [a, m, d] = iso.split('-').map(Number)
  const f = new Date(Date.UTC(a, m - 1, d + dias))
  return f.toISOString().slice(0, 10)
}

export function AsignarPlanModal({
  socioId,
  ultimaMembresia,
  onCerrar,
  onListo,
}: {
  socioId: number
  ultimaMembresia: Membresia | null
  onCerrar: () => void
  onListo: () => void
}) {
  const [planes, setPlanes] = useState<Plan[]>([])
  const [planId, setPlanId] = useState<number | ''>(ultimaMembresia?.planId ?? '')
  const [fechaInicio, setFechaInicio] = useState('')
  const [precio, setPrecio] = useState('')
  const { error, enviando, ejecutar } = useEnvio()

  useEffect(() => {
    planesApi.listar().then((p) => {
      setPlanes(p)
      // Si el plan de la última membresía ya no está activo, no se preselecciona.
      setPlanId((actual) => (actual && p.some((x) => x.id === actual) ? actual : ''))
    })
  }, [])

  const plan = planes.find((p) => p.id === planId)

  // Vista previa de las fechas: la API usa la misma regla (renueva desde el día siguiente al vencimiento, o desde hoy).
  const hoy = hoyISO()
  const inicioSugerido =
    ultimaMembresia && ultimaMembresia.estado === 'Activa' && ultimaMembresia.fechaVencimiento >= hoy
      ? sumarDias(ultimaMembresia.fechaVencimiento, 1)
      : hoy
  const inicio = fechaInicio || inicioSugerido
  const vencimiento = plan ? sumarDias(inicio, plan.duracionDias - 1) : null

  function enviar(e: FormEvent) {
    e.preventDefault()
    if (!planId) return
    ejecutar(async () => {
      await sociosApi.crearMembresia(socioId, {
        planId,
        fechaInicio: fechaInicio || null,
        precio: precio === '' ? null : Number(precio),
      })
      onListo()
    })
  }

  return (
    <Modal titulo={ultimaMembresia ? 'Renovar / cambiar plan' : 'Asignar plan'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <Campo label="Plan *">
          <select required value={planId} onChange={(e) => setPlanId(e.target.value ? Number(e.target.value) : '')}>
            <option value="">Elegí un plan…</option>
            {planes.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre} — {pesos(p.precio)} ({p.duracionDias} días)
              </option>
            ))}
          </select>
        </Campo>
        <Campo label="Fecha de inicio" ayuda={`Si la dejás vacía: ${fecha(inicioSugerido)}`}>
          <input type="date" value={fechaInicio} onChange={(e) => setFechaInicio(e.target.value)} />
        </Campo>
        <Campo label="Precio" ayuda={plan ? `Vacío = precio de lista (${pesos(plan.precio)}). Cambialo para aplicar un descuento.` : undefined}>
          <input type="number" min={0} step="0.01" value={precio} onChange={(e) => setPrecio(e.target.value)} />
        </Campo>
        {plan && vencimiento && (
          <Alerta tipo="info">
            Vigencia: del {fecha(inicio)} al {fecha(vencimiento)}
          </Alerta>
        )}
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando || !planId}>
            {enviando ? 'Guardando…' : 'Confirmar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

export function RegistrarPagoModal({
  membresia,
  onCerrar,
  onListo,
}: {
  membresia: Membresia
  onCerrar: () => void
  onListo: () => void
}) {
  const disponible = Math.max(0, membresia.saldo - membresia.pendienteDeConfirmar)
  const [importe, setImporte] = useState(String(disponible))
  const [medio, setMedio] = useState<MedioPago>('Efectivo')
  const [pendiente, setPendiente] = useState(false)
  const [observaciones, setObservaciones] = useState('')
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await membresiasApi.registrarPago(membresia.id, {
        importe: Number(importe),
        medioPago: medio,
        pendiente,
        observaciones: observaciones || null,
      })
      onListo()
    })
  }

  return (
    <Modal titulo="Registrar pago" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <p className="texto-suave">
          {membresia.planNombre} · vence el {fecha(membresia.fechaVencimiento)} · saldo {pesos(disponible)}
        </p>
        <Alerta>{error}</Alerta>
        <Campo label="Importe *">
          <input type="number" required min={0.01} max={disponible} step="0.01" value={importe} onChange={(e) => setImporte(e.target.value)} />
        </Campo>
        <Campo label="Medio de pago *">
          <select value={medio} onChange={(e) => setMedio(e.target.value as MedioPago)}>
            {mediosPago.map((m) => (
              <option key={m} value={m}>
                {textoMedio[m]}
              </option>
            ))}
          </select>
        </Campo>
        <label className="check">
          <input type="checkbox" checked={pendiente} onChange={(e) => setPendiente(e.target.checked)} />
          Queda pendiente de confirmar (por ejemplo, una transferencia sin acreditar)
        </label>
        <Campo label="Observaciones">
          <input maxLength={500} value={observaciones} onChange={(e) => setObservaciones(e.target.value)} />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Guardando…' : 'Registrar pago'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

export function AnularPagoModal({ pago, onCerrar, onListo }: { pago: Pago; onCerrar: () => void; onListo: () => void }) {
  const [motivo, setMotivo] = useState('')
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await pagosApi.anular(pago.id, motivo)
      onListo()
    })
  }

  return (
    <Modal titulo="Anular pago" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <p>
          Pago de <strong>{pesos(pago.importe)}</strong> ({textoMedio[pago.medioPago]}) de {pago.socioNombre}.
        </p>
        <Alerta>{error}</Alerta>
        <Campo label="Motivo *">
          <input required maxLength={500} value={motivo} onChange={(e) => setMotivo(e.target.value)} />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Volver
          </button>
          <button className="btn btn-peligro" disabled={enviando}>
            {enviando ? 'Anulando…' : 'Anular pago'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

export function CambiarEstadoModal({
  socio,
  onCerrar,
  onListo,
}: {
  socio: SocioDetalle
  onCerrar: () => void
  onListo: (s: SocioDetalle) => void
}) {
  const opciones = estadosSocio.filter((e) => e !== socio.estado)
  const [estado, setEstado] = useState<EstadoSocio>(opciones[0])
  const [motivo, setMotivo] = useState('')
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      onListo(await sociosApi.cambiarEstado(socio.id, estado, motivo || null))
    })
  }

  return (
    <Modal titulo="Cambiar estado del socio" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <p className="texto-suave">Estado actual: {socio.estado}</p>
        <Alerta>{error}</Alerta>
        <Campo label="Nuevo estado *">
          <select value={estado} onChange={(e) => setEstado(e.target.value as EstadoSocio)}>
            {opciones.map((o) => (
              <option key={o}>{o}</option>
            ))}
          </select>
        </Campo>
        {estado === 'Inactivo' && (
          <Alerta tipo="aviso">Inactivo es la baja del socio. No aparece en los listados de cuotas y no se le pueden asignar planes.</Alerta>
        )}
        <Campo label="Motivo">
          <input maxLength={500} value={motivo} onChange={(e) => setMotivo(e.target.value)} />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Guardando…' : 'Cambiar estado'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
