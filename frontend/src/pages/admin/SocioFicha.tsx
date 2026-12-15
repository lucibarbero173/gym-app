import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { membresiasApi } from '../../api/membresias'
import { pagosApi } from '../../api/pagos'
import { sociosApi } from '../../api/socios'
import type { Membresia, Pago, SocioDetalle } from '../../api/tipos'
import { Pencil, ShieldAlert } from 'lucide-react'
import { useVersion } from '../../auth/useAuth'
import { Alerta, Badge, Cargando, Dato, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import {
  diasTexto,
  fecha,
  fechaHora,
  pesos,
  textoActividades,
  textoMedio,
  textoSituacion,
  tonoEstadoPago,
  tonoEstadoSocio,
  tonoSituacion,
} from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { TarjetaAcceso } from './TarjetaAcceso'
import { TarjetaHistorial } from './TarjetaHistorial'
import { TarjetaRiesgo } from './TarjetaRiesgo'
import { TarjetaLogros } from '../../components/TarjetaLogros'
import { TarjetaRutinas } from './TarjetaRutinas'
import { AnularPagoModal, AsignarPlanModal, CambiarEstadoModal, RegistrarPagoModal } from './Modales'

type ModalAbierto =
  | { tipo: 'plan' }
  | { tipo: 'pago'; membresia: Membresia }
  | { tipo: 'anular'; pago: Pago }
  | { tipo: 'estado' }
  | null

export function SocioFicha() {
  const id = Number(useParams().id)
  const socio = useCarga(() => sociosApi.obtener(id), [id])
  const membresias = useCarga(() => sociosApi.membresias(id), [id])
  const pagos = useCarga(() => sociosApi.pagos(id), [id])
  const [modal, setModal] = useState<ModalAbierto>(null)
  const [aviso, setAviso] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)

  /** Cuotas y pagos dependen entre sí: se recargan juntos. */
  function recargarCuotas() {
    setModal(null)
    membresias.recargar()
    pagos.recargar()
  }

  async function accion(fn: () => Promise<unknown>, ok: string) {
    setAviso(null)
    try {
      await fn()
      setAviso({ tipo: 'ok', texto: ok })
    } catch (e) {
      setAviso({ tipo: 'error', texto: mensajeError(e) })
    }
  }

  const { usaRutinas } = useVersion()

  if (socio.cargando && !socio.datos) return <Cargando />
  if (socio.error) return <Alerta>{socio.error}</Alerta>
  const s = socio.datos as SocioDetalle
  const lista = membresias.datos ?? []
  const ultima = lista.filter((m) => m.estado === 'Activa').sort((a, b) => b.fechaVencimiento.localeCompare(a.fechaVencimiento))[0] ?? null

  return (
    <>
      <PageHeader
        volver={{ to: '/admin/socios', texto: 'Socios' }}
        titulo={
          <>
            {s.nombre} {s.apellido} <Badge tono={tonoEstadoSocio[s.estado]}>{s.estado}</Badge>
          </>
        }
        subtitulo={`Socio desde el ${fecha(s.fechaInscripcion)} · DNI ${s.dni}`}
        acciones={
          <>
            <Link to={`/admin/socios/${id}/editar`} className="btn">
              <Pencil size={16} /> Editar
            </Link>
            <button className="btn" onClick={() => setModal({ tipo: 'estado' })}>
              <ShieldAlert size={16} /> Cambiar estado
            </button>
          </>
        }
      />

      {aviso && <Alerta tipo={aviso.tipo}>{aviso.texto}</Alerta>}

      <div className="ficha-grilla">
        <Tarjeta titulo="Datos">
          <dl className="datos">
            <Dato label="DNI">{s.dni}</Dato>
            <Dato label="Email">
              {s.email}{' '}
              {s.emailConfirmado ? (
                <Badge tono="ok">Confirmado</Badge>
              ) : (
                <>
                  <Badge tono="aviso">Sin confirmar</Badge>{' '}
                  <button
                    className="btn-link"
                    onClick={() => accion(() => sociosApi.reenviarConfirmacion(id), 'Se reenvió el email de confirmación al socio.')}
                  >
                    Reenviar
                  </button>
                </>
              )}
            </Dato>
            <Dato label="Teléfono">{s.telefono}</Dato>
            <Dato label="Nacimiento">{s.fechaNacimiento && fecha(s.fechaNacimiento)}</Dato>
            <Dato label="Inscripción">{fecha(s.fechaInscripcion)}</Dato>
            <Dato label="Contacto de emergencia">
              {[s.contactoEmergencia.nombre, s.contactoEmergencia.vinculo && `(${s.contactoEmergencia.vinculo})`, s.contactoEmergencia.telefono]
                .filter(Boolean)
                .join(' ')}
            </Dato>
          </dl>
        </Tarjeta>

        <TarjetaAcceso socio={s} />

        <TarjetaRiesgo socioId={id} />
        <TarjetaLogros socioId={id} />

        <Tarjeta
          titulo="Membresías y cuotas"
          acciones={
            s.estado !== 'Inactivo' && (
              <button className="btn btn-primario" onClick={() => setModal({ tipo: 'plan' })}>
                {ultima ? 'Renovar / cambiar plan' : 'Asignar plan'}
              </button>
            )
          }
        >
          <Alerta>{membresias.error}</Alerta>
          {lista.length === 0 && !membresias.cargando && <Vacio>Todavía no tiene planes asignados.</Vacio>}
          <ul className="lista-cuotas">
            {lista.map((m) => (
              <li key={m.id} className={m.estado === 'Cancelada' ? 'cancelada' : ''}>
                <div className="cuota-principal">
                  <span>
                    <strong>{m.planNombre}</strong>
                    {m.actividades.length > 0 && <div className="texto-suave texto-chico">{textoActividades(m.actividades)}</div>}
                  </span>
                  <Badge tono={tonoSituacion[m.situacion]}>{textoSituacion[m.situacion]}</Badge>
                </div>
                <div className="texto-suave">
                  {fecha(m.fechaInicio)} al {fecha(m.fechaVencimiento)}
                  {m.estado === 'Activa' && (m.situacion === 'Vigente' || m.situacion === 'PorVencer') && ` · ${diasTexto(m.diasRestantes)}`}
                </div>
                <div className="cuota-montos">
                  <span>Precio {pesos(m.precio)}</span>
                  <span>Pagado {pesos(m.pagado)}</span>
                  {m.pendienteDeConfirmar > 0 && <span>A confirmar {pesos(m.pendienteDeConfirmar)}</span>}
                  {m.estado === 'Activa' && (
                    <span className={m.saldo > 0 ? 'texto-error' : 'texto-ok'}>{m.saldo > 0 ? `Debe ${pesos(m.saldo)}` : 'Pagada'}</span>
                  )}
                </div>
                {m.estado === 'Activa' && (
                  <div className="acciones">
                    {m.saldo - m.pendienteDeConfirmar > 0 && (
                      <button className="btn btn-chico btn-primario" onClick={() => setModal({ tipo: 'pago', membresia: m })}>
                        Registrar pago
                      </button>
                    )}
                    {m.pagado === 0 && m.pendienteDeConfirmar === 0 && (
                      <button
                        className="btn btn-chico"
                        onClick={() => {
                          if (confirm(`¿Cancelar la membresía ${m.planNombre} del ${fecha(m.fechaInicio)}?`))
                            accion(async () => {
                              await membresiasApi.cancelar(m.id)
                              recargarCuotas()
                            }, 'Membresía cancelada.')
                        }}
                      >
                        Cancelar
                      </button>
                    )}
                  </div>
                )}
              </li>
            ))}
          </ul>
        </Tarjeta>

        <Tarjeta titulo="Pagos">
          <Alerta>{pagos.error}</Alerta>
          {pagos.datos && pagos.datos.length === 0 && <Vacio>Sin pagos registrados.</Vacio>}
          {pagos.datos && pagos.datos.length > 0 && (
            <div className="tabla-contenedor">
              <table className="tabla">
                <thead>
                  <tr>
                    <th>Fecha</th>
                    <th>Importe</th>
                    <th>Medio</th>
                    <th>Estado</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {pagos.datos.map((p) => (
                    <tr key={p.id}>
                      <td>
                        {fechaHora(p.fecha)}
                        <div className="texto-suave">{p.planNombre}</div>
                      </td>
                      <td>{pesos(p.importe)}</td>
                      <td>{textoMedio[p.medioPago]}</td>
                      <td>
                        <Badge tono={tonoEstadoPago[p.estado]}>{p.estado}</Badge>
                        {p.motivoAnulacion && <div className="texto-suave">{p.motivoAnulacion}</div>}
                      </td>
                      <td className="acciones">
                        {p.estado === 'Pendiente' && (
                          <button
                            className="btn btn-chico"
                            onClick={() =>
                              accion(async () => {
                                await pagosApi.confirmar(p.id)
                                recargarCuotas()
                              }, 'Pago confirmado.')
                            }
                          >
                            Confirmar
                          </button>
                        )}
                        {p.estado !== 'Anulado' && (
                          <button className="btn btn-chico" onClick={() => setModal({ tipo: 'anular', pago: p })}>
                            Anular
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </Tarjeta>

        {usaRutinas && <TarjetaRutinas socioId={id} />}

        <TarjetaHistorial socioId={id} />
      </div>

      {modal?.tipo === 'plan' && <AsignarPlanModal socioId={id} ultimaMembresia={ultima} onCerrar={() => setModal(null)} onListo={recargarCuotas} />}
      {modal?.tipo === 'pago' && <RegistrarPagoModal membresia={modal.membresia} onCerrar={() => setModal(null)} onListo={recargarCuotas} />}
      {modal?.tipo === 'anular' && <AnularPagoModal pago={modal.pago} onCerrar={() => setModal(null)} onListo={recargarCuotas} />}
      {modal?.tipo === 'estado' && (
        <CambiarEstadoModal
          socio={s}
          onCerrar={() => setModal(null)}
          onListo={(nuevo) => {
            setModal(null)
            socio.setDatos(nuevo)
          }}
        />
      )}
    </>
  )
}
