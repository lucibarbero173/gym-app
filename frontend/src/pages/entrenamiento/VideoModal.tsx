import { ExternalLink } from 'lucide-react'
import { Modal } from '../../components/ui'
import { youtubeEmbed } from '../../utils/formato'

/** Video demostrativo: los de YouTube se ven adentro (modo sin cookies); el resto se abre aparte. */
export function VideoModal({ titulo, url, onCerrar }: { titulo: string; url: string; onCerrar: () => void }) {
  const embed = youtubeEmbed(url)
  return (
    <Modal titulo={titulo} onCerrar={onCerrar}>
      {embed ? (
        <div className="video-marco">
          <iframe
            src={embed}
            title={`Video: ${titulo}`}
            allow="accelerometer; encrypted-media; gyroscope; picture-in-picture"
            allowFullScreen
            referrerPolicy="strict-origin-when-cross-origin"
          />
        </div>
      ) : (
        <p>Este video está en otro sitio.</p>
      )}
      <a className="btn btn-chico" href={url} target="_blank" rel="noopener noreferrer">
        <ExternalLink size={16} /> Abrir en otra pestaña
      </a>
    </Modal>
  )
}
