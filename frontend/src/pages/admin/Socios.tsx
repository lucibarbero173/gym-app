import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { sociosApi } from '../../api/socios'
import type { EstadoSocio } from '../../api/tipos'
import { Plus, Search } from 'lucide-react'
import { Alerta, Badge, Cargando, PageHeader, Vacio } from '../../components/ui'
import { estadosSocio, fecha, textoSituacion, tonoEstadoSocio, tonoSituacion } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

const TAMANIO = 20

export function Socios() {
  const [params, setParams] = useSearchParams()
  const navigate = useNavigate()
  const busqueda = params.get('q') ?? ''
  const estado = (params.get('estado') ?? '') as EstadoSocio | ''
  const pagina = Number(params.get('p') ?? '1')
  const [texto, setTexto] = useState(busqueda)

  // Busca automáticamente mientras se escribe (con una pequeña espera).
  useEffect(() => {
    const t = setTimeout(() => {
      if (texto !== busqueda) actualizar({ q: texto, p: '1' })
    }, 350)
    return () => clearTimeout(t)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [texto])

  const { datos, error, cargando } = useCarga(
    () => sociosApi.listar({ busqueda, estado, pagina, tamanioPagina: TAMANIO }),
    [busqueda, estado, pagina],
  )

  function actualizar(cambios: Record<string, string>) {
    const nuevo = new URLSearchParams(params)
    for (const [k, v] of Object.entries(cambios)) {
      if (v) nuevo.set(k, v)
      else nuevo.delete(k)
    }
    setParams(nuevo, { replace: true })
  }

  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / TAMANIO)) : 1

  return (
    <>
      <PageHeader
        titulo="Socios"
        subtitulo="Administrá los socios, sus datos y su estado"
        acciones={
          <Link to="/admin/socios/nuevo" className="btn btn-primario">
            <Plus size={18} /> Nuevo socio
          </Link>
        }
      />

      <div className="filtros">
        <div className="buscador">
          <Search size={18} aria-hidden />
          <input
          type="search"
          placeholder="Buscar por nombre, DNI o email"
          value={texto}
          onChange={(e) => setTexto(e.target.value)}
          />
        </div>
        <select value={estado} onChange={(e) => actualizar({ estado: e.target.value, p: '1' })}>
          <option value="">Todos los estados</option>
          {estadosSocio.map((e) => (
            <option key={e}>{e}</option>
          ))}
        </select>
      </div>

      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.items.length === 0 && <Vacio>No hay socios que coincidan con la búsqueda.</Vacio>}

      {datos && datos.items.length > 0 && (
        <>
          <div className="tabla-contenedor">
            <table className="tabla tabla-clic">
              <thead>
                <tr>
                  <th>Socio</th>
                  <th>DNI</th>
                  <th className="ocultar-movil">Email</th>
                  <th>Estado</th>
                  <th>Cuota</th>
                </tr>
              </thead>
              <tbody>
                {datos.items.map((s) => (
                  <tr key={s.id} onClick={() => navigate(`/admin/socios/${s.id}`)}>
                    <td>
                      <Link to={`/admin/socios/${s.id}`} onClick={(e) => e.stopPropagation()}>
                        {s.apellido}, {s.nombre}
                      </Link>
                    </td>
                    <td>{s.dni}</td>
                    <td className="ocultar-movil">
                      {s.email} {!s.emailConfirmado && <span className="texto-aviso" title="Email sin confirmar">●</span>}
                    </td>
                    <td>
                      <Badge tono={tonoEstadoSocio[s.estado]}>{s.estado}</Badge>
                    </td>
                    <td>
                      {s.situacionCuota ? (
                        <>
                          <Badge tono={tonoSituacion[s.situacionCuota]}>{textoSituacion[s.situacionCuota]}</Badge>{' '}
                          <small>{s.situacionCuota === 'Futura' ? `empieza el ${fecha(s.inicioCuota)}` : fecha(s.vencimientoCuota)}</small>
                        </>
                      ) : (
                        <small className="texto-suave">Sin plan</small>
                      )}
                      {s.tieneDeuda && (
                        <>
                          {' '}
                          <Badge tono="error">Debe</Badge>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="paginacion">
            <button className="btn" disabled={pagina <= 1} onClick={() => actualizar({ p: String(pagina - 1) })}>
              ← Anterior
            </button>
            <span>
              Página {pagina} de {totalPaginas} · {datos.total} socios
            </span>
            <button className="btn" disabled={pagina >= totalPaginas} onClick={() => actualizar({ p: String(pagina + 1) })}>
              Siguiente →
            </button>
          </div>
        </>
      )}
    </>
  )
}
