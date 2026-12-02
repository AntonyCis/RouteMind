import React, { useState, useMemo, useEffect } from 'react';
import {
  Route as RouteIcon,
  Search,
  Truck,
  User,
  Clock,
  MapPin,
  Printer,
  ExternalLink,
  CheckCircle2,
  Play,
  Flag,
  XCircle,
  RefreshCw,
  FileCheck,
  X
} from 'lucide-react';
import type { RoutePlan, Vehicle, Driver, DeliveryOrder } from '../types';
import { MapComponent } from './MapComponent';

interface RouteHistoryViewProps {
  routes: RoutePlan[];
  vehicles: Vehicle[];
  drivers: Driver[];
  orders: DeliveryOrder[];
  tenantName: string;
  isLoading: boolean;
  onRefreshRoutes: (filters?: { status?: string; driverId?: string; vehicleId?: string }) => void;
  onReopenRoute: (route: RoutePlan, targetTab: 'dispatch' | 'driver') => void;
  onUpdateRouteStatus: (routeId: string, status: RoutePlan['status']) => void;
}

const STATUS_LABELS: Record<RoutePlan['status'], string> = {
  Draft: 'Borrador',
  Scheduled: 'Programada',
  InProgress: 'En Ruta',
  Completed: 'Completada',
  Cancelled: 'Cancelada'
};

export const RouteHistoryView: React.FC<RouteHistoryViewProps> = ({
  routes,
  vehicles,
  drivers,
  orders,
  tenantName,
  isLoading,
  onRefreshRoutes,
  onReopenRoute,
  onUpdateRouteStatus
}) => {
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [driverFilter, setDriverFilter] = useState<string>('');
  const [vehicleFilter, setVehicleFilter] = useState<string>('');
  const [searchQuery, setSearchQuery] = useState<string>('');
  const [selectedRouteId, setSelectedRouteId] = useState<string>(routes[0]?.id || '');
  const [isPrintModalOpen, setIsPrintModalOpen] = useState<boolean>(false);

  useEffect(() => {
    if (routes.length > 0 && !routes.some((r) => r.id === selectedRouteId)) {
      setSelectedRouteId(routes[0].id);
    }
  }, [routes, selectedRouteId]);

  const enrichedRoutes = useMemo(() => {
    return routes.map((route) => {
      const vehicle = vehicles.find((v) => v.id === route.vehicleId);
      const driver = drivers.find((d) => d.id === route.driverId);

      const enrichedStops = route.stops.map((stop) => {
        const matchedOrder = stop.order || orders.find((o) => o.id === stop.deliveryOrderId);
        return {
          ...stop,
          order: matchedOrder,
          orderCode: stop.orderCode || matchedOrder?.orderCode,
          customerName: stop.customerName || matchedOrder?.customerName,
          deliveryAddress: stop.deliveryAddress || matchedOrder?.deliveryAddress
        };
      });

      return {
        ...route,
        vehiclePlate: route.vehiclePlate || vehicle?.plateNumber || 'Sin asignar',
        driverName: route.driverName || (driver ? `${driver.firstName} ${driver.lastName}` : 'Sin asignar'),
        stops: enrichedStops
      };
    });
  }, [routes, vehicles, drivers, orders]);

  const filteredRoutes = useMemo(() => {
    return enrichedRoutes.filter((r) => {
      if (statusFilter && r.status !== statusFilter) return false;
      if (driverFilter && r.driverId !== driverFilter) return false;
      if (vehicleFilter && r.vehicleId !== vehicleFilter) return false;
      if (searchQuery.trim()) {
        const q = searchQuery.toLowerCase();
        const matchesName = r.name.toLowerCase().includes(q);
        const matchesPlate = (r.vehiclePlate || '').toLowerCase().includes(q);
        const matchesDriver = (r.driverName || '').toLowerCase().includes(q);
        if (!matchesName && !matchesPlate && !matchesDriver) return false;
      }
      return true;
    });
  }, [enrichedRoutes, statusFilter, driverFilter, vehicleFilter, searchQuery]);

  const selectedRoute =
    filteredRoutes.find((r) => r.id === selectedRouteId) ||
    filteredRoutes[0] ||
    null;

  const handleApplyServerFilters = (nextStatus: string, nextDriver: string, nextVehicle: string) => {
    onRefreshRoutes({
      status: nextStatus || undefined,
      driverId: nextDriver || undefined,
      vehicleId: nextVehicle || undefined
    });
  };

  const handlePrint = () => {
    window.print();
  };

  return (
    <div className="history-grid">
      {/* Columna Izquierda: Filtros + Lista de Rutas */}
      <div className="history-sidebar no-print">
        <div className="card">
          <div className="card-header-flex">
            <h3 className="card-title" style={{ marginBottom: 0 }}>
              <RouteIcon size={18} className="text-primary" /> Historial y Rutas en Vivo
            </h3>
            <button
              type="button"
              onClick={() => handleApplyServerFilters(statusFilter, driverFilter, vehicleFilter)}
              className="btn-refresh"
              title="Actualizar rutas desde PostgreSQL"
            >
              <RefreshCw size={13} className={isLoading ? 'spin' : ''} />
            </button>
          </div>

          {/* Buscador */}
          <div className="search-box">
            <Search size={14} className="icon-subtle" />
            <input
              type="text"
              placeholder="Buscar por ruta, placa o conductor..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              className="search-input"
            />
          </div>

          {/* Filtros */}
          <div className="filters-grid">
            <select
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                handleApplyServerFilters(e.target.value, driverFilter, vehicleFilter);
              }}
              className="select-input"
            >
              <option value="">Estado: Todos</option>
              <option value="Scheduled">Programada</option>
              <option value="InProgress">En Ruta</option>
              <option value="Completed">Completada</option>
              <option value="Cancelled">Cancelada</option>
            </select>

            <select
              value={driverFilter}
              onChange={(e) => {
                setDriverFilter(e.target.value);
                handleApplyServerFilters(statusFilter, e.target.value, vehicleFilter);
              }}
              className="select-input"
            >
              <option value="">Conductor: Todos</option>
              {drivers.map((d) => (
                <option key={d.id} value={d.id}>
                  {d.firstName} {d.lastName}
                </option>
              ))}
            </select>

            <select
              value={vehicleFilter}
              onChange={(e) => {
                setVehicleFilter(e.target.value);
                handleApplyServerFilters(statusFilter, driverFilter, e.target.value);
              }}
              className="select-input"
            >
              <option value="">Vehículo: Todos</option>
              {vehicles.map((v) => (
                <option key={v.id} value={v.id}>
                  {v.plateNumber} - {v.model}
                </option>
              ))}
            </select>
          </div>
        </div>

        {/* Lista de planes de ruta */}
        <div className="history-list">
          {filteredRoutes.length === 0 ? (
            <div className="empty-history-card">
              <RouteIcon size={32} className="icon-empty" />
              <p>No se encontraron rutas con los filtros seleccionados.</p>
              <small>Optimiza una ruta en el Panel de Despacho para verla aquí.</small>
            </div>
          ) : (
            filteredRoutes.map((route) => {
              const deliveredCount = route.stops.filter((s) => s.status === 'Delivered').length;
              const totalStops = route.stops.length;
              const pct = totalStops > 0 ? Math.round((deliveredCount / totalStops) * 100) : 0;
              const isSelected = selectedRoute?.id === route.id;

              return (
                <div
                  key={route.id}
                  onClick={() => setSelectedRouteId(route.id)}
                  className={`history-item ${isSelected ? 'history-item-active' : ''}`}
                >
                  <div className="history-item-top">
                    <span className="history-route-name">{route.name}</span>
                    <span className={`route-status-badge status-${route.status.toLowerCase()}`}>
                      {STATUS_LABELS[route.status]}
                    </span>
                  </div>

                  <div className="history-item-meta">
                    <span><Truck size={12} /> {route.vehiclePlate}</span>
                    <span><User size={12} /> {route.driverName}</span>
                  </div>

                  <div className="history-item-meta">
                    <span><MapPin size={12} /> {route.totalEstimatedDistanceKm} km</span>
                    <span><Clock size={12} /> ~{route.totalEstimatedDurationMinutes} min</span>
                    <span>{new Date(route.scheduledDateUtc).toLocaleDateString()}</span>
                  </div>

                  <div className="history-progress-row">
                    <div className="progress-container" style={{ flex: 1, marginBottom: 0 }}>
                      <div className="progress-bar" style={{ width: `${pct}%` }} />
                    </div>
                    <span className="history-progress-label">
                      {deliveredCount}/{totalStops} ({pct}%)
                    </span>
                  </div>
                </div>
              );
            })
          )}
        </div>
      </div>

      {/* Columna Derecha: Detalle en Vivo + Mapa + Hoja de Ruta Imprimible */}
      <div className="history-main">
        {selectedRoute ? (
          <>
            {/* Barra superior de acciones y detalle */}
            <div className="route-banner no-print">
              <div className="route-banner-info">
                <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                  <span className="route-name">{selectedRoute.name}</span>
                  <span className={`route-status-badge status-${selectedRoute.status.toLowerCase()}`}>
                    {STATUS_LABELS[selectedRoute.status]}
                  </span>
                </div>
                <span className="route-meta">
                  Vehículo: <strong>{selectedRoute.vehiclePlate}</strong> • Conductor: <strong>{selectedRoute.driverName}</strong> • {selectedRoute.totalEstimatedDistanceKm} km (~{selectedRoute.totalEstimatedDurationMinutes} min)
                </span>
              </div>

              <div className="history-actions">
                {selectedRoute.status === 'Scheduled' && (
                  <button
                    type="button"
                    onClick={() => onUpdateRouteStatus(selectedRoute.id, 'InProgress')}
                    className="btn-action-info"
                  >
                    <Play size={13} /> Iniciar Ruta
                  </button>
                )}

                {selectedRoute.status === 'InProgress' && (
                  <button
                    type="button"
                    onClick={() => onUpdateRouteStatus(selectedRoute.id, 'Completed')}
                    className="btn-action-success"
                  >
                    <Flag size={13} /> Completar
                  </button>
                )}

                {(selectedRoute.status === 'Scheduled' || selectedRoute.status === 'InProgress') && (
                  <button
                    type="button"
                    onClick={() => onUpdateRouteStatus(selectedRoute.id, 'Cancelled')}
                    className="btn-action-danger"
                    title="Cancelar ruta y liberar vehículo/conductor"
                  >
                    <XCircle size={13} /> Cancelar
                  </button>
                )}

                <button
                  type="button"
                  onClick={() => onReopenRoute(selectedRoute, 'driver')}
                  className="btn-action-primary"
                  title="Cargar esta ruta en la vista activa de Conductor"
                >
                  <ExternalLink size={13} /> Reabrir en App Conductor
                </button>

                <button
                  type="button"
                  onClick={() => setIsPrintModalOpen(true)}
                  className="btn-action-outline"
                >
                  <Printer size={13} /> Imprimir Hoja de Ruta
                </button>
              </div>
            </div>

            {/* Split horizontal: Mapa en vivo + Timeline secuencial de paradas */}
            <div className="history-detail-split no-print">
              <div className="history-map-pane">
                <MapComponent stops={selectedRoute.stops} />
              </div>

              <div className="history-stops-pane">
                <h4 className="stops-pane-title">
                  Secuencia de Paradas ({selectedRoute.stops.filter((s) => s.status === 'Delivered').length} / {selectedRoute.stops.length} entregadas)
                </h4>
                <div className="timeline-list">
                  {selectedRoute.stops.map((stop) => {
                    const isDelivered = stop.status === 'Delivered';
                    return (
                      <div
                        key={stop.id}
                        className={`timeline-card ${isDelivered ? 'timeline-delivered' : ''}`}
                      >
                        <div className="timeline-seq">
                          {isDelivered ? <CheckCircle2 size={15} /> : stop.sequence}
                        </div>
                        <div className="timeline-content">
                          <div className="timeline-header">
                            <strong>{stop.customerName || `Parada #${stop.sequence}`}</strong>
                            <span className="order-code">{stop.orderCode || ''}</span>
                          </div>
                          <div className="timeline-address">
                            <MapPin size={11} /> {stop.deliveryAddress || `${stop.latitude.toFixed(4)}, ${stop.longitude.toFixed(4)}`}
                          </div>
                          {isDelivered ? (
                            <div className="timeline-pod">
                              <FileCheck size={12} /> Entregado {stop.notes ? `• "${stop.notes}"` : ''}
                            </div>
                          ) : (
                            <div className="timeline-pending">Pendiente de entrega</div>
                          )}
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>
            </div>

            {/* Modal / Hoja de Ruta Imprimible */}
            {isPrintModalOpen && (
              <div className="auth-modal-backdrop print-overlay">
                <div className="print-sheet-card">
                  <div className="print-toolbar no-print">
                    <strong>Vista Previa — Hoja de Ruta</strong>
                    <div style={{ display: 'flex', gap: 8 }}>
                      <button type="button" onClick={handlePrint} className="btn-action-primary">
                        <Printer size={14} /> Imprimir / Guardar PDF
                      </button>
                      <button
                        type="button"
                        onClick={() => setIsPrintModalOpen(false)}
                        className="btn-close-modal"
                      >
                        <X size={20} />
                      </button>
                    </div>
                  </div>

                  {/* Documento Imprimible */}
                  <div className="printable-manifest">
                    <div className="manifest-header">
                      <div>
                        <h2>RouteMind — Hoja de Ruta de Despacho</h2>
                        <p>{tenantName}</p>
                      </div>
                      <div className="manifest-meta-right">
                        <div><strong>Ruta:</strong> {selectedRoute.name}</div>
                        <div><strong>Estado:</strong> {STATUS_LABELS[selectedRoute.status]}</div>
                        <div><strong>Fecha:</strong> {new Date(selectedRoute.scheduledDateUtc).toLocaleString()}</div>
                      </div>
                    </div>

                    <div className="manifest-summary-bar">
                      <div><strong>Vehículo:</strong> {selectedRoute.vehiclePlate}</div>
                      <div><strong>Conductor:</strong> {selectedRoute.driverName}</div>
                      <div><strong>Distancia Est.:</strong> {selectedRoute.totalEstimatedDistanceKm} km</div>
                      <div><strong>Duración Est.:</strong> ~{selectedRoute.totalEstimatedDurationMinutes} min</div>
                    </div>

                    <table className="manifest-table">
                      <thead>
                        <tr>
                          <th>#</th>
                          <th>Pedido</th>
                          <th>Cliente</th>
                          <th>Dirección de Entrega</th>
                          <th>Peso / Vol.</th>
                          <th>Estado</th>
                          <th>Firma / Conformidad</th>
                        </tr>
                      </thead>
                      <tbody>
                        {selectedRoute.stops.map((stop) => (
                          <tr key={stop.id}>
                            <td><strong>{stop.sequence}</strong></td>
                            <td>{stop.orderCode || '-'}</td>
                            <td>{stop.customerName || '-'}</td>
                            <td>{stop.deliveryAddress || `${stop.latitude.toFixed(4)}, ${stop.longitude.toFixed(4)}`}</td>
                            <td>
                              {stop.order ? `${stop.order.weightKg} kg / ${stop.order.volumeM3} m³` : '-'}
                            </td>
                            <td>{stop.status === 'Delivered' ? 'Entregado ✓' : 'Pendiente'}</td>
                            <td className="signature-cell">
                              {stop.notes ? stop.notes : '__________________'}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>

                    <div className="manifest-footer">
                      <div>Firma del Despachador: _______________________</div>
                      <div>Firma del Conductor: _______________________</div>
                    </div>
                  </div>
                </div>
              </div>
            )}
          </>
        ) : (
          <div className="empty-driver-state">
            <RouteIcon size={48} className="icon-empty" />
            <h3>Sin rutas seleccionadas</h3>
            <p>
              Crea una nueva ruta desde el <strong>Panel de Despacho</strong> o ajusta los filtros de búsqueda.
            </p>
          </div>
        )}
      </div>
    </div>
  );
};
