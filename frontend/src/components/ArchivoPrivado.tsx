import { useArchivoPrivado } from '../utils/archivoPrivado'

/** Imagen privada (foto de progreso, certificado): se pide con el token, nunca por URL pública. */
export function ImagenPrivada({ ruta, alt, className = '' }: { ruta: string; alt: string; className?: string }) {
  const { url, error } = useArchivoPrivado(ruta)
  if (error) return <div className={`imagen-privada imagen-error ${className}`} role="img" aria-label={`${alt}: no se pudo cargar`} />
  if (!url) return <div className={`imagen-privada imagen-cargando ${className}`} role="img" aria-label={`${alt}: cargando`} />
  return <img src={url} alt={alt} className={`imagen-privada ${className}`} draggable={false} />
}
