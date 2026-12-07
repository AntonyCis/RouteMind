import React, { useState, useEffect } from 'react';
import { Smartphone, Layers, History, Truck, BarChart3, ShieldCheck, Database, RefreshCw, Building2, LogOut, UserCheck } from 'lucide-react';
import type {
  Vehicle,
  Driver,
  DeliveryOrder,
  RoutePlan,
  RouteStop,
  CreateOrderPayload,
  UpsertVehiclePayload,
  UpsertDriverPayload
} from './types';
import {
  INITIAL_VEHICLES,
  INITIAL_DRIVERS,
  INITIAL_ORDERS,
  DEPOT_COORDINATES
} from './mockData';
import { api, authStorage } from './services/api';
import { DispatchDashboard } from './components/DispatchDashboard';
import { DriverApp } from './components/DriverApp';
import { RouteHistoryView } from './components/RouteHistoryView';
import { FleetManagementView } from './components/FleetManagementView';
import { AnalyticsView } from './components/AnalyticsView';
import { AuthModal } from './components/AuthModal';
import { BulkImportModal } from './components/BulkImportModal';

export const App: React.FC = () => {
  const [activeTab, setActiveTab] = useState<'dispatch' | 'history' | 'fleet' | 'analytics' | 'driver'>('dispatch');
  const [vehicles, setVehicles] = useState<Vehicle[]>(INITIAL_VEHICLES);
  const [drivers, setDrivers] = useState<Driver[]>(INITIAL_DRIVERS);
  const [orders, setOrders] = useState<DeliveryOrder[]>(INITIAL_ORDERS);
  const [activeRoute, setActiveRoute] = useState<RoutePlan | null>(null);
  const [routeHistory, setRouteHistory] = useState<RoutePlan[]>([]);
  const [isApiOnline, setIsApiOnline] = useState<boolean>(false);
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [isAuthModalOpen, setIsAuthModalOpen] = useState<boolean>(false);
  const [isBulkModalOpen, setIsBulkModalOpen] = useState<boolean>(false);

  // Datos de sesión activa
  const [activeTenantName, setActiveTenantName] = useState<string>(authStorage.getActiveTenantName());
  const [activeUserName, setActiveUserName] = useState<string>(authStorage.getActiveUserName());
  const [isAuthenticated, setIsAuthenticated] = useState<boolean>(authStorage.isAuthenticated());

  // Cargar datos iniciales desde la API de .NET 11
  const loadInitialData = async () => {
    setIsLoading(true);
    const health = await api.checkHealth();
    setIsApiOnline(health.isOnline);

    if (health.isOnline) {
      const [fetchedVehicles, fetchedDrivers, fetchedOrders, fetchedRoutes] = await Promise.all([
        api.getVehicles(),
        api.getDrivers(),
        api.getOrders(),
        api.getRoutes()
      ]);

      setVehicles(fetchedVehicles);
      setDrivers(fetchedDrivers);
      setOrders(fetchedOrders);
      if (fetchedRoutes) {
        setRouteHistory(fetchedRoutes);
      }
    }
    setIsLoading(false);
  };

  const handleRefreshRoutes = async (filters?: { status?: string; driverId?: string; vehicleId?: string }) => {
    setIsLoading(true);
    const fetchedRoutes = await api.getRoutes(filters);
    if (fetchedRoutes) {
      setRouteHistory(fetchedRoutes);
    }
    setIsLoading(false);
  };

  const handleReopenRoute = (route: RoutePlan, targetTab: 'dispatch' | 'driver') => {
    setActiveRoute(route);
    setActiveTab(targetTab);
  };

  // CRUD Vehículos y Conductores
  const handleCreateVehicle = async (payload: UpsertVehiclePayload) => {
    const res = await api.createVehicle(payload);
    if (res.success && res.data) {
      setVehicles((prev) => [res.data!, ...prev]);
    }
    return { success: res.success, error: res.error };
  };

  const handleUpdateVehicle = async (id: string, payload: UpsertVehiclePayload) => {
    const res = await api.updateVehicle(id, payload);
    if (res.success) {
      setVehicles((prev) =>
        prev.map((v) =>
          v.id === id
            ? res.data ?? {
                ...v,
                plateNumber: payload.plateNumber.toUpperCase().trim(),
                model: payload.model.trim(),
                maxWeightKg: payload.maxWeightKg,
                maxVolumeM3: payload.maxVolumeM3
              }
            : v
        )
      );
    }
    return { success: res.success, error: res.error };
  };

  const handleUpdateVehicleStatus = async (id: string, status: Vehicle['status']) => {
    const res = await api.updateVehicleStatus(id, status);
    if (res.success) {
      setVehicles((prev) => prev.map((v) => (v.id === id ? res.data ?? { ...v, status } : v)));
    }
    return { success: res.success, error: res.error };
  };

  const handleDeleteVehicle = async (id: string) => {
    const res = await api.deleteVehicle(id);
    if (res.success) {
      setVehicles((prev) => prev.filter((v) => v.id !== id));
    }
    return { success: res.success, error: res.error };
  };

  const handleCreateDriver = async (payload: UpsertDriverPayload) => {
    const res = await api.createDriver(payload);
    if (res.success && res.data) {
      setDrivers((prev) => [res.data!, ...prev]);
    }
    return { success: res.success, error: res.error };
  };

  const handleUpdateDriver = async (id: string, payload: UpsertDriverPayload) => {
    const res = await api.updateDriver(id, payload);
    if (res.success) {
      setDrivers((prev) =>
        prev.map((d) =>
          d.id === id
            ? res.data ?? {
                ...d,
                firstName: payload.firstName.trim(),
                lastName: payload.lastName.trim(),
                phone: payload.phone.trim(),
                licenseNumber: payload.licenseNumber.trim()
              }
            : d
        )
      );
    }
    return { success: res.success, error: res.error };
  };

  const handleUpdateDriverStatus = async (id: string, status: Driver['status']) => {
    const res = await api.updateDriverStatus(id, status);
    if (res.success) {
      setDrivers((prev) => prev.map((d) => (d.id === id ? res.data ?? { ...d, status } : d)));
    }
    return { success: res.success, error: res.error };
  };

  const handleDeleteDriver = async (id: string) => {
    const res = await api.deleteDriver(id);
    if (res.success) {
      setDrivers((prev) => prev.filter((d) => d.id !== id));
    }
    return { success: res.success, error: res.error };
  };

  const handleUpdateRouteStatus = async (routeId: string, newStatus: RoutePlan['status']) => {
    setIsLoading(true);
    const updated = await api.updateRouteStatus(routeId, newStatus);

    setRouteHistory((prev) =>
      prev.map((r) => (r.id === routeId ? (updated ? { ...r, status: updated.status } : { ...r, status: newStatus }) : r))
    );

    if (activeRoute?.id === routeId) {
      setActiveRoute((prev) => (prev ? { ...prev, status: updated?.status || newStatus } : null));
    }

    if (updated) {
      await loadInitialData();
    } else {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    loadInitialData();
  }, []);

  const handleAuthSuccess = () => {
    setActiveTenantName(authStorage.getActiveTenantName());
    setActiveUserName(authStorage.getActiveUserName());
    setIsAuthenticated(authStorage.isAuthenticated());
    loadInitialData();
  };

  const handleLogout = () => {
    authStorage.clearSession();
    setActiveTenantName(authStorage.getActiveTenantName());
    setActiveUserName(authStorage.getActiveUserName());
    setIsAuthenticated(false);
    loadInitialData();
  };

  const handleSeedDatabase = async () => {
    setIsLoading(true);
    await api.seedDatabase();
    await loadInitialData();
    setIsLoading(false);
  };

  const handleBulkImportSuccess = async (importedPayloads: CreateOrderPayload[], isOfflineFallback: boolean) => {
    if (isOfflineFallback) {
      const localOrders: DeliveryOrder[] = importedPayloads.map((p, idx) => ({
        id: `local-${Date.now()}-${idx}`,
        orderCode: p.orderCode,
        customerName: p.customerName,
        customerPhone: p.customerPhone,
        deliveryAddress: p.deliveryAddress,
        latitude: p.latitude,
        longitude: p.longitude,
        weightKg: p.weightKg,
        volumeM3: p.volumeM3,
        status: 'Pending'
      }));
      setOrders((prev) => [...localOrders, ...prev]);
    } else {
      await loadInitialData();
    }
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

    const serverRoute = await api.optimizeRoute(payload);

    if (serverRoute) {
      const stopsWithOrders: RouteStop[] = serverRoute.stops.map((s) => ({
        ...s,
        order: selectedOrders.find((o) => o.id === s.deliveryOrderId)
      }));

      const enrichedRoute = {
        ...serverRoute,
        stops: stopsWithOrders
      };

      setActiveRoute(enrichedRoute);
      setRouteHistory((prev) => [enrichedRoute, ...prev.filter((r) => r.id !== enrichedRoute.id)]);

      setOrders((prev) =>
        prev.map((o) =>
          selectedOrders.some((so) => so.id === o.id) ? { ...o, status: 'Assigned' } : o
        )
      );
    } else {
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

    const vehicle = vehicles.find((v) => v.id === vehicleId);
    const driver = drivers.find((d) => d.id === driverId);

    const newRoute: RoutePlan = {
      id: `route-${Date.now()}`,
      name: `Ruta Óptima del Día (${ordered.length} entregas)`,
      vehicleId,
      driverId,
      vehiclePlate: vehicle?.plateNumber,
      driverName: driver ? `${driver.firstName} ${driver.lastName}` : undefined,
      scheduledDateUtc: new Date().toISOString(),
      status: 'Scheduled',
      totalEstimatedDistanceKm: Number(totalKm),
      totalEstimatedDurationMinutes: totalMinutes,
      stops
    };

    setActiveRoute(newRoute);
    setRouteHistory((prev) => [newRoute, ...prev]);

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

    await api.completeStopDelivery(activeRoute.id, stopId, proof);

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
    const allDelivered = updatedStops.every((s) => s.status === 'Delivered');
    const nextRouteStatus: RoutePlan['status'] = allDelivered ? 'Completed' : 'InProgress';

    const updatedRoute: RoutePlan = {
      ...activeRoute,
      status: nextRouteStatus,
      stops: updatedStops
    };

    setActiveRoute(updatedRoute);
    setRouteHistory((prev) =>
      prev.map((r) => (r.id === updatedRoute.id ? updatedRoute : r))
    );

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
      <header className="navbar no-print">
        <div className="navbar-brand">
          <div className="brand-logo">RM</div>
          <div>
            <h1 className="brand-name">RouteMind</h1>
            <span className="brand-tagline">Logística SaaS • Multi-Tenant • .NET 11</span>
          </div>
        </div>

        {/* Switcher de Modos: Despacho Web vs Historial vs Conductor Móvil */}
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
            onClick={() => {
              setActiveTab('history');
              if (isApiOnline) {
                handleRefreshRoutes();
              }
            }}
            className={`mode-btn ${activeTab === 'history' ? 'mode-active' : ''}`}
          >
            <History size={16} /> Historial y Rutas ({routeHistory.length})
          </button>
          <button
            type="button"
            onClick={() => setActiveTab('fleet')}
            className={`mode-btn ${activeTab === 'fleet' ? 'mode-active' : ''}`}
          >
            <Truck size={16} /> Flota y Conductores
          </button>
          <button
            type="button"
            onClick={() => setActiveTab('analytics')}
            className={`mode-btn ${activeTab === 'analytics' ? 'mode-active' : ''}`}
          >
            <BarChart3 size={16} /> Métricas
          </button>
          <button
            type="button"
            onClick={() => setActiveTab('driver')}
            className={`mode-btn ${activeTab === 'driver' ? 'mode-active' : ''}`}
          >
            <Smartphone size={16} /> App Conductor (PWA)
          </button>
        </div>

        {/* Info del Tenant y Sesión */}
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

          {/* Badge del Tenant / Botón de Autenticación */}
          <div
            className="tenant-badge cursor-pointer"
            onClick={() => setIsAuthModalOpen(true)}
            title="Haz clic para cambiar de empresa o registrar una nueva"
          >
            <ShieldCheck size={14} className="text-emerald" />
            <span>{activeTenantName}</span>
          </div>

          {isAuthenticated ? (
            <div className="user-profile-badge">
              <UserCheck size={13} className="text-primary" />
              <span>{activeUserName}</span>
              <button
                type="button"
                onClick={handleLogout}
                className="btn-logout"
                title="Cerrar Sesión"
              >
                <LogOut size={12} />
              </button>
            </div>
          ) : (
            <button
              type="button"
              onClick={() => setIsAuthModalOpen(true)}
              className="btn-login-open"
            >
              <Building2 size={13} /> Registro / Acceso
            </button>
          )}

          <div className="backend-badge">
            <span className={`status-dot ${isApiOnline ? 'dot-online' : 'dot-offline'}`}></span>
            <span>{isApiOnline ? '.NET 11 Online' : 'Modo Local'}</span>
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
            onOpenBulkImport={() => setIsBulkModalOpen(true)}
          />
        ) : activeTab === 'history' ? (
          <RouteHistoryView
            routes={routeHistory}
            vehicles={vehicles}
            drivers={drivers}
            orders={orders}
            tenantName={activeTenantName}
            isLoading={isLoading}
            onRefreshRoutes={handleRefreshRoutes}
            onReopenRoute={handleReopenRoute}
            onUpdateRouteStatus={handleUpdateRouteStatus}
          />
        ) : activeTab === 'fleet' ? (
          <FleetManagementView
            vehicles={vehicles}
            drivers={drivers}
            onCreateVehicle={handleCreateVehicle}
            onUpdateVehicle={handleUpdateVehicle}
            onUpdateVehicleStatus={handleUpdateVehicleStatus}
            onDeleteVehicle={handleDeleteVehicle}
            onCreateDriver={handleCreateDriver}
            onUpdateDriver={handleUpdateDriver}
            onUpdateDriverStatus={handleUpdateDriverStatus}
            onDeleteDriver={handleDeleteDriver}
          />
        ) : activeTab === 'analytics' ? (
          <AnalyticsView
            orders={orders}
            routes={routeHistory}
            vehicles={vehicles}
            drivers={drivers}
            isApiOnline={isApiOnline}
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

      {/* Modal de Registro de Empresas SaaS / Login */}
      <AuthModal
        isOpen={isAuthModalOpen}
        onClose={() => setIsAuthModalOpen(false)}
        onSuccess={handleAuthSuccess}
      />

      {/* Modal de Carga Masiva Excel / CSV */}
      <BulkImportModal
        isOpen={isBulkModalOpen}
        onClose={() => setIsBulkModalOpen(false)}
        onImportSuccess={handleBulkImportSuccess}
      />
    </div>
  );
};

export default App;
