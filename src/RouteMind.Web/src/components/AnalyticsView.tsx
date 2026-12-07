import React, { useState, useEffect, useMemo } from 'react';
import {
  BarChart3,
  CheckCircle2,
  MapPin,
  Truck,
  User,
  Download,
  RefreshCw,
  Route as RouteIcon,
  Gauge,
  Calendar
} from 'lucide-react';
import * as XLSX from 'xlsx';
import type {
  DashboardMetrics,
  DeliveryOrder,
  Driver,
  RoutePlan,
  Vehicle
} from '../types';
import { api } from '../services/api';

interface AnalyticsViewProps {
  orders: DeliveryOrder[];
  routes: RoutePlan[];
  vehicles: Vehicle[];
  drivers: Driver[];
  isApiOnline: boolean;
}

type DateRangePreset = 'all' | 'today' | '7d' | '30d';

function getDateRangeParams(preset: DateRangePreset): { fromUtc?: string; toUtc?: string } {
  if (preset === 'all') return {};
  const now = new Date();
  const toUtc = now.toISOString();
  const from = new Date(now);

  if (preset === 'today') {
    from.setUTCHours(0, 0, 0, 0);
  } else if (preset === '7d') {
    from.setUTCDate(from.getUTCDate() - 7);
  } else if (preset === '30d') {
    from.setUTCDate(from.getUTCDate() - 30);
  }

  return { fromUtc: from.toISOString(), toUtc };
}

function computeLocalMetrics(
  orders: DeliveryOrder[],
  routes: RoutePlan[],
  vehicles: Vehicle[],
  drivers: Driver[]
): DashboardMetrics {
  const totalOrders = orders.length;
  const pendingOrders = orders.filter((o) => o.status === 'Pending').length;
  const assignedOrders = orders.filter((o) => o.status === 'Assigned' || o.status === 'InTransit').length;
  const deliveredOrders = orders.filter((o) => o.status === 'Delivered').length;
  const failedOrders = orders.filter((o) => o.status === 'Failed').length;
  const deliveryCompletionRatePercent =
    totalOrders > 0 ? Number(((deliveredOrders / totalOrders) * 100).toFixed(1)) : 0;

  const totalRoutes = routes.length;
  const scheduledRoutes = routes.filter((r) => r.status === 'Scheduled').length;
  const inProgressRoutes = routes.filter((r) => r.status === 'InProgress').length;
  const completedRoutes = routes.filter((r) => r.status === 'Completed').length;
  const cancelledRoutes = routes.filter((r) => r.status === 'Cancelled').length;

  const nonCancelled = routes.filter((r) => r.status !== 'Cancelled');
  const totalEstimatedDistanceKm = Number(
    nonCancelled.reduce((acc, r) => acc + r.totalEstimatedDistanceKm, 0).toFixed(2)
  );
  const totalEstimatedDurationMinutes = Math.round(
    nonCancelled.reduce((acc, r) => acc + r.totalEstimatedDurationMinutes, 0)
  );

  const totalWeightKg = Number(orders.reduce((acc, o) => acc + o.weightKg, 0).toFixed(2));
  const totalVolumeM3 = Number(orders.reduce((acc, o) => acc + o.volumeM3, 0).toFixed(2));

  const orderMap = new Map(orders.map((o) => [o.id, o]));
  const vehicleMap = new Map(vehicles.map((v) => [v.id, v]));

  const weightUtils: number[] = [];
  const volumeUtils: number[] = [];

  for (const r of nonCancelled) {
    const vehicle = vehicleMap.get(r.vehicleId);
    if (!vehicle) continue;
    let routeW = 0;
    let routeV = 0;
    for (const s of r.stops) {
      const ord = s.order || orderMap.get(s.deliveryOrderId);
      if (ord) {
        routeW += ord.weightKg;
        routeV += ord.volumeM3;
      }
    }
    if (vehicle.maxWeightKg > 0) weightUtils.push(Math.min(100, (routeW / vehicle.maxWeightKg) * 100));
    if (vehicle.maxVolumeM3 > 0) volumeUtils.push(Math.min(100, (routeV / vehicle.maxVolumeM3) * 100));
  }

  const averageWeightUtilizationPercent =
    weightUtils.length > 0 ? Number((weightUtils.reduce((a, b) => a + b, 0) / weightUtils.length).toFixed(1)) : 0;
  const averageVolumeUtilizationPercent =
    volumeUtils.length > 0 ? Number((volumeUtils.reduce((a, b) => a + b, 0) / volumeUtils.length).toFixed(1)) : 0;

  const driverPerformance = drivers
    .map((d) => {
      const dRoutes = nonCancelled.filter((r) => r.driverId === d.id);
      const totalStops = dRoutes.reduce((acc, r) => acc + r.stops.length, 0);
      const deliveredStops = dRoutes.reduce(
        (acc, r) => acc + r.stops.filter((s) => s.status === 'Delivered').length,
        0
      );
      return {
        driverId: d.id,
        driverName: `${d.firstName} ${d.lastName}`,
        status: d.status,
        totalRoutes: dRoutes.length,
        completedRoutes: dRoutes.filter((r) => r.status === 'Completed').length,
        totalDeliveriesCompleted: deliveredStops,
        totalDistanceKm: Number(dRoutes.reduce((acc, r) => acc + r.totalEstimatedDistanceKm, 0).toFixed(2)),
        completionRatePercent: totalStops > 0 ? Number(((deliveredStops / totalStops) * 100).toFixed(1)) : 0
      };
    })
    .sort((a, b) => b.totalDeliveriesCompleted - a.totalDeliveriesCompleted || b.totalRoutes - a.totalRoutes);

  const vehicleUtilization = vehicles
    .map((v) => {
      const vRoutes = nonCancelled.filter((r) => r.vehicleId === v.id);
      const routeWeightPcts = vRoutes.map((r) => {
        const w = r.stops.reduce((acc, s) => acc + (s.order?.weightKg ?? orderMap.get(s.deliveryOrderId)?.weightKg ?? 0), 0);
        return v.maxWeightKg > 0 ? Math.min(100, (w / v.maxWeightKg) * 100) : 0;
      });
      return {
        vehicleId: v.id,
        plateNumber: v.plateNumber,
        model: v.model,
        status: v.status,
        maxWeightKg: v.maxWeightKg,
        maxVolumeM3: v.maxVolumeM3,
        assignedRoutesCount: vRoutes.length,
        totalDistanceKm: Number(vRoutes.reduce((acc, r) => acc + r.totalEstimatedDistanceKm, 0).toFixed(2)),
        averageWeightUtilizationPercent:
          routeWeightPcts.length > 0
            ? Number((routeWeightPcts.reduce((a, b) => a + b, 0) / routeWeightPcts.length).toFixed(1))
            : 0
      };
    })
    .sort((a, b) => b.assignedRoutesCount - a.assignedRoutesCount || b.totalDistanceKm - a.totalDistanceKm);

  return {
    totalOrders,
    pendingOrders,
    assignedOrders,
    deliveredOrders,
    failedOrders,
    deliveryCompletionRatePercent,
    totalRoutes,
    scheduledRoutes,
    inProgressRoutes,
    completedRoutes,
    cancelledRoutes,
    totalEstimatedDistanceKm,
    totalEstimatedDurationMinutes,
    totalWeightKg,
    totalVolumeM3,
    averageWeightUtilizationPercent,
    averageVolumeUtilizationPercent,
    driverPerformance,
    vehicleUtilization
  };
}

export const AnalyticsView: React.FC<AnalyticsViewProps> = ({
  orders,
  routes,
  vehicles,
  drivers,
  isApiOnline
}) => {
  const [datePreset, setDatePreset] = useState<DateRangePreset>('all');
  const [serverMetrics, setServerMetrics] = useState<DashboardMetrics | null>(null);
  const [isLoading, setIsLoading] = useState(false);

  const fetchMetrics = async (preset: DateRangePreset) => {
    if (!isApiOnline) {
      setServerMetrics(null);
      return;
    }
    setIsLoading(true);
    const { fromUtc, toUtc } = getDateRangeParams(preset);
    const data = await api.getAnalyticsOverview(fromUtc, toUtc);
    setServerMetrics(data);
    setIsLoading(false);
  };

  useEffect(() => {
    fetchMetrics(datePreset);
  }, [datePreset, isApiOnline]);

  const metrics = useMemo(() => {
    if (serverMetrics) return serverMetrics;
    return computeLocalMetrics(orders, routes, vehicles, drivers);
  }, [serverMetrics, orders, routes, vehicles, drivers]);

  const handleExportCsv = () => {
    const summaryRows = [
      { Metrica: 'Pedidos Totales', Valor: metrics.totalOrders },
      { Metrica: 'Pedidos Entregados', Valor: metrics.deliveredOrders },
      { Metrica: 'Pedidos Pendientes', Valor: metrics.pendingOrders },
      { Metrica: 'Pedidos Asignados', Valor: metrics.assignedOrders },
      { Metrica: 'Tasa de Entregas (%)', Valor: metrics.deliveryCompletionRatePercent },
      { Metrica: 'Rutas Totales', Valor: metrics.totalRoutes },
      { Metrica: 'Rutas Completadas', Valor: metrics.completedRoutes },
      { Metrica: 'Distancia Planificada (km)', Valor: metrics.totalEstimatedDistanceKm },
      { Metrica: 'Duración Estimada (min)', Valor: metrics.totalEstimatedDurationMinutes },
      { Metrica: 'Utilización Promedio Peso (%)', Valor: metrics.averageWeightUtilizationPercent },
      { Metrica: 'Utilización Promedio Volumen (%)', Valor: metrics.averageVolumeUtilizationPercent }
    ];

    const workbook = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(workbook, XLSX.utils.json_to_sheet(summaryRows), 'ResumenKPIs');
    XLSX.utils.book_append_sheet(workbook, XLSX.utils.json_to_sheet(metrics.driverPerformance), 'Conductores');
    XLSX.utils.book_append_sheet(workbook, XLSX.utils.json_to_sheet(metrics.vehicleUtilization), 'Vehiculos');
    XLSX.writeFile(workbook, `reporte_routemind_${datePreset}.xlsx`);
  };

  const pendingPct = metrics.totalOrders > 0 ? (metrics.pendingOrders / metrics.totalOrders) * 100 : 0;
  const assignedPct = metrics.totalOrders > 0 ? (metrics.assignedOrders / metrics.totalOrders) * 100 : 0;
  const deliveredPct = metrics.totalOrders > 0 ? (metrics.deliveredOrders / metrics.totalOrders) * 100 : 0;
  const failedPct = metrics.totalOrders > 0 ? (metrics.failedOrders / metrics.totalOrders) * 100 : 0;

  return (
    <div className="analytics-container">
      {/* Cabecera y controles */}
      <div className="analytics-header">
        <div>
          <h2 className="analytics-title">
            <BarChart3 size={20} className="text-primary" /> Métricas y Reportes Operativos
          </h2>
          <span className="analytics-subtitle">
            Indicadores de cumplimiento de entregas, uso de flota y desempeño por conductor
          </span>
        </div>

        <div className="analytics-controls">
          <div className="date-filter-box">
            <Calendar size={14} className="text-primary" />
            <select
              value={datePreset}
              onChange={(e) => setDatePreset(e.target.value as DateRangePreset)}
              className="select-input"
              style={{ width: 170 }}
            >
              <option value="all">Todo el historial</option>
              <option value="today">Hoy</option>
              <option value="7d">Últimos 7 días</option>
              <option value="30d">Últimos 30 días</option>
            </select>
          </div>

          <button
            type="button"
            onClick={() => fetchMetrics(datePreset)}
            className="btn-refresh"
            title="Actualizar métricas"
          >
            <RefreshCw size={14} className={isLoading ? 'spin' : ''} />
          </button>

          <button type="button" onClick={handleExportCsv} className="btn-action-primary">
            <Download size={14} /> Exportar Excel (.XLSX)
          </button>
        </div>
      </div>

      {/* Fila de 4 KPIs Principales */}
      <div className="analytics-kpi-grid">
        <div className="analytics-kpi-card">
          <div className="kpi-icon-box kpi-emerald">
            <CheckCircle2 size={20} />
          </div>
          <div className="kpi-content">
            <span className="kpi-label">Cumplimiento de Entregas</span>
            <strong className="kpi-number">{metrics.deliveryCompletionRatePercent}%</strong>
            <span className="kpi-sub">
              {metrics.deliveredOrders} de {metrics.totalOrders} pedidos entregados
            </span>
          </div>
        </div>

        <div className="analytics-kpi-card">
          <div className="kpi-icon-box kpi-sky">
            <MapPin size={20} />
          </div>
          <div className="kpi-content">
            <span className="kpi-label">Distancia Planificada</span>
            <strong className="kpi-number">{metrics.totalEstimatedDistanceKm} km</strong>
            <span className="kpi-sub">
              ~{Math.floor(metrics.totalEstimatedDurationMinutes / 60)}h {metrics.totalEstimatedDurationMinutes % 60}m de viaje estimado
            </span>
          </div>
        </div>

        <div className="analytics-kpi-card">
          <div className="kpi-icon-box kpi-amber">
            <RouteIcon size={20} />
          </div>
          <div className="kpi-content">
            <span className="kpi-label">Rutas Ejecutadas</span>
            <strong className="kpi-number">
              {metrics.completedRoutes} / {metrics.totalRoutes}
            </strong>
            <span className="kpi-sub">
              {metrics.inProgressRoutes} en ruta • {metrics.scheduledRoutes} programadas
            </span>
          </div>
        </div>

        <div className="analytics-kpi-card">
          <div className="kpi-icon-box kpi-purple">
            <Gauge size={20} />
          </div>
          <div className="kpi-content">
            <span className="kpi-label">Utilización de Flota (Peso)</span>
            <strong className="kpi-number">{metrics.averageWeightUtilizationPercent}%</strong>
            <span className="kpi-sub">
              Volumen prom: {metrics.averageVolumeUtilizationPercent}% • Carga: {metrics.totalWeightKg} kg
            </span>
          </div>
        </div>
      </div>

      {/* Barra de Distribución de Pedidos */}
      <div className="card">
        <div className="card-header-flex">
          <h3 className="card-title" style={{ marginBottom: 0 }}>
            Distribución de Estados de Pedidos ({metrics.totalOrders} activos)
          </h3>
          <div className="distribution-legend">
            <span className="legend-item"><span className="dot-legend dot-delivered" /> Entregados ({metrics.deliveredOrders})</span>
            <span className="legend-item"><span className="dot-legend dot-assigned" /> En Ruta / Asignados ({metrics.assignedOrders})</span>
            <span className="legend-item"><span className="dot-legend dot-pending" /> Pendientes ({metrics.pendingOrders})</span>
            <span className="legend-item"><span className="dot-legend dot-failed" /> Fallidos ({metrics.failedOrders})</span>
          </div>
        </div>

        <div className="stacked-bar">
          {deliveredPct > 0 && <div className="stacked-seg seg-delivered" style={{ width: `${deliveredPct}%` }} />}
          {assignedPct > 0 && <div className="stacked-seg seg-assigned" style={{ width: `${assignedPct}%` }} />}
          {pendingPct > 0 && <div className="stacked-seg seg-pending" style={{ width: `${pendingPct}%` }} />}
          {failedPct > 0 && <div className="stacked-seg seg-failed" style={{ width: `${failedPct}%` }} />}
        </div>
      </div>

      {/* Tablas de Rendimiento: Conductores y Vehículos */}
      <div className="analytics-tables-grid">
        {/* Rendimiento por Conductor */}
        <div className="card">
          <h3 className="card-title">
            <User size={17} className="text-primary" /> Rendimiento por Conductor
          </h3>
          {metrics.driverPerformance.length === 0 ? (
            <p className="empty-table-hint">No hay conductores registrados.</p>
          ) : (
            <div className="analytics-table-wrap">
              <table className="analytics-table">
                <thead>
                  <tr>
                    <th>Conductor</th>
                    <th>Rutas</th>
                    <th>Entregas</th>
                    <th>Distancia</th>
                    <th>Cumplimiento</th>
                  </tr>
                </thead>
                <tbody>
                  {metrics.driverPerformance.map((d) => (
                    <tr key={d.driverId}>
                      <td>
                        <strong>{d.driverName}</strong>
                      </td>
                      <td>
                        {d.completedRoutes}/{d.totalRoutes}
                      </td>
                      <td>{d.totalDeliveriesCompleted}</td>
                      <td>{d.totalDistanceKm} km</td>
                      <td>
                        <div className="mini-bar-cell">
                          <div className="mini-bar-bg">
                            <div className="mini-bar-fill fill-emerald" style={{ width: `${d.completionRatePercent}%` }} />
                          </div>
                          <span>{d.completionRatePercent}%</span>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        {/* Utilización por Vehículo */}
        <div className="card">
          <h3 className="card-title">
            <Truck size={17} className="text-primary" /> Utilización por Vehículo
          </h3>
          {metrics.vehicleUtilization.length === 0 ? (
            <p className="empty-table-hint">No hay vehículos registrados.</p>
          ) : (
            <div className="analytics-table-wrap">
              <table className="analytics-table">
                <thead>
                  <tr>
                    <th>Vehículo</th>
                    <th>Capacidad</th>
                    <th>Rutas</th>
                    <th>Distancia</th>
                    <th>Uso Promedio</th>
                  </tr>
                </thead>
                <tbody>
                  {metrics.vehicleUtilization.map((v) => (
                    <tr key={v.vehicleId}>
                      <td>
                        <span className="fleet-plate">{v.plateNumber}</span>
                        <div className="table-subtext">{v.model}</div>
                      </td>
                      <td>
                        {v.maxWeightKg} kg
                        <div className="table-subtext">{v.maxVolumeM3} m³</div>
                      </td>
                      <td>{v.assignedRoutesCount}</td>
                      <td>{v.totalDistanceKm} km</td>
                      <td>
                        <div className="mini-bar-cell">
                          <div className="mini-bar-bg">
                            <div
                              className="mini-bar-fill fill-sky"
                              style={{ width: `${v.averageWeightUtilizationPercent}%` }}
                            />
                          </div>
                          <span>{v.averageWeightUtilizationPercent}%</span>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
