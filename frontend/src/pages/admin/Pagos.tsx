import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { pagosApi } from '../../api/pagos'
import type { EstadoPago, MedioPago, Pago } from '../../api/tipos'
import { Hourglass, Wallet } from 'lucide-react'
import { Alerta, Badge, Cargando, PageHeader, StatTile, Vacio } from '../../components/ui'
import { estadosPago, fechaHora, hoyISO, mediosPago, pesos, primerDiaMesISO, textoMedio, tonoEstadoPago } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { AnularPagoModal } from './Modales'

export function Pagos() {
  const [params, setParams] = useSearchParams()
  const desde = params.get('desde') ?? primerDiaMesISO()
  const hasta = params.get('hasta') ?? hoyISO()
  const medio = (params.get('medio') ?? '') as MedioPago | ''
  const estado = (params.get('estado') ?? '') as EstadoPago | ''
  const { datos, error, cargando, recargar } = useCarga(
    () => pagosApi.listar({ desde, hasta, medio, estado }),
    [desde, hasta, medio, estado],
  )
  const [anulando, setAnulando] = useState<Pago | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)

  function filtro(k: string, v: string) {
    const n = new URLSearchParams(params)
    if (v) n.set(k, v)
    else n.delete(k)
    setParams(n, { replace: true })
  }

  async function confirmar(p: Pago) {
    setAviso(null)
    try {
      await pagosApi.confirmar(p.id)
      recargar()
    } catch (e) {
      setAviso(mensajeError(e))
    }
  }

  return (
    <>
      <PageHeader titulo="Pagos" subtitulo="Cobros registrados por período y medio de pago" />
      <div className="filtros">
        <label>
          Desde <input type="date" value={desde} onChange={(e) => filtro('desde', e.target.value)} />
        </label>
        <label>
          Hasta <input type="date" value={hasta} onChange={(e) => filtro('hasta', e.target.value)} />
        </label>
        <select value={medio} onChange={(e) => filtro('medio', e.target.value)}>
          <option value="">Todos los medios</option>
          {mediosPago.map((m) => (
            <option key={m} value={m}>
              {textoMedio[m]}
            </option>
          ))}
        </select>
        <select value={estado} onChange={(e) => filtro('estado', e.target.value)}>
          <option value="">Todos los estados</option>
          {estadosPago.map((e) => (
            <option key={e}>{e}</option>
          ))}
        </select>
      </div>

      <Alerta>{error ?? aviso}</Alerta>
      {datos && (
        <div className="grilla-stats">
          <StatTile titulo="Cobrado" valor={pesos(datos.totalCobrado)} icono={Wallet} detalle="Pagos confirmados del período" />
          <StatTile titulo="A confirmar" valor={pesos(datos.totalPendiente)} icono={Hourglass} tono={datos.totalPendiente ? 'aviso' : undefined} detalle="Pendientes de acreditar" />
        </div>
      )}
      {cargando && !datos && <Cargando />}
      {datos && datos.items.length === 0 && <Vacio>No hay pagos en el período.</Vacio>}
      {datos && datos.items.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Fecha</th>
                <th>Socio</th>
                <th>Importe</th>
                <th>Medio</th>
                <th>Estado</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {datos.items.map((p) => (
                <tr key={p.id} className={p.estado === 'Anulado' ? 'fila-inactiva' : ''}>
                  <td>{fechaHora(p.fecha)}</td>
                  <td>
                    <Link to={`/admin/socios/${p.socioId}`}>{p.socioNombre}</Link>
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
                      <button className="btn btn-chico" onClick={() => confirmar(p)}>
                        Confirmar
                      </button>
                    )}
                    {p.estado !== 'Anulado' && (
                      <button className="btn btn-chico" onClick={() => setAnulando(p)}>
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
      {anulando && (
        <AnularPagoModal
          pago={anulando}
          onCerrar={() => setAnulando(null)}
          onListo={() => {
            setAnulando(null)
            recargar()
          }}
        />
      )}
    </>
  )
}
