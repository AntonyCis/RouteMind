import React, { useState, useRef } from 'react';
import {
  FileSpreadsheet,
  UploadCloud,
  Download,
  X,
  CheckCircle2,
  AlertCircle,
  Trash2,
  ArrowRight
} from 'lucide-react';
import { api } from '../services/api';
import type { BulkCreateOrdersResponse, CreateOrderPayload } from '../types';
import {
  parseOrdersFile,
  downloadOrdersTemplate,
  type ParsedOrderRow
} from '../utils/orderImportParser';

interface BulkImportModalProps {
  isOpen: boolean;
  onClose: () => void;
  onImportSuccess: (importedOrders: CreateOrderPayload[], isOfflineFallback: boolean) => void;
}

export const BulkImportModal: React.FC<BulkImportModalProps> = ({
  isOpen,
  onClose,
  onImportSuccess
}) => {
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [isDragging, setIsDragging] = useState(false);
  const [fileName, setFileName] = useState<string | null>(null);
  const [parsedRows, setParsedRows] = useState<ParsedOrderRow[]>([]);
  const [isParsing, setIsParsing] = useState(false);
  const [isUploading, setIsUploading] = useState(false);
  const [parseError, setParseError] = useState<string | null>(null);
  const [uploadResult, setUploadResult] = useState<BulkCreateOrdersResponse | null>(null);

  if (!isOpen) return null;

  const validRows = parsedRows.filter((r) => r.isValid);
  const invalidRows = parsedRows.filter((r) => !r.isValid);

  const resetState = () => {
    setFileName(null);
    setParsedRows([]);
    setParseError(null);
    setUploadResult(null);
    if (fileInputRef.current) {
      fileInputRef.current.value = '';
    }
  };

  const handleClose = () => {
    resetState();
    onClose();
  };

  const processFile = async (file: File) => {
    const ext = file.name.split('.').pop()?.toLowerCase();
    if (!ext || !['csv', 'xlsx', 'xls'].includes(ext)) {
      setParseError('Formato no soportado. Selecciona un archivo .xlsx, .xls o .csv.');
      return;
    }

    setIsParsing(true);
    setParseError(null);
    setUploadResult(null);
    setFileName(file.name);

    try {
      const rows = await parseOrdersFile(file);
      if (rows.length === 0) {
        setParseError('El archivo no contiene filas con datos.');
      }
      setParsedRows(rows);
    } catch {
      setParseError('No se pudo leer el archivo. Verifica que sea un Excel o CSV válido.');
      setParsedRows([]);
    } finally {
      setIsParsing(false);
    }
  };

  const handleDrop = (e: React.DragEvent<HTMLDivElement>) => {
    e.preventDefault();
    setIsDragging(false);
    const file = e.dataTransfer.files?.[0];
    if (file) {
      processFile(file);
    }
  };

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (file) {
      processFile(file);
    }
  };

  const handleImport = async () => {
    if (validRows.length === 0) return;

    setIsUploading(true);
    setParseError(null);

    const payloads = validRows.map((r) => r.payload);
    const result = await api.bulkCreateOrders(payloads);

    if (result.success && result.data) {
      setUploadResult(result.data);
      onImportSuccess(payloads, Boolean(result.isOfflineFallback));

      if (result.data.totalFailed === 0) {
        setTimeout(() => {
          handleClose();
        }, 1200);
      }
    } else {
      setParseError(result.error || 'Error al importar pedidos en el servidor.');
    }

    setIsUploading(false);
  };

  return (
    <div className="auth-modal-backdrop">
      <div className="bulk-modal-card">
        <div className="auth-modal-header">
          <div>
            <h3 className="auth-title">
              <FileSpreadsheet size={18} className="text-primary" style={{ verticalAlign: 'middle', marginRight: 6 }} />
              Carga Masiva de Pedidos (Excel / CSV)
            </h3>
            <span className="auth-subtitle">
              Arrastra tu hoja de cálculo con entregas para validarlas e importarlas al instante
            </span>
          </div>
          <button type="button" onClick={handleClose} className="btn-close-modal">
            <X size={20} />
          </button>
        </div>

        {/* Barra de plantillas descargables */}
        <div className="template-bar">
          <span className="template-hint">¿No tienes el formato? Descarga una plantilla de ejemplo:</span>
          <div className="template-actions">
            <button
              type="button"
              onClick={() => downloadOrdersTemplate('xlsx')}
              className="btn-template"
            >
              <Download size={13} /> Plantilla .XLSX
            </button>
            <button
              type="button"
              onClick={() => downloadOrdersTemplate('csv')}
              className="btn-template"
            >
              <Download size={13} /> Plantilla .CSV
            </button>
          </div>
        </div>

        {/* Zona Drag & Drop */}
        {parsedRows.length === 0 && (
          <div
            className={`dropzone ${isDragging ? 'dropzone-active' : ''}`}
            onDragOver={(e) => {
              e.preventDefault();
              setIsDragging(true);
            }}
            onDragLeave={() => setIsDragging(false)}
            onDrop={handleDrop}
            onClick={() => fileInputRef.current?.click()}
          >
            <input
              ref={fileInputRef}
              type="file"
              accept=".csv,.xlsx,.xls"
              onChange={handleFileChange}
              style={{ display: 'none' }}
            />
            <UploadCloud size={36} className="text-primary" />
            <div className="dropzone-title">
              {isParsing ? 'Analizando archivo...' : 'Arrastra tu archivo Excel (.xlsx) o CSV aquí'}
            </div>
            <div className="dropzone-subtitle">
              o haz clic para seleccionar desde tu equipo • Columnas: Codigo, Cliente, Telefono, Direccion, Latitud, Longitud, PesoKg, VolumenM3
            </div>
          </div>
        )}

        {/* Errores de lectura */}
        {parseError && (
          <div className="auth-alert error" style={{ marginTop: 12 }}>
            <AlertCircle size={16} />
            <span>{parseError}</span>
          </div>
        )}

        {/* Resultado del servidor */}
        {uploadResult && (
          <div className={`auth-alert ${uploadResult.totalFailed > 0 ? 'warning' : 'success'}`} style={{ marginTop: 12 }}>
            <CheckCircle2 size={16} />
            <div>
              <strong>Importación completada:</strong> {uploadResult.totalImported} de {uploadResult.totalReceived} pedidos importados.
              {uploadResult.totalFailed > 0 && (
                <ul className="import-errors-list">
                  {uploadResult.errors.slice(0, 5).map((err, idx) => (
                    <li key={idx}>{err}</li>
                  ))}
                </ul>
              )}
            </div>
          </div>
        )}

        {/* Vista previa de filas leídas */}
        {parsedRows.length > 0 && (
          <div className="preview-section">
            <div className="preview-summary">
              <div className="preview-file-info">
                <FileSpreadsheet size={15} className="text-primary" />
                <strong>{fileName}</strong>
                <span className="pill-neutral">{parsedRows.length} filas</span>
                <span className="pill-valid">{validRows.length} válidas</span>
                {invalidRows.length > 0 && (
                  <span className="pill-invalid">{invalidRows.length} con error</span>
                )}
              </div>
              <button type="button" onClick={resetState} className="btn-clear-file">
                <Trash2 size={13} /> Cambiar archivo
              </button>
            </div>

            <div className="preview-table-wrapper">
              <table className="preview-table">
                <thead>
                  <tr>
                    <th>#</th>
                    <th>Código</th>
                    <th>Cliente</th>
                    <th>Dirección</th>
                    <th>Coordenadas</th>
                    <th>Carga</th>
                    <th>Estado</th>
                  </tr>
                </thead>
                <tbody>
                  {parsedRows.map((row) => (
                    <tr key={row.rowNumber} className={row.isValid ? '' : 'row-invalid'}>
                      <td>{row.rowNumber}</td>
                      <td className="font-mono">{row.payload.orderCode || '-'}</td>
                      <td>{row.payload.customerName || '-'}</td>
                      <td className="truncate-cell" title={row.payload.deliveryAddress}>
                        {row.payload.deliveryAddress || '-'}
                      </td>
                      <td className="font-mono">
                        {row.payload.latitude.toFixed(4)}, {row.payload.longitude.toFixed(4)}
                      </td>
                      <td>
                        {row.payload.weightKg}kg / {row.payload.volumeM3}m³
                      </td>
                      <td>
                        {row.isValid ? (
                          <span className="status-ok">
                            <CheckCircle2 size={12} /> Listo
                          </span>
                        ) : (
                          <span className="status-err" title={row.errors.join(', ')}>
                            <AlertCircle size={12} /> {row.errors[0]}
                          </span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="bulk-footer">
              <button type="button" onClick={handleClose} className="btn-secondary">
                Cancelar
              </button>
              <button
                type="button"
                disabled={validRows.length === 0 || isUploading}
                onClick={handleImport}
                className="btn-primary"
                style={{ width: 'auto', padding: '10px 20px' }}
              >
                {isUploading ? 'Enviando a .NET 11...' : (
                  <>
                    Importar {validRows.length} pedidos válidos <ArrowRight size={15} />
                  </>
                )}
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};
