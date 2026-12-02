import React, { useState, useEffect } from 'react';
import { Truck, Package, Zap, CheckCircle2, Clock, MapPin, AlertTriangle, FileSpreadsheet } from 'lucide-react';
import type { Vehicle, Driver, DeliveryOrder, RoutePlan, RouteStop } from '../types';
import { MapComponent } from './MapComponent';

interface DispatchDashboardProps {
  vehicles: Vehicle[];
  drivers: Driver[];
  orders: DeliveryOrder[];
  activeRoute: RoutePlan | null;
  onOptimizeRoute: (vehicleId: string, driverId: string, selectedOrders: DeliveryOrder[]) => void;
  onOpenBulkImport: () => void;
}

export const DispatchDashboard: React.FC<DispatchDashboardProps> = ({
  vehicles,
  drivers,
  orders,
  activeRoute,
  onOptimizeRoute,
  onOpenBulkImport
}) => {
  const [selectedVehicleId, setSelectedVehicleId] = useState<string>(vehicles[0]?.id || '');
  const [selectedDriverId, setSelectedDriverId] = useState<string>(drivers[0]?.id || '');
  const [selectedOrderIds, setSelectedOrderIds] = useState<Set<string>>(
    new Set(orders.filter((o) => o.status === 'Pending').map((o) => o.id))
  );

  // Sincronizar selección cuando cambian los datos desde la API o tras una carga masiva
  useEffect(() => {
    if (vehicles.length > 0 && !vehicles.some((v) => v.id === selectedVehicleId)) {
      setSelectedVehicleId(vehicles[0].id);
    }
  }, [vehicles, selectedVehicleId]);

  useEffect(() => {
    if (drivers.length > 0 && !drivers.some((d) => d.id === selectedDriverId)) {
      setSelectedDriverId(drivers[0].id);
    }
  }, [drivers, selectedDriverId]);

  useEffect(() => {
    setSelectedOrderIds(new Set(orders.filter((o) => o.status !== 'Delivered').map((o) => o.id)));
  }, [orders]);

  const selectedVehicle = vehicles.find((v) => v.id === selectedVehicleId);
  const selectedDriver = drivers.find((d) => d.id === selectedDriverId);

  const selectedOrdersList = orders.filter((o) => selectedOrderIds.has(o.id));
  const totalWeight = selectedOrdersList.reduce((acc, o) => acc + o.weightKg, 0);
  const totalVolume = selectedOrdersList.reduce((acc, o) => acc + o.volumeM3, 0);

  const isWeightOver = selectedVehicle ? totalWeight > selectedVehicle.maxWeightKg : false;
  const isVolumeOver = selectedVehicle ? totalVolume > selectedVehicle.maxVolumeM3 : false;
  const isOverCapacity = isWeightOver || isVolumeOver;

  const toggleOrder = (orderId: string) => {
    setSelectedOrderIds((prev) => {
      const next = new Set(prev);
      if (next.has(orderId)) {
        next.delete(orderId);
      } else {
        next.add(orderId);
      }
      return next;
    });
  };

  const handleOptimize = () => {
    if (selectedOrdersList.length === 0 || isOverCapacity) return;
    onOptimizeRoute(selectedVehicleId, selectedDriverId, selectedOrdersList);
  };

  const displayStops: RouteStop[] = activeRoute
    ? activeRoute.stops
    : selectedOrdersList.map((o, idx) => ({
        id: `preview-${o.id}`,
        deliveryOrderId: o.id,
        sequence: idx + 1,
        latitude: o.latitude,
        longitude: o.longitude,
        status: 'Pending',
        order: o
      }));

  return (
    <div className="dashboard-grid">
      {/* Columna Izquierda: Panel de Control & Configuración de Despacho */}
      <div className="dashboard-sidebar">
        {/* Métricas Resumen */}
        <div className="metrics-row">
          <div className="metric-card">
            <span className="metric-label">Pedidos Pendientes</span>
            <span className="metric-value">{orders.filter((o) => o.status === 'Pending').length}</span>
          </div>
          <div className="metric-card">
            <span className="metric-label">Vehículos Activos</span>
            <span className="metric-value">{vehicles.length}</span>
          </div>
          <div className="metric-card">
            <span className="metric-label">Conductores</span>
            <span className="metric-value">{drivers.length}</span>
          </div>
        </div>

        {/* Asignación de Recursos */}
        <div className="card">
          <h3 className="card-title">
            <Truck size={18} className="text-primary" /> Asignación de Recursos
          </h3>

          <div className="form-group">
            <label className="label">Vehículo de Reparto:</label>
            <select
              value={selectedVehicleId}
              onChange={(e) => setSelectedVehicleId(e.target.value)}
              className="select-input"
            >
              {vehicles.map((v) => (
                <option key={v.id} value={v.id}>
                  {v.plateNumber} - {v.model} (Máx: {v.maxWeightKg}kg / {v.maxVolumeM3}m³)
                </option>
              ))}
            </select>
          </div>

          <div className="form-group">
            <label className="label">Conductor Asignado:</label>
            <select
              value={selectedDriverId}
              onChange={(e) => setSelectedDriverId(e.target.value)}
              className="select-input"
            >
              {drivers.map((d) => (
                <option key={d.id} value={d.id}>
                  {d.firstName} {d.lastName} ({d.status === 'Available' ? 'Disponible' : d.status})
                </option>
              ))}
            </select>
          </div>

          {/* Medidor de Capacidad en Tiempo Real */}
          {selectedVehicle && (
            <div className={`capacity-box ${isOverCapacity ? 'capacity-alert' : ''}`}>
              <div className="capacity-header">
                <span>Capacidad Utilizada ({selectedOrdersList.length} pedidos)</span>
                {isOverCapacity && (
                  <span className="alert-badge">
                    <AlertTriangle size={12} /> Sobrecarga
                  </span>
                )}
              </div>
              <div className="capacity-bar-container">
                <div
                  className={`capacity-bar ${isWeightOver ? 'bar-danger' : 'bar-normal'}`}
                  style={{ width: `${Math.min(100, (totalWeight / selectedVehicle.maxWeightKg) * 100)}%` }}
                />
              </div>
              <div className="capacity-details">
                <span>Peso: {totalWeight.toFixed(1)} / {selectedVehicle.maxWeightKg} kg</span>
                <span>Vol: {totalVolume.toFixed(2)} / {selectedVehicle.maxVolumeM3} m³</span>
              </div>
            </div>
          )}

          {/* Botón de Optimización */}
          <button
            onClick={handleOptimize}
            disabled={selectedOrdersList.length === 0 || isOverCapacity}
            className="btn-primary"
          >
            <Zap size={16} /> Optimizar Ruta con .NET 11 (2-Opt TSP)
          </button>
        </div>

        {/* Lista de Pedidos a Entregar */}
        <div className="card">
          <div className="card-header-flex">
            <h3 className="card-title" style={{ marginBottom: 0 }}>
              <Package size={18} className="text-primary" /> Pedidos Disponibles
            </h3>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                onClick={onOpenBulkImport}
                className="btn-import-excel"
                title="Importar pedidos masivamente desde Excel o CSV"
              >
                <FileSpreadsheet size={13} /> Importar Excel/CSV
              </button>
              <span className="badge-count">{selectedOrdersList.length}</span>
            </div>
          </div>

          <div className="order-list">
            {orders.map((order) => {
              const isSelected = selectedOrderIds.has(order.id);
              const isDelivered = order.status === 'Delivered';

              return (
                <div
                  key={order.id}
                  onClick={() => !isDelivered && toggleOrder(order.id)}
                  className={`order-item ${isSelected ? 'order-selected' : ''} ${isDelivered ? 'order-delivered' : ''}`}
                >
                  <input
                    type="checkbox"
                    checked={isSelected}
                    disabled={isDelivered}
                    onChange={() => {}}
                    className="checkbox"
                  />
                  <div className="order-info">
                    <div className="order-code-row">
                      <span className="order-code">{order.orderCode}</span>
                      {isDelivered ? (
                        <span className="badge-delivered"><CheckCircle2 size={12} /> Entregado</span>
                      ) : (
                        <span className="badge-pending">Pendiente</span>
                      )}
                    </div>
                    <div className="order-customer">{order.customerName}</div>
                    <div className="order-address">
                      <MapPin size={12} /> {order.deliveryAddress}
                    </div>
                    <div className="order-specs">
                      <span>{order.weightKg} kg</span> • <span>{order.volumeM3} m³</span>
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      </div>

      {/* Columna Derecha: Mapa Interactivo y Hoja de Ruta */}
      <div className="dashboard-main">
        {/* Banner de Ruta Activa */}
        {activeRoute && (
          <div className="route-banner">
            <div className="route-banner-info">
              <span className="route-name">⚡ {activeRoute.name}</span>
              <span className="route-meta">
                Vehículo: <strong>{selectedVehicle?.plateNumber}</strong> • Conductor: <strong>{selectedDriver?.firstName} {selectedDriver?.lastName}</strong>
              </span>
            </div>
            <div className="route-banner-stats">
              <div className="stat-pill">
                <MapPin size={14} /> {activeRoute.totalEstimatedDistanceKm} km estimados
              </div>
              <div className="stat-pill">
                <Clock size={14} /> ~{activeRoute.totalEstimatedDurationMinutes} min viaje
              </div>
              <div className="stat-pill highlight">
                {activeRoute.stops.filter((s) => s.status === 'Delivered').length} / {activeRoute.stops.length} completadas
              </div>
            </div>
          </div>
        )}

        {/* Mapa Interactivo con Leaflet + OpenStreetMap (Costo $0) */}
        <div className="map-wrapper">
          <MapComponent stops={displayStops} />
        </div>
      </div>
    </div>
  );
};
