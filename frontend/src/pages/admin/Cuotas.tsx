import { Link, useSearchParams } from 'react-router'
import { membresiasApi } from '../../api/membresias'
import type { FiltroCuotas } from '../../api/tipos'
import { Alerta, Badge, Cargando, PageHeader, Vacio } from '../../components/ui'
import { diasTexto, fecha, pesos, textoSituacion, tonoSituacion } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

const pestanias: { filtro: FiltroCuotas; texto: string; vacio: string }[] = [
  { filtro: 'Vencidas', texto: 'Vencidas', vacio: 'No hay cuotas vencidas sin renovar.' },
  { filtro: 'PorVencer', texto: 'Por vencer', vacio: 'No hay cuotas que venzan en los próximos 7 días.' },
  { filtro: 'ConDeuda', texto: 'Con deuda', vacio: 'No hay cuotas con saldo pendiente.' },
]

export function Cuotas() {
  const [params, setParams] = useSearchParams()
  const filtro = (params.get('f') as FiltroCuotas) || 'Vencidas'
  const { datos, error, cargando } = useCarga(() => membresiasApi.cuotas(filtro), [filtro])
  const actual = pestanias.find((p) => p.filtro === filtro) ?? pestanias[0]

  return (
    <>
      <PageHeader titulo="Cuotas" subtitulo="Seguimiento de vencimientos y saldos pendientes" />
      <div className="pestanias" role="tablist">
        {pestanias.map((p) => (
          <button
            key={p.filtro}
            role="tab"
            aria-selected={p.filtro === filtro}
            className={p.filtro === filtro ? 'activa' : ''}
            onClick={() => setParams({ f: p.filtro }, { replace: true })}
          >
            {p.texto}
          </button>
        ))}
      </div>
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {!cargando && datos && datos.length === 0 && <Vacio>{actual.vacio}</Vacio>}
      {!cargando && datos && datos.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Socio</th>
                <th>Plan</th>
                <th>Vencimiento</th>
                <th>Vigencia</th>
                <th>Pago</th>
              </tr>
            </thead>
            <tbody>
              {datos.map((m) => (
                <tr key={m.id}>
                  <td>
                    <Link to={`/admin/socios/${m.socioId}`}>{m.socioNombre}</Link>
                    <div className="texto-suave">DNI {m.socioDni}</div>
                  </td>
                  <td>{m.planNombre}</td>
                  <td>
                    {fecha(m.fechaVencimiento)}
                    <div className="texto-suave">{diasTexto(m.diasRestantes)}</div>
                  </td>
                  <td>
                    <Badge tono={tonoSituacion[m.situacion]}>{textoSituacion[m.situacion]}</Badge>
                  </td>
                  <td>
                    {m.saldo > 0 ? <Badge tono="error">Debe {pesos(m.saldo)}</Badge> : <span className="texto-ok">Pagada</span>}
                    <div className="texto-suave">
                      Pagó {pesos(m.pagado)} de {pesos(m.precio)}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
