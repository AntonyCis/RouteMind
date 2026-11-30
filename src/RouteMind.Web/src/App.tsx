import React, { useState, useEffect } from 'react';
import { Smartphone, Layers, ShieldCheck, Database, RefreshCw } from 'lucide-react';
import type { Vehicle, Driver, DeliveryOrder, RoutePlan, RouteStop } from './types';
import {
  INITIAL_VEHICLES,
  INITIAL_DRIVERS,
  INITIAL_ORDERS,
  DEPOT_COORDINATES
} from './mockData';
import { api, DEFAULT_TENANT_ID } from './services/api';
import { DispatchDashboard } from './components/DispatchDashboard';
import { DriverApp } from './components/DriverApp';

export const App: React.FC = () => {
  const [activeTab, setActiveTab] = useState<'dispatch' | 'driver'>('dispatch');
  const [vehicles, setVehicles] = useState<Vehicle[]>(INITIAL_VEHICLES);
  const [drivers, setDrivers] = useState<Driver[]>(INITIAL_DRIVERS);
  const [orders, setOrders] = useState<DeliveryOrder[]>(INITIAL_ORDERS);
  const [activeRoute, setActiveRoute] = useState<RoutePlan | null>(null);
  const [isApiOnline, setIsApiOnline] = useState<boolean>(false);
  const [isLoading, setIsLoading] = useState<boolean>(false);

  // Cargar datos iniciales desde la API de .NET 11
  const loadInitialData = async () => {
    setIsLoading(true);
    const health = await api.checkHealth();
    setIsApiOnline(health.isOnline);

    if (health.isOnline) {
      const [fetchedVehicles, fetchedDrivers, fetchedOrders] = await Promise.all([
        api.getVehicles(),
        api.getDrivers(),
        api.getOrders()
      ]);

      setVehicles(fetchedVehicles);
      setDrivers(fetchedDrivers);
      setOrders(fetchedOrders);
    }
    setIsLoading(false);
  };

  useEffect(() => {
    loadInitialData();
  }, []);

  const handleSeedDatabase = async () => {
    setIsLoading(true);
    await api.seedDatabase();
    await loadInitialData();
    setIsLoading(false);
  };

  // Optimización de Ruta conectada al endpoint POST /api/v1/routes/optimize
  const handleOptimizeRoute = async (
    vehicleId: string,
    driverId: string,
    selectedOrders: DeliveryOrder[]
  ) => {
    setIsLoading(true);

    const depot = DEPOT_COORDINATES;
    const payload = {
      name: `Ruta Óptima del Día (${selectedOrders.length} entregas)`,
      vehicleId,
      driverId,
      scheduledDateUtc: new Date().toISOString(),
      depotCoordinates: {
        latitude: depot.latitude,
        longitude: depot.longitude
      },
      orderIds: selectedOrders.map((o) => o.id)
    };

    // 1. Intentar llamar a la API real de .NET 11
    const serverRoute = await api.optimizeRoute(payload);

    if (serverRoute) {
      // Re-enlazar información de la orden en cada parada
      const stopsWithOrders: RouteStop[] = serverRoute.stops.map((s) => ({
        ...s,
        order: selectedOrders.find((o) => o.id === s.deliveryOrderId)
      }));

      setActiveRoute({
        ...serverRoute,
        stops: stopsWithOrders
      });

      setOrders((prev) =>
        prev.map((o) =>
          selectedOrders.some((so) => so.id === o.id) ? { ...o, status: 'Assigned' } : o
        )
      );
    } else {
      // 2. Fallback local si el backend no está corriendo
      runLocalOptimization(vehicleId, driverId, selectedOrders);
    }

    setIsLoading(false);
  };

  const runLocalOptimization = (
    vehicleId: string,
    driverId: string,
    selectedOrders: DeliveryOrder[]
  ) => {
    const depot = DEPOT_COORDINATES;
    const unvisited = [...selectedOrders];
    const ordered: DeliveryOrder[] = [];
    let currentLat = depot.latitude;
    let currentLon = depot.longitude;

    while (unvisited.length > 0) {
      let nearestIdx = 0;
      let minDistance = Infinity;

      for (let i = 0; i < unvisited.length; i++) {
        const dLat = unvisited[i].latitude - currentLat;
        const dLon = unvisited[i].longitude - currentLon;
        const dist = Math.sqrt(dLat * dLat + dLon * dLon);
        if (dist < minDistance) {
          minDistance = dist;
          nearestIdx = i;
        }
      }

      const next = unvisited.splice(nearestIdx, 1)[0];
      ordered.push(next);
      currentLat = next.latitude;
      currentLon = next.longitude;
    }

    const totalKm = (ordered.length * 3.4 + 4.2).toFixed(1);
    const totalMinutes = Math.round(Number(totalKm) * 2.2 + ordered.length * 10);

    const stops: RouteStop[] = ordered.map((o, idx) => ({
      id: `stop-${idx + 1}`,
      deliveryOrderId: o.id,
      sequence: idx + 1,
      latitude: o.latitude,
      longitude: o.longitude,
      status: 'Pending',
      order: o
    }));

    const newRoute: RoutePlan = {
      id: `route-${Date.now()}`,
      name: `Ruta Óptima del Día (${ordered.length} entregas)`,
      vehicleId,
      driverId,
      scheduledDateUtc: new Date().toISOString(),
      status: 'Scheduled',
      totalEstimatedDistanceKm: Number(totalKm),
      totalEstimatedDurationMinutes: totalMinutes,
      stops
    };

    setActiveRoute(newRoute);

    setOrders((prev) =>
      prev.map((o) =>
        selectedOrders.some((so) => so.id === o.id) ? { ...o, status: 'Assigned' } : o
      )
    );
  };

  const handleCompleteStop = async (
    stopId: string,
    proof: { signatureUrl: string; photoUrl: string; notes: string }
  ) => {
    if (!activeRoute) return;

    // Notificar al backend si está conectado
    await api.completeStopDelivery(activeRoute.id, stopId, proof);

    // Actualizar estado local
    const updatedStops = activeRoute.stops.map((s) =>
      s.id === stopId
        ? {
            ...s,
            status: 'Delivered' as const,
            signatureUrl: proof.signatureUrl,
            photoUrl: proof.photoUrl,
            notes: proof.notes
          }
        : s
    );

    const completedStop = activeRoute.stops.find((s) => s.id === stopId);

    setActiveRoute({
      ...activeRoute,
      stops: updatedStops
    });

    if (completedStop?.deliveryOrderId) {
      setOrders((prev) =>
        prev.map((o) =>
          o.id === completedStop.deliveryOrderId ? { ...o, status: 'Delivered' } : o
        )
      );
    }
  };

  return (
    <div className="app-container">
      {/* Barra de Navegación Principal */}
      <header className="navbar">
        <div className="navbar-brand">
          <div className="brand-logo">RM</div>
          <div>
            <h1 className="brand-name">RouteMind</h1>
            <span className="brand-tagline">Logística SaaS • .NET 11 + AWS</span>
          </div>
        </div>

        {/* Switcher de Modos: Despacho Web vs Conductor Móvil */}
        <div className="mode-switcher">
          <button
            type="button"
            onClick={() => setActiveTab('dispatch')}
            className={`mode-btn ${activeTab === 'dispatch' ? 'mode-active' : ''}`}
          >
            <Layers size={16} /> Panel de Despacho
          </button>
          <button
            type="button"
            onClick={() => setActiveTab('driver')}
            className={`mode-btn ${activeTab === 'driver' ? 'mode-active' : ''}`}
          >
            <Smartphone size={16} /> App Conductor (PWA Móvil)
          </button>
        </div>

        {/* Info del Tenant y Backend */}
        <div className="navbar-info">
          <button
            type="button"
            onClick={handleSeedDatabase}
            className="btn-seed"
            title="Poblar base de datos en PostgreSQL con datos demo"
          >
            <Database size={13} /> Sembrar BD Demo
          </button>

          <button
            type="button"
            onClick={loadInitialData}
            className="btn-refresh"
            title="Recargar datos de la API"
          >
            <RefreshCw size={13} className={isLoading ? 'spin' : ''} />
          </button>

          <div className="tenant-badge">
            <ShieldCheck size={14} className="text-emerald" />
            <span>ID: {DEFAULT_TENANT_ID.slice(0, 8)}...</span>
          </div>

          <div className="backend-badge">
            <span className={`status-dot ${isApiOnline ? 'dot-online' : 'dot-offline'}`}></span>
            <span>{isApiOnline ? '.NET 11 API: Conectada' : 'Modo Local'}</span>
          </div>
        </div>
      </header>

      {/* Contenido Principal */}
      <main className="main-content">
        {activeTab === 'dispatch' ? (
          <DispatchDashboard
            vehicles={vehicles}
            drivers={drivers}
            orders={orders}
            activeRoute={activeRoute}
            onOptimizeRoute={handleOptimizeRoute}
          />
        ) : activeRoute ? (
          <DriverApp route={activeRoute} onCompleteStop={handleCompleteStop} />
        ) : (
          <div className="empty-driver-state">
            <Smartphone size={48} className="icon-empty" />
            <h3>No hay ruta activa generada</h3>
            <p>
              Ve al <strong>Panel de Despacho</strong>, selecciona los pedidos y haz clic en{' '}
              <strong>"Optimizar Ruta con .NET 11"</strong> para enviar la hoja de ruta al conductor.
            </p>
            <button
              type="button"
              onClick={() => setActiveTab('dispatch')}
              className="btn-primary"
            >
              Ir al Panel de Despacho
            </button>
          </div>
        )}
      </main>
    </div>
  );
};

export default App;
