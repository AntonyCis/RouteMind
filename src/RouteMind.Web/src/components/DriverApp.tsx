import React, { useState } from 'react';
import {
  MapPin,
  Navigation,
  CheckCircle,
  Camera,
  UploadCloud,
  X,
  FileCheck,
  ChevronRight,
  ShieldCheck
} from 'lucide-react';
import type { RoutePlan, RouteStop } from '../types';
import { SignaturePad } from './SignaturePad';

interface DriverAppProps {
  route: RoutePlan;
  onCompleteStop: (stopId: string, proof: { signatureUrl: string; photoUrl: string; notes: string }) => void;
}

export const DriverApp: React.FC<DriverAppProps> = ({ route, onCompleteStop }) => {
  const [activeStopModal, setActiveStopModal] = useState<RouteStop | null>(null);
  const [signatureData, setSignatureData] = useState<string>('');
  const [photoPreview, setPhotoPreview] = useState<string>('');
  const [notes, setNotes] = useState<string>('');
  const [isUploading, setIsUploading] = useState<boolean>(false);

  const completedStopsCount = route.stops.filter((s) => s.status === 'Delivered').length;
  const progressPercent = (completedStopsCount / route.stops.length) * 100;

  const handlePhotoSelect = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (file) {
      const reader = new FileReader();
      reader.onloadend = () => {
        setPhotoPreview(reader.result as string);
      };
      reader.readAsDataURL(file);
    }
  };

  const handleConfirmDelivery = () => {
    if (!activeStopModal) return;

    setIsUploading(true);

    // Simulación del flujo de AWS S3 Presigned URL:
    // 1. Llamada a /api/v1/storage/upload-url
    // 2. PUT directo a S3 con el binario
    setTimeout(() => {
      const mockS3PhotoUrl = photoPreview
        ? `https://routemind-proofs-dev.s3.us-east-1.amazonaws.com/tenants/proofs/${activeStopModal.id}_photo.jpg`
        : '';
      const mockS3SignatureUrl = signatureData
        ? `https://routemind-proofs-dev.s3.us-east-1.amazonaws.com/tenants/proofs/${activeStopModal.id}_signature.png`
        : '';

      onCompleteStop(activeStopModal.id, {
        signatureUrl: mockS3SignatureUrl,
        photoUrl: mockS3PhotoUrl,
        notes: notes || 'Entregado conforme en recepción'
      });

      setIsUploading(false);
      setActiveStopModal(null);
      setSignatureData('');
      setPhotoPreview('');
      setNotes('');
    }, 800);
  };

  const openNavigation = (lat: number, lon: number) => {
    // Abre en la app nativa de navegación móvil (Google Maps o Waze)
    window.open(`https://www.google.com/maps/dir/?api=1&destination=${lat},${lon}`, '_blank');
  };

  return (
    <div className="mobile-frame-wrapper">
      <div className="smartphone-frame">
        {/* Barra superior de teléfono */}
        <div className="phone-notch">
          <div className="notch-camera"></div>
          <div className="notch-speaker"></div>
        </div>

        {/* Encabezado del Conductor */}
        <div className="driver-header">
          <div className="driver-header-top">
            <span className="driver-app-title">RouteMind Driver</span>
            <span className="badge-online">GPS Activo</span>
          </div>
          <div className="driver-meta">
            <span className="route-title">{route.name}</span>
            <div className="progress-container">
              <div className="progress-bar" style={{ width: `${progressPercent}%` }}></div>
            </div>
            <span className="progress-text">
              {completedStopsCount} de {route.stops.length} entregas completadas ({progressPercent.toFixed(0)}%)
            </span>
          </div>
        </div>

        {/* Lista de Paradas Secuenciales */}
        <div className="stops-scroll">
          {route.stops.map((stop) => {
            const isDelivered = stop.status === 'Delivered';
            const order = stop.order;

            return (
              <div
                key={stop.id}
                className={`stop-card ${isDelivered ? 'stop-card-delivered' : ''}`}
              >
                <div className="stop-card-header">
                  <div className="stop-badge-circle">
                    {isDelivered ? <CheckCircle size={16} /> : stop.sequence}
                  </div>
                  <div className="stop-title-area">
                    <span className="stop-customer-name">{order?.customerName || stop.customerName || `Parada #${stop.sequence}`}</span>
                    <span className="stop-code">{order?.orderCode || stop.orderCode || ''}</span>
                  </div>
                  {isDelivered && (
                    <span className="badge-done">
                      <ShieldCheck size={12} /> Verificado
                    </span>
                  )}
                </div>

                <div className="stop-body">
                  <div className="stop-address">
                    <MapPin size={14} className="icon-subtle" />
                    <span>{order?.deliveryAddress || stop.deliveryAddress || `${stop.latitude.toFixed(4)}, ${stop.longitude.toFixed(4)}`}</span>
                  </div>

                  {order && (
                    <div className="stop-specs-row">
                      <span>📦 {order.weightKg} kg</span>
                      <span>📐 {order.volumeM3} m³</span>
                    </div>
                  )}
                </div>

                {/* Acciones de la parada */}
                {!isDelivered ? (
                  <div className="stop-actions">
                    <button
                      type="button"
                      onClick={() => openNavigation(stop.latitude, stop.longitude)}
                      className="btn-navigate"
                    >
                      <Navigation size={15} /> Navegar (Waze / Maps)
                    </button>
                    <button
                      type="button"
                      onClick={() => setActiveStopModal(stop)}
                      className="btn-complete-delivery"
                    >
                      Confirmar Entrega <ChevronRight size={16} />
                    </button>
                  </div>
                ) : (
                  <div className="delivered-summary">
                    <FileCheck size={14} className="text-success" />
                    <span>Prueba de Entrega (PoD) subida a S3</span>
                  </div>
                )}
              </div>
            );
          })}
        </div>

        {/* Modal de Confirmación de Entrega (Proof of Delivery) */}
        {activeStopModal && (
          <div className="modal-backdrop">
            <div className="modal-sheet">
              <div className="modal-header">
                <div>
                  <h4 className="modal-title">Confirmar Parada #{activeStopModal.sequence}</h4>
                  <span className="modal-subtitle">{activeStopModal.order?.customerName || activeStopModal.customerName}</span>
                </div>
                <button
                  type="button"
                  onClick={() => setActiveStopModal(null)}
                  className="btn-close-modal"
                >
                  <X size={18} />
                </button>
              </div>

              <div className="modal-content">
                {/* 1. Firma Digital en Pantalla */}
                <SignaturePad onSave={(data) => setSignatureData(data)} />

                {/* 2. Captura / Foto de Entrega */}
                <div className="photo-section">
                  <label className="section-label">
                    <Camera size={14} /> Foto del Paquete / Guía Firmada
                  </label>
                  {photoPreview ? (
                    <div className="photo-preview-box">
                      <img src={photoPreview} alt="Foto de entrega" className="photo-img" />
                      <button
                        type="button"
                        onClick={() => setPhotoPreview('')}
                        className="btn-remove-photo"
                      >
                        Cambiar foto
                      </button>
                    </div>
                  ) : (
                    <label className="upload-box">
                      <input
                        type="file"
                        accept="image/*"
                        capture="environment"
                        onChange={handlePhotoSelect}
                        style={{ display: 'none' }}
                      />
                      <Camera size={24} className="icon-camera" />
                      <span>Tomar foto con la cámara</span>
                      <small>Sube directo a S3 vía Presigned URL (0 costo de API)</small>
                    </label>
                  )}
                </div>

                {/* 3. Notas del conductor */}
                <div className="notes-section">
                  <label className="section-label">Observaciones (opcional):</label>
                  <input
                    type="text"
                    placeholder="Ej: Recibió guardia de recepción..."
                    value={notes}
                    onChange={(e) => setNotes(e.target.value)}
                    className="notes-input"
                  />
                </div>

                {/* Botón de Enviar a S3 */}
                <button
                  type="button"
                  disabled={isUploading}
                  onClick={handleConfirmDelivery}
                  className="btn-submit-delivery"
                >
                  {isUploading ? (
                    <span>Subiendo a AWS S3...</span>
                  ) : (
                    <>
                      <UploadCloud size={16} /> Finalizar Entrega con PoD
                    </>
                  )}
                </button>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};
